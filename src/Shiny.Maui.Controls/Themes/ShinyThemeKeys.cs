namespace Shiny.Maui.Controls.Themes;

/// <summary>
/// Canonical resource keys for Shiny theme tokens. Controls reference these via <c>SetDynamicResource</c>.
/// </summary>
/// <remarks>
/// <para>Hand-maintained. The names are the MAUI half of the token contract in
/// <c>docs/theming/tokens.md</c>, which is the only thing the MAUI and Blazor theming systems share —
/// Blazor publishes the same names as CSS custom properties. Adding a key means adding it there too,
/// and giving it a value in <see cref="ShinyTheme"/>, which builds every dictionary from code.</para>
/// <para>Every colour has a <see cref="Brush"/> twin: <c>Border.Stroke</c>, <c>Border.Background</c> and
/// <c>Shadow.Brush</c> are Brush-typed, and a Color resource handed to one is silently dropped. Every
/// corner has a <c>…Radius</c> twin for the same reason — <c>RoundRectangle.CornerRadius</c> takes a
/// <c>CornerRadius</c> and a dynamic resource is assigned with no conversion.</para>
/// </remarks>
public static class ShinyThemeKeys
{
    /// <summary>Colour roles (<see cref="Microsoft.Maui.Graphics.Color"/>).</summary>
    public static class Color
    {
        public const string Primary = "Shiny.Color.Primary";
        public const string OnPrimary = "Shiny.Color.OnPrimary";
        public const string PrimaryContainer = "Shiny.Color.PrimaryContainer";
        public const string OnPrimaryContainer = "Shiny.Color.OnPrimaryContainer";
        public const string Secondary = "Shiny.Color.Secondary";
        public const string OnSecondary = "Shiny.Color.OnSecondary";
        public const string SecondaryContainer = "Shiny.Color.SecondaryContainer";
        public const string OnSecondaryContainer = "Shiny.Color.OnSecondaryContainer";
        public const string Tertiary = "Shiny.Color.Tertiary";
        public const string OnTertiary = "Shiny.Color.OnTertiary";
        public const string TertiaryContainer = "Shiny.Color.TertiaryContainer";
        public const string OnTertiaryContainer = "Shiny.Color.OnTertiaryContainer";
        public const string Error = "Shiny.Color.Error";
        public const string OnError = "Shiny.Color.OnError";
        public const string ErrorContainer = "Shiny.Color.ErrorContainer";
        public const string OnErrorContainer = "Shiny.Color.OnErrorContainer";
        public const string Background = "Shiny.Color.Background";
        public const string OnBackground = "Shiny.Color.OnBackground";
        public const string Surface = "Shiny.Color.Surface";
        public const string OnSurface = "Shiny.Color.OnSurface";
        public const string SurfaceVariant = "Shiny.Color.SurfaceVariant";
        public const string OnSurfaceVariant = "Shiny.Color.OnSurfaceVariant";
        public const string SurfaceContainerLowest = "Shiny.Color.SurfaceContainerLowest";
        public const string SurfaceContainerLow = "Shiny.Color.SurfaceContainerLow";
        public const string SurfaceContainer = "Shiny.Color.SurfaceContainer";
        public const string SurfaceContainerHigh = "Shiny.Color.SurfaceContainerHigh";
        public const string SurfaceContainerHighest = "Shiny.Color.SurfaceContainerHighest";
        public const string SurfaceTint = "Shiny.Color.SurfaceTint";
        public const string Outline = "Shiny.Color.Outline";
        public const string OutlineVariant = "Shiny.Color.OutlineVariant";
        public const string Shadow = "Shiny.Color.Shadow";
        public const string Scrim = "Shiny.Color.Scrim";
        public const string InverseSurface = "Shiny.Color.InverseSurface";
        public const string InverseOnSurface = "Shiny.Color.InverseOnSurface";
        public const string InversePrimary = "Shiny.Color.InversePrimary";
        public const string Success = "Shiny.Color.Success";
        public const string OnSuccess = "Shiny.Color.OnSuccess";
        public const string SuccessContainer = "Shiny.Color.SuccessContainer";
        public const string OnSuccessContainer = "Shiny.Color.OnSuccessContainer";
        public const string Info = "Shiny.Color.Info";
        public const string OnInfo = "Shiny.Color.OnInfo";
        public const string InfoContainer = "Shiny.Color.InfoContainer";
        public const string OnInfoContainer = "Shiny.Color.OnInfoContainer";
        public const string Warning = "Shiny.Color.Warning";
        public const string OnWarning = "Shiny.Color.OnWarning";
        public const string WarningContainer = "Shiny.Color.WarningContainer";
        public const string OnWarningContainer = "Shiny.Color.OnWarningContainer";
        public const string Caution = "Shiny.Color.Caution";
        public const string OnCaution = "Shiny.Color.OnCaution";
        public const string CautionContainer = "Shiny.Color.CautionContainer";
        public const string OnCautionContainer = "Shiny.Color.OnCautionContainer";
        public const string Critical = "Shiny.Color.Critical";
        public const string OnCritical = "Shiny.Color.OnCritical";
        public const string CriticalContainer = "Shiny.Color.CriticalContainer";
        public const string OnCriticalContainer = "Shiny.Color.OnCriticalContainer";

