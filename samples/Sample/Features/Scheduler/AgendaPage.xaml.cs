namespace Sample.Features.Scheduler;

public partial class AgendaPage : ContentPage
{
    public AgendaPage()
    {
        InitializeComponent();
        SampleSourceCode.Attach(this);

        var localOffset = TimeZoneInfo.Local.BaseUtcOffset;
        var targetOffset = localOffset + TimeSpan.FromHours(3);
        var tz = TimeZoneInfo.GetSystemTimeZones()
            .FirstOrDefault(t => t.BaseUtcOffset == targetOffset)
            ?? TimeZoneInfo.GetSystemTimeZones()
                .OrderBy(t => Math.Abs((t.BaseUtcOffset - targetOffset).TotalMinutes))
                .First();
        AgendaView.AdditionalTimezones.Add(tz);
    }

    /// <summary>Scrolls to an hour before now, the way the agenda opens on today.</summary>
    async void OnNowClicked(object? sender, EventArgs e)
        => await AgendaView.ScrollToTimeAsync(DateTime.Now.TimeOfDay - TimeSpan.FromHours(1), animate: true);

    /// <summary>Asks the provider again without swapping it, staying where the day is scrolled.</summary>
    async void OnReloadClicked(object? sender, EventArgs e) => await AgendaView.ReloadAsync();
}
