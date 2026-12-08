namespace Shiny.Blazor.Controls.Theming;

/// <summary>
/// Colour temperature (warm/cool) around the hue wheel at one chroma and tone. Fidelity and Content
/// pick their tertiary from it: the temperature complement, or an analogous neighbour.
/// </summary>
sealed class TemperatureCache(Hct input)
{
    Hct[]? hctsByHue;
    Hct[]? hctsByTemp;
    Dictionary<int, double>? tempsByArgb;


    /// <summary>The colour opposite the input in temperature, keeping its chroma and tone.</summary>
    public Hct GetComplement()
    {
        var coldestHue = this.Coldest.Hue;
        var coldestTemp = this.TempsByArgb[this.Coldest.Argb];
        var warmestHue = this.Warmest.Hue;
        var warmestTemp = this.TempsByArgb[this.Warmest.Argb];
        var range = warmestTemp - coldestTemp;

        var startHueIsColdestToWarmest = IsBetween(input.Hue, coldestHue, warmestHue);
        var startHue = startHueIsColdestToWarmest ? warmestHue : coldestHue;
        var endHue = startHueIsColdestToWarmest ? coldestHue : warmestHue;

        var smallestError = 1000.0;
        var answer = this.HctsByHue[(int)Math.Round(input.Hue) % 361];
        var complementRelativeTemp = 1.0 - this.GetRelativeTemperature(input);

        var candidates = Enumerable
            .Range(0, 361)
            .Select(addend => ColorMath.SanitizeDegrees(startHue + addend))
            .Where(hue => IsBetween(hue, startHue, endHue));

        foreach (var hue in candidates)
        {
            var possible = this.HctsByHue[(int)Math.Round(hue) % 361];
            var relativeTemp = range == 0 ? 0.5 : (this.TempsByArgb[possible.Argb] - coldestTemp) / range;
            var error = Math.Abs(complementRelativeTemp - relativeTemp);

            if (error < smallestError)
            {
                smallestError = error;
                answer = possible;
            }
        }

        return answer;
    }


    /// <summary>Colours analogous to the input, evenly spaced in temperature.</summary>
    public List<Hct> GetAnalogousColors(int count, int divisions)
    {
        var startHue = (int)Math.Round(input.Hue) % 361;
        var startHct = this.HctsByHue[startHue];
        var lastTemp = this.GetRelativeTemperature(startHct);

        var allColors = new List<Hct> { startHct };

        var absoluteTotalTempDelta = 0.0;
        for (var i = 0; i < 360; i++)
        {
            var hue = (int)ColorMath.SanitizeDegrees(startHue + i);
            var hct = this.HctsByHue[hue];
            var temp = this.GetRelativeTemperature(hct);
            absoluteTotalTempDelta += Math.Abs(temp - lastTemp);
            lastTemp = temp;
        }

        var hueAddend = 1;
        var tempStep = absoluteTotalTempDelta / divisions;
        var totalTempDelta = 0.0;
        lastTemp = this.GetRelativeTemperature(startHct);

        while (allColors.Count < divisions)
        {
            var hue = (int)ColorMath.SanitizeDegrees(startHue + hueAddend);
            var hct = this.HctsByHue[hue];
            var temp = this.GetRelativeTemperature(hct);
            totalTempDelta += Math.Abs(temp - lastTemp);

            var desiredTotalTempDeltaForIndex = allColors.Count * tempStep;
            var indexSatisfied = totalTempDelta >= desiredTotalTempDeltaForIndex;
            var indexAddend = 1;

            while (indexSatisfied && allColors.Count < divisions)
            {
                allColors.Add(hct);
                desiredTotalTempDeltaForIndex = (allColors.Count + indexAddend) * tempStep;
                indexSatisfied = totalTempDelta >= desiredTotalTempDeltaForIndex;
                indexAddend++;
            }

            lastTemp = temp;
            hueAddend++;

            if (hueAddend > 360)
            {
                while (allColors.Count < divisions)
                    allColors.Add(hct);
            }
        }

        var answers = new List<Hct> { input };

        var ccwCount = (int)Math.Floor((count - 1) / 2.0);
        for (var i = 1; i < ccwCount + 1; i++)
        {
            var index = 0 - i;
            while (index < 0)
                index = allColors.Count + index;

            if (index >= allColors.Count)
                index %= allColors.Count;

            answers.Insert(0, allColors[index]);
        }

        var cwCount = count - ccwCount - 1;
        for (var i = 1; i < cwCount + 1; i++)
        {
            var index = i;
            while (index < 0)
                index = allColors.Count + index;

            if (index >= allColors.Count)
                index %= allColors.Count;

            answers.Add(allColors[index]);
        }

        return answers;
    }


    public double GetRelativeTemperature(Hct hct)
    {
        var range = this.TempsByArgb[this.Warmest.Argb] - this.TempsByArgb[this.Coldest.Argb];
        var differenceFromColdest = RawTemperature(hct) - this.TempsByArgb[this.Coldest.Argb];
        return range == 0.0 ? 0.5 : differenceFromColdest / range;
    }


    /// <summary>Warmth from LAB: chroma towards orange (hue 50°) reads warm, towards blue cool.</summary>
    public static double RawTemperature(Hct color)
    {
        var (_, a, b) = ColorMath.LabFromArgb(color.Argb);
        var hue = ColorMath.SanitizeDegrees(Math.Atan2(b, a) * 180.0 / Math.PI);
        var chroma = Math.Sqrt(a * a + b * b);
        return -0.5 + 0.02 * Math.Pow(chroma, 1.07) * Math.Cos(ColorMath.SanitizeDegrees(hue - 50.0) * Math.PI / 180.0);
    }


    Hct Coldest => this.HctsByTemp[0];
    Hct Warmest => this.HctsByTemp[^1];

    Hct[] HctsByHue => this.hctsByHue ??= Enumerable
        .Range(0, 361)
        .Select(hue => Hct.From(hue, input.Chroma, input.Tone))
        .ToArray();

    Hct[] HctsByTemp => this.hctsByTemp ??= this.HctsByHue
        .Append(input)
        .OrderBy(h => this.TempsByArgb[h.Argb])
        .ToArray();

    Dictionary<int, double> TempsByArgb
    {
        get
        {
            if (this.tempsByArgb is not null)
                return this.tempsByArgb;

            var map = new Dictionary<int, double>();
            foreach (var hct in this.HctsByHue.Append(input))
                map[hct.Argb] = RawTemperature(hct);

            this.tempsByArgb = map;
            return map;
        }
    }

    static bool IsBetween(double angle, double a, double b)
        => a < b ? a <= angle && angle <= b : a <= angle || angle <= b;
}