        // v2: the rest of the Material 3 role set.
        public const string SurfaceDim = "Shiny.Color.SurfaceDim";
        public const string SurfaceBright = "Shiny.Color.SurfaceBright";
        public const string PrimaryFixed = "Shiny.Color.PrimaryFixed";
        public const string PrimaryFixedDim = "Shiny.Color.PrimaryFixedDim";
        public const string OnPrimaryFixed = "Shiny.Color.OnPrimaryFixed";
        public const string OnPrimaryFixedVariant = "Shiny.Color.OnPrimaryFixedVariant";
        public const string SecondaryFixed = "Shiny.Color.SecondaryFixed";
        public const string SecondaryFixedDim = "Shiny.Color.SecondaryFixedDim";
        public const string OnSecondaryFixed = "Shiny.Color.OnSecondaryFixed";
        public const string OnSecondaryFixedVariant = "Shiny.Color.OnSecondaryFixedVariant";
        public const string TertiaryFixed = "Shiny.Color.TertiaryFixed";
        public const string TertiaryFixedDim = "Shiny.Color.TertiaryFixedDim";
        public const string OnTertiaryFixed = "Shiny.Color.OnTertiaryFixed";
        public const string OnTertiaryFixedVariant = "Shiny.Color.OnTertiaryFixedVariant";
    }

    /// <summary>The <see cref="Microsoft.Maui.Controls.SolidColorBrush"/> twin of every <see cref="Color"/> role.</summary>
    public static class Brush
    {
        public const string Primary = "Shiny.Brush.Primary";
        public const string OnPrimary = "Shiny.Brush.OnPrimary";
        public const string PrimaryContainer = "Shiny.Brush.PrimaryContainer";
        public const string OnPrimaryContainer = "Shiny.Brush.OnPrimaryContainer";
        public const string Secondary = "Shiny.Brush.Secondary";
        public const string OnSecondary = "Shiny.Brush.OnSecondary";
        public const string SecondaryContainer = "Shiny.Brush.SecondaryContainer";
        public const string OnSecondaryContainer = "Shiny.Brush.OnSecondaryContainer";
        public const string Tertiary = "Shiny.Brush.Tertiary";
        public const string OnTertiary = "Shiny.Brush.OnTertiary";
        public const string TertiaryContainer = "Shiny.Brush.TertiaryContainer";
        public const string OnTertiaryContainer = "Shiny.Brush.OnTertiaryContainer";
        public const string Error = "Shiny.Brush.Error";
        public const string OnError = "Shiny.Brush.OnError";
        public const string ErrorContainer = "Shiny.Brush.ErrorContainer";
        public const string OnErrorContainer = "Shiny.Brush.OnErrorContainer";
        public const string Background = "Shiny.Brush.Background";
        public const string OnBackground = "Shiny.Brush.OnBackground";
        public const string Surface = "Shiny.Brush.Surface";
        public const string OnSurface = "Shiny.Brush.OnSurface";
        public const string SurfaceVariant = "Shiny.Brush.SurfaceVariant";
        public const string OnSurfaceVariant = "Shiny.Brush.OnSurfaceVariant";
        public const string SurfaceContainerLowest = "Shiny.Brush.SurfaceContainerLowest";
        public const string SurfaceContainerLow = "Shiny.Brush.SurfaceContainerLow";
        public const string SurfaceContainer = "Shiny.Brush.SurfaceContainer";
        public const string SurfaceContainerHigh = "Shiny.Brush.SurfaceContainerHigh";
        public const string SurfaceContainerHighest = "Shiny.Brush.SurfaceContainerHighest";
        public const string SurfaceTint = "Shiny.Brush.SurfaceTint";
        public const string Outline = "Shiny.Brush.Outline";
        public const string OutlineVariant = "Shiny.Brush.OutlineVariant";
        public const string Shadow = "Shiny.Brush.Shadow";
        public const string Scrim = "Shiny.Brush.Scrim";
        public const string InverseSurface = "Shiny.Brush.InverseSurface";
        public const string InverseOnSurface = "Shiny.Brush.InverseOnSurface";
        public const string InversePrimary = "Shiny.Brush.InversePrimary";
        public const string Success = "Shiny.Brush.Success";
        public const string OnSuccess = "Shiny.Brush.OnSuccess";
        public const string SuccessContainer = "Shiny.Brush.SuccessContainer";
        public const string OnSuccessContainer = "Shiny.Brush.OnSuccessContainer";
        public const string Info = "Shiny.Brush.Info";
        public const string OnInfo = "Shiny.Brush.OnInfo";
        public const string InfoContainer = "Shiny.Brush.InfoContainer";
        public const string OnInfoContainer = "Shiny.Brush.OnInfoContainer";
        public const string Warning = "Shiny.Brush.Warning";
        public const string OnWarning = "Shiny.Brush.OnWarning";
        public const string WarningContainer = "Shiny.Brush.WarningContainer";
        public const string OnWarningContainer = "Shiny.Brush.OnWarningContainer";
        public const string Caution = "Shiny.Brush.Caution";
        public const string OnCaution = "Shiny.Brush.OnCaution";
        public const string CautionContainer = "Shiny.Brush.CautionContainer";
        public const string OnCautionContainer = "Shiny.Brush.OnCautionContainer";
        public const string Critical = "Shiny.Brush.Critical";
        public const string OnCritical = "Shiny.Brush.OnCritical";
        public const string CriticalContainer = "Shiny.Brush.CriticalContainer";
        public const string OnCriticalContainer = "Shiny.Brush.OnCriticalContainer";

        // v2: the rest of the Material 3 role set.
        public const string SurfaceDim = "Shiny.Brush.SurfaceDim";
        public const string SurfaceBright = "Shiny.Brush.SurfaceBright";
        public const string PrimaryFixed = "Shiny.Brush.PrimaryFixed";
        public const string PrimaryFixedDim = "Shiny.Brush.PrimaryFixedDim";
        public const string OnPrimaryFixed = "Shiny.Brush.OnPrimaryFixed";
        public const string OnPrimaryFixedVariant = "Shiny.Brush.OnPrimaryFixedVariant";
        public const string SecondaryFixed = "Shiny.Brush.SecondaryFixed";
        public const string SecondaryFixedDim = "Shiny.Brush.SecondaryFixedDim";
        public const string OnSecondaryFixed = "Shiny.Brush.OnSecondaryFixed";
        public const string OnSecondaryFixedVariant = "Shiny.Brush.OnSecondaryFixedVariant";
        public const string TertiaryFixed = "Shiny.Brush.TertiaryFixed";
        public const string TertiaryFixedDim = "Shiny.Brush.TertiaryFixedDim";
        public const string OnTertiaryFixed = "Shiny.Brush.OnTertiaryFixed";
        public const string OnTertiaryFixedVariant = "Shiny.Brush.OnTertiaryFixedVariant";
    }

    /// <summary>Corner radii: each a <c>double</c>, with a <c>…Radius</c> <see cref="Microsoft.Maui.CornerRadius"/> twin.</summary>
    public static class Shape
    {
        public const string CornerNone = "Shiny.Shape.CornerNone";
        public const string CornerNoneRadius = "Shiny.Shape.CornerNoneRadius";
        public const string CornerExtraSmall = "Shiny.Shape.CornerExtraSmall";
        public const string CornerExtraSmallRadius = "Shiny.Shape.CornerExtraSmallRadius";
        public const string CornerSmall = "Shiny.Shape.CornerSmall";
        public const string CornerSmallRadius = "Shiny.Shape.CornerSmallRadius";
        public const string CornerMedium = "Shiny.Shape.CornerMedium";
        public const string CornerMediumRadius = "Shiny.Shape.CornerMediumRadius";
        public const string CornerLarge = "Shiny.Shape.CornerLarge";
        public const string CornerLargeRadius = "Shiny.Shape.CornerLargeRadius";
        public const string CornerLargeIncreased = "Shiny.Shape.CornerLargeIncreased";
        public const string CornerLargeIncreasedRadius = "Shiny.Shape.CornerLargeIncreasedRadius";
        public const string CornerExtraLarge = "Shiny.Shape.CornerExtraLarge";
        public const string CornerExtraLargeRadius = "Shiny.Shape.CornerExtraLargeRadius";
        public const string CornerExtraLargeIncreased = "Shiny.Shape.CornerExtraLargeIncreased";
        public const string CornerExtraLargeIncreasedRadius = "Shiny.Shape.CornerExtraLargeIncreasedRadius";
        public const string CornerExtraExtraLarge = "Shiny.Shape.CornerExtraExtraLarge";
        public const string CornerExtraExtraLargeRadius = "Shiny.Shape.CornerExtraExtraLargeRadius";
        public const string CornerFull = "Shiny.Shape.CornerFull";
        public const string CornerFullRadius = "Shiny.Shape.CornerFullRadius";
    }

    /// <summary>Stroke widths (<c>double</c>).</summary>
    public static class Border
    {
        public const string Thin = "Shiny.Border.Thin";
        public const string Medium = "Shiny.Border.Medium";
        public const string Thick = "Shiny.Border.Thick";
    }

    /// <summary>State-layer opacities (<c>double</c>, 0..1).</summary>
    public static class State
    {
        public const string HoverOpacity = "Shiny.State.HoverOpacity";
        public const string FocusOpacity = "Shiny.State.FocusOpacity";
        public const string PressedOpacity = "Shiny.State.PressedOpacity";
        public const string DraggedOpacity = "Shiny.State.DraggedOpacity";
    }

    /// <summary>Control metrics (<c>double</c>).</summary>
    public static class Density
    {
        public const string Scale = "Shiny.Density.Scale";
        public const string ControlHeight = "Shiny.Density.ControlHeight";
        public const string ControlHeightSmall = "Shiny.Density.ControlHeightSmall";
        public const string RowHeight = "Shiny.Density.RowHeight";
        public const string TouchTarget = "Shiny.Density.TouchTarget";
    }

    /// <summary>The spacing ramp (<c>double</c>): 0, 4, 8, 12, 16, 24, 32, 48, 64 at density 1.</summary>
    public static class Spacing
    {
        public const string Space0 = "Shiny.Spacing.Space0";
        public const string Space1 = "Shiny.Spacing.Space1";
        public const string Space2 = "Shiny.Spacing.Space2";
        public const string Space3 = "Shiny.Spacing.Space3";
        public const string Space4 = "Shiny.Spacing.Space4";
        public const string Space5 = "Shiny.Spacing.Space5";
        public const string Space6 = "Shiny.Spacing.Space6";
        public const string Space7 = "Shiny.Spacing.Space7";
        public const string Space8 = "Shiny.Spacing.Space8";
    }

    /// <summary>Typography: font aliases (<c>string</c>), sizes (<c>double</c>) and <see cref="Microsoft.Maui.Controls.FontAttributes"/>.</summary>
    public static class Type
    {
        public const string FontFamily = "Shiny.Type.FontFamily";
        public const string FontFamilyDisplay = "Shiny.Type.FontFamilyDisplay";
        public const string FontFamilyMono = "Shiny.Type.FontFamilyMono";
        public const string Scale = "Shiny.Type.Scale";
        public const string DisplayLargeSize = "Shiny.Type.DisplayLargeSize";
        public const string DisplayLargeAttributes = "Shiny.Type.DisplayLargeAttributes";
        public const string DisplayMediumSize = "Shiny.Type.DisplayMediumSize";
        public const string DisplayMediumAttributes = "Shiny.Type.DisplayMediumAttributes";
        public const string DisplaySmallSize = "Shiny.Type.DisplaySmallSize";
        public const string DisplaySmallAttributes = "Shiny.Type.DisplaySmallAttributes";
        public const string HeadlineLargeSize = "Shiny.Type.HeadlineLargeSize";
        public const string HeadlineLargeAttributes = "Shiny.Type.HeadlineLargeAttributes";
        public const string HeadlineMediumSize = "Shiny.Type.HeadlineMediumSize";
        public const string HeadlineMediumAttributes = "Shiny.Type.HeadlineMediumAttributes";
        public const string HeadlineSmallSize = "Shiny.Type.HeadlineSmallSize";
        public const string HeadlineSmallAttributes = "Shiny.Type.HeadlineSmallAttributes";
        public const string TitleLargeSize = "Shiny.Type.TitleLargeSize";
        public const string TitleLargeAttributes = "Shiny.Type.TitleLargeAttributes";
        public const string TitleMediumSize = "Shiny.Type.TitleMediumSize";
        public const string TitleMediumAttributes = "Shiny.Type.TitleMediumAttributes";
        public const string TitleSmallSize = "Shiny.Type.TitleSmallSize";
        public const string TitleSmallAttributes = "Shiny.Type.TitleSmallAttributes";
        public const string BodyLargeSize = "Shiny.Type.BodyLargeSize";
        public const string BodyLargeAttributes = "Shiny.Type.BodyLargeAttributes";
        public const string BodyMediumSize = "Shiny.Type.BodyMediumSize";
        public const string BodyMediumAttributes = "Shiny.Type.BodyMediumAttributes";
        public const string BodySmallSize = "Shiny.Type.BodySmallSize";
        public const string BodySmallAttributes = "Shiny.Type.BodySmallAttributes";
        public const string LabelLargeSize = "Shiny.Type.LabelLargeSize";
        public const string LabelLargeAttributes = "Shiny.Type.LabelLargeAttributes";
        public const string LabelMediumSize = "Shiny.Type.LabelMediumSize";
        public const string LabelMediumAttributes = "Shiny.Type.LabelMediumAttributes";
        public const string LabelSmallSize = "Shiny.Type.LabelSmallSize";
        public const string LabelSmallAttributes = "Shiny.Type.LabelSmallAttributes";

        // v2: M3 Expressive's emphasized weights - the role's weight + 100, at least 500.
        public const string DisplayLargeEmphasizedAttributes = "Shiny.Type.DisplayLargeEmphasizedAttributes";
        public const string DisplayMediumEmphasizedAttributes = "Shiny.Type.DisplayMediumEmphasizedAttributes";
        public const string DisplaySmallEmphasizedAttributes = "Shiny.Type.DisplaySmallEmphasizedAttributes";
        public const string HeadlineLargeEmphasizedAttributes = "Shiny.Type.HeadlineLargeEmphasizedAttributes";
        public const string HeadlineMediumEmphasizedAttributes = "Shiny.Type.HeadlineMediumEmphasizedAttributes";
        public const string HeadlineSmallEmphasizedAttributes = "Shiny.Type.HeadlineSmallEmphasizedAttributes";
        public const string TitleLargeEmphasizedAttributes = "Shiny.Type.TitleLargeEmphasizedAttributes";
        public const string TitleMediumEmphasizedAttributes = "Shiny.Type.TitleMediumEmphasizedAttributes";
        public const string TitleSmallEmphasizedAttributes = "Shiny.Type.TitleSmallEmphasizedAttributes";
        public const string BodyLargeEmphasizedAttributes = "Shiny.Type.BodyLargeEmphasizedAttributes";
        public const string BodyMediumEmphasizedAttributes = "Shiny.Type.BodyMediumEmphasizedAttributes";
        public const string BodySmallEmphasizedAttributes = "Shiny.Type.BodySmallEmphasizedAttributes";
        public const string LabelLargeEmphasizedAttributes = "Shiny.Type.LabelLargeEmphasizedAttributes";
        public const string LabelMediumEmphasizedAttributes = "Shiny.Type.LabelMediumEmphasizedAttributes";
        public const string LabelSmallEmphasizedAttributes = "Shiny.Type.LabelSmallEmphasizedAttributes";

        // MAUI-only: line height as Label.LineHeight's multiplier, and tracking as CharacterSpacing.
        // Blazor states these as --shiny-type-{role}-line-height / -tracking.
        public const string DisplayLargeLineHeight = "Shiny.Type.DisplayLargeLineHeight";
        public const string DisplayLargeCharacterSpacing = "Shiny.Type.DisplayLargeCharacterSpacing";
        public const string DisplayMediumLineHeight = "Shiny.Type.DisplayMediumLineHeight";
        public const string DisplayMediumCharacterSpacing = "Shiny.Type.DisplayMediumCharacterSpacing";
        public const string DisplaySmallLineHeight = "Shiny.Type.DisplaySmallLineHeight";
        public const string DisplaySmallCharacterSpacing = "Shiny.Type.DisplaySmallCharacterSpacing";
        public const string HeadlineLargeLineHeight = "Shiny.Type.HeadlineLargeLineHeight";
        public const string HeadlineLargeCharacterSpacing = "Shiny.Type.HeadlineLargeCharacterSpacing";
        public const string HeadlineMediumLineHeight = "Shiny.Type.HeadlineMediumLineHeight";
        public const string HeadlineMediumCharacterSpacing = "Shiny.Type.HeadlineMediumCharacterSpacing";
        public const string HeadlineSmallLineHeight = "Shiny.Type.HeadlineSmallLineHeight";
        public const string HeadlineSmallCharacterSpacing = "Shiny.Type.HeadlineSmallCharacterSpacing";
        public const string TitleLargeLineHeight = "Shiny.Type.TitleLargeLineHeight";
        public const string TitleLargeCharacterSpacing = "Shiny.Type.TitleLargeCharacterSpacing";
        public const string TitleMediumLineHeight = "Shiny.Type.TitleMediumLineHeight";
        public const string TitleMediumCharacterSpacing = "Shiny.Type.TitleMediumCharacterSpacing";
        public const string TitleSmallLineHeight = "Shiny.Type.TitleSmallLineHeight";
        public const string TitleSmallCharacterSpacing = "Shiny.Type.TitleSmallCharacterSpacing";
        public const string BodyLargeLineHeight = "Shiny.Type.BodyLargeLineHeight";
        public const string BodyLargeCharacterSpacing = "Shiny.Type.BodyLargeCharacterSpacing";
        public const string BodyMediumLineHeight = "Shiny.Type.BodyMediumLineHeight";
        public const string BodyMediumCharacterSpacing = "Shiny.Type.BodyMediumCharacterSpacing";
        public const string BodySmallLineHeight = "Shiny.Type.BodySmallLineHeight";
        public const string BodySmallCharacterSpacing = "Shiny.Type.BodySmallCharacterSpacing";
        public const string LabelLargeLineHeight = "Shiny.Type.LabelLargeLineHeight";
        public const string LabelLargeCharacterSpacing = "Shiny.Type.LabelLargeCharacterSpacing";
        public const string LabelMediumLineHeight = "Shiny.Type.LabelMediumLineHeight";
        public const string LabelMediumCharacterSpacing = "Shiny.Type.LabelMediumCharacterSpacing";
        public const string LabelSmallLineHeight = "Shiny.Type.LabelSmallLineHeight";
        public const string LabelSmallCharacterSpacing = "Shiny.Type.LabelSmallCharacterSpacing";
    }

    /// <summary>Drop shadows (<see cref="Microsoft.Maui.Controls.Shadow"/>), level 0 (none) to 5.</summary>
    public static class Elevation
    {
        public const string Level0 = "Shiny.Elevation.Level0";
        public const string Level1 = "Shiny.Elevation.Level1";
        public const string Level2 = "Shiny.Elevation.Level2";
        public const string Level3 = "Shiny.Elevation.Level3";
        public const string Level4 = "Shiny.Elevation.Level4";
        public const string Level5 = "Shiny.Elevation.Level5";
    }

    /// <summary>
    /// Motion: M3 durations (<c>double</c>, milliseconds), easings (<see cref="Microsoft.Maui.Easing"/>)
    /// and springs (<see cref="SpringSpec"/>).
    /// </summary>
    /// <remarks>
    /// Under the OS reduce-motion setting the theme collapses every spring to the effects-fast spring
    /// and every duration to <see cref="DurationShort1"/>, so a control that reads these keys gets the
    /// accessible behaviour without checking the setting itself.
    /// </remarks>
    public static class Motion
    {
        public const string DurationShort1 = "Shiny.Motion.DurationShort1";
        public const string DurationShort2 = "Shiny.Motion.DurationShort2";
        public const string DurationShort3 = "Shiny.Motion.DurationShort3";
        public const string DurationShort4 = "Shiny.Motion.DurationShort4";
        public const string DurationMedium1 = "Shiny.Motion.DurationMedium1";
        public const string DurationMedium2 = "Shiny.Motion.DurationMedium2";
        public const string DurationMedium3 = "Shiny.Motion.DurationMedium3";
        public const string DurationMedium4 = "Shiny.Motion.DurationMedium4";
        public const string DurationLong1 = "Shiny.Motion.DurationLong1";
        public const string DurationLong2 = "Shiny.Motion.DurationLong2";
        public const string DurationLong3 = "Shiny.Motion.DurationLong3";
        public const string DurationLong4 = "Shiny.Motion.DurationLong4";
        public const string DurationExtraLong1 = "Shiny.Motion.DurationExtraLong1";
        public const string DurationExtraLong2 = "Shiny.Motion.DurationExtraLong2";
        public const string DurationExtraLong3 = "Shiny.Motion.DurationExtraLong3";
        public const string DurationExtraLong4 = "Shiny.Motion.DurationExtraLong4";

        public const string EasingStandard = "Shiny.Motion.EasingStandard";
        public const string EasingStandardAccelerate = "Shiny.Motion.EasingStandardAccelerate";
        public const string EasingStandardDecelerate = "Shiny.Motion.EasingStandardDecelerate";
        public const string EasingEmphasized = "Shiny.Motion.EasingEmphasized";
        public const string EasingEmphasizedAccelerate = "Shiny.Motion.EasingEmphasizedAccelerate";
        public const string EasingEmphasizedDecelerate = "Shiny.Motion.EasingEmphasizedDecelerate";

        public const string SpringSpatialFast = "Shiny.Motion.SpringSpatialFast";
        public const string SpringSpatialDefault = "Shiny.Motion.SpringSpatialDefault";
        public const string SpringSpatialSlow = "Shiny.Motion.SpringSpatialSlow";
        public const string SpringEffectsFast = "Shiny.Motion.SpringEffectsFast";
        public const string SpringEffectsDefault = "Shiny.Motion.SpringEffectsDefault";
        public const string SpringEffectsSlow = "Shiny.Motion.SpringEffectsSlow";
        public const string SpringGlassPress = "Shiny.Motion.SpringGlassPress";
        public const string SpringGlassMorph = "Shiny.Motion.SpringGlassMorph";
    }

    /// <summary>
    /// Surface materials: one <see cref="MaterialRecipe"/> per <see cref="MaterialRole"/>, and a
    /// <c>Brush</c> of each role's solid fill. Apply a role with <see cref="ShinyMaterial.SetRole"/>.
    /// </summary>
    public static class Material
    {
        /// <summary>The <see cref="MaterialRecipe"/> for the bar role.</summary>
        public const string Bar = "Shiny.Material.Bar";
        /// <summary>The <see cref="MaterialRecipe"/> for the sheet role.</summary>
        public const string Sheet = "Shiny.Material.Sheet";
        /// <summary>The <see cref="MaterialRecipe"/> for the popover role.</summary>
        public const string Popover = "Shiny.Material.Popover";
        /// <summary>The <see cref="MaterialRecipe"/> for the card role.</summary>
        public const string Card = "Shiny.Material.Card";
        /// <summary>The <see cref="MaterialRecipe"/> for the control role.</summary>
        public const string Control = "Shiny.Material.Control";
        /// <summary>The <see cref="MaterialRecipe"/> for the scrim role.</summary>
        public const string Scrim = "Shiny.Material.Scrim";

        /// <summary>The bar role's solid fill as a <c>Brush</c> - its background, or its reduced colour when the recipe is glass.</summary>
        public const string BarBrush = "Shiny.Material.BarBrush";
        /// <summary>The sheet role's solid fill as a <c>Brush</c> - its background, or its reduced colour when the recipe is glass.</summary>
        public const string SheetBrush = "Shiny.Material.SheetBrush";
        /// <summary>The popover role's solid fill as a <c>Brush</c> - its background, or its reduced colour when the recipe is glass.</summary>
        public const string PopoverBrush = "Shiny.Material.PopoverBrush";
        /// <summary>The card role's solid fill as a <c>Brush</c> - its background, or its reduced colour when the recipe is glass.</summary>
        public const string CardBrush = "Shiny.Material.CardBrush";
        /// <summary>The control role's solid fill as a <c>Brush</c> - its background, or its reduced colour when the recipe is glass.</summary>
        public const string ControlBrush = "Shiny.Material.ControlBrush";
        /// <summary>The scrim role's solid fill as a <c>Brush</c> - its background, or its reduced colour when the recipe is glass.</summary>
        public const string ScrimBrush = "Shiny.Material.ScrimBrush";
    }

    /// <summary>
    /// Component tokens (<c>{Component}{Variant}{Property}</c>), added per control as it is migrated.
    /// Each defaults to the global role the control used before.
    /// </summary>
    public static class Component
    {
        /// <summary>ShinyButton / ButtonGroup corner (<c>double</c>); defaults to CornerMedium.</summary>
        public const string ButtonContainerShape = "Shiny.Component.ButtonContainerShape";

        /// <summary>The <see cref="Microsoft.Maui.CornerRadius"/> twin of <see cref="ButtonContainerShape"/>.</summary>
        public const string ButtonContainerShapeRadius = "Shiny.Component.ButtonContainerShapeRadius";

        /// <summary>Chip corner (<c>double</c>); defaults to CornerSmall.</summary>
        public const string ChipContainerShape = "Shiny.Component.ChipContainerShape";

        /// <summary>The <see cref="Microsoft.Maui.CornerRadius"/> twin of <see cref="ChipContainerShape"/>.</summary>
        public const string ChipContainerShapeRadius = "Shiny.Component.ChipContainerShapeRadius";
    }
}
