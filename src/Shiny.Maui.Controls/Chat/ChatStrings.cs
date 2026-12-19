using System.Globalization;

namespace Shiny.Maui.Controls.Chat;

/// <summary>
/// Every word <see cref="ChatView"/> and <see cref="ChatEntryView"/> put on screen, English by default.
/// Assign a new instance to <see cref="ChatView.Strings"/> (or <see cref="ChatEntryView.Strings"/>) to
/// show the chat in another language; changing a property on the instance already assigned is not noticed.
/// </summary>
public class ChatStrings
{
    // ------- typing / unread / connection -------

    /// <summary>The name used for a typing user the session does not know.</summary>
    public string SomeoneText { get; set; } = "Someone";

    /// <summary>The name shown over a message from a user the session does not know.</summary>
    public string UnknownText { get; set; } = "Unknown";

    /// <summary>One person typing; <c>{0}</c> is their name.</summary>
    public string OneTypingText { get; set; } = "{0} is typing…";

    /// <summary>Two people typing; <c>{0}</c> and <c>{1}</c> are their names.</summary>
    public string TwoTypingText { get; set; } = "{0}, {1} are typing…";

    /// <summary>Three people typing; <c>{0}</c>, <c>{1}</c> and <c>{2}</c> are their names.</summary>
    public string ThreeTypingText { get; set; } = "{0}, {1}, {2} are typing…";

    /// <summary>Four or more people typing.</summary>
    public string ManyTypingText { get; set; } = "Multiple people are typing…";

    /// <summary>The pill shown when one message arrives while scrolled up.</summary>
    public string NewMessageText { get; set; } = "1 New Message";

    /// <summary>The pill shown when several messages arrive while scrolled up; <c>{0}</c> is the count.</summary>
    public string NewMessagesText { get; set; } = "{0} New Messages";

    /// <summary>The banner while the session reconnects.</summary>
    public string ReconnectingText { get; set; } = "Reconnecting…";

    /// <summary>The banner while the session is offline.</summary>
    public string OfflineText { get; set; } = "You are offline";

    /// <summary>The button under a load error.</summary>
    public string RetryText { get; set; } = "Retry";

    // ------- message status -------

    /// <summary>Under an own message that is still going out.</summary>
    public string SendingText { get; set; } = "Sending…";

    /// <summary>Under an own message that failed to send.</summary>
    public string FailedText { get; set; } = "Failed to send";

    /// <summary>
    /// How <see cref="FailedText"/> is shown under the message, where a tap offers Retry ({0} is <see cref="FailedText"/>).
    /// MAUI only: Blazor shows a Retry button beside the text instead.
    /// </summary>
    public string FailedTapToRetryText { get; set; } = "{0} – tap to retry";

    /// <summary>Under an own message the provider rejected without giving a reason.</summary>
    public string RejectedText { get; set; } = "Not delivered";

    /// <summary>Under an own message someone else has read.</summary>
    public string ReadText { get; set; } = "Read";

    /// <summary>The timestamp of an edited message; <c>{0}</c> is the timestamp.</summary>
    public string EditedText { get; set; } = "{0} · edited";

    /// <summary>The time of a message sent today. Null uses the culture's short time.</summary>
    public string? TimeFormat { get; set; }

    /// <summary>The date and time of an older message. Null uses the culture's abbreviated month and day with its short time.</summary>
    public string? DateTimeFormat { get; set; }

    // ------- bubble actions -------

    /// <summary>The bubble action that opens the reaction picker.</summary>
    public string ReactText { get; set; } = "React";

    /// <summary>The bubble action that copies the message.</summary>
    public string CopyText { get; set; } = "Copy";

    /// <summary>The bubble action that edits an own message.</summary>
    public string EditText { get; set; } = "Edit";

    /// <summary>The bubble action that deletes an own message, and the delete confirmation's title and button.</summary>
    public string DeleteText { get; set; } = "Delete";

    /// <summary>The delete confirmation's message.</summary>
    public string DeleteConfirmText { get; set; } = "Delete this message?";

    /// <summary>What a screen reader says for the "⋯" buttons on a bubble and in the composer.</summary>
    public string MoreActionsText { get; set; } = "More actions";

    /// <summary>The cancel button of the action sheets and the delete confirmation.</summary>
    public string CancelText { get; set; } = "Cancel";

    // ------- composer -------

    /// <summary>The attach sheet's title, and what a screen reader says for the attach button.</summary>
    public string AttachImageText { get; set; } = "Attach image";

    /// <summary>The attach sheet's photo library choice.</summary>
    public string GalleryText { get; set; } = "Gallery";

    /// <summary>The attach sheet's camera choice.</summary>
    public string CameraText { get; set; } = "Camera";

    /// <summary>The banner over the composer while editing.</summary>
    public string EditingMessageText { get; set; } = "Editing message";

    /// <summary>The send button while editing.</summary>
    public string SaveText { get; set; } = "Save";

    /// <summary>The link button's name and the link prompts' title.</summary>
    public string LinkText { get; set; } = "Link";

    /// <summary>The link prompt that asks for the text.</summary>
    public string LinkDisplayText { get; set; } = "Link text";

    /// <summary>The link prompt that asks for the address.</summary>
    public string LinkUrlText { get; set; } = "Link URL";

    /// <summary>The bold button's name.</summary>
    public string BoldText { get; set; } = "Bold";

    /// <summary>The italic button's name.</summary>
    public string ItalicText { get; set; } = "Italic";

    /// <summary>The underline button's name.</summary>
    public string UnderlineText { get; set; } = "Underline";

    /// <summary>The strikethrough button's name.</summary>
    public string StrikethroughText { get; set; } = "Strikethrough";

    /// <summary>The code button's name.</summary>
    public string CodeText { get; set; } = "Code";

    /// <summary>The word a format button inserts for bold when nothing is selected.</summary>
    public string BoldPlaceholderText { get; set; } = "bold";

    /// <summary>The word a format button inserts for italic when nothing is selected.</summary>
    public string ItalicPlaceholderText { get; set; } = "italic";

    /// <summary>The word a format button inserts for underline when nothing is selected.</summary>
    public string UnderlinePlaceholderText { get; set; } = "underline";

    /// <summary>The word a format button inserts for strikethrough when nothing is selected.</summary>
    public string StrikethroughPlaceholderText { get; set; } = "strike";

    /// <summary>The word a format button inserts for code when nothing is selected.</summary>
    public string CodePlaceholderText { get; set; } = "code";


    internal string FormatTyping(IReadOnlyList<string> names) => names.Count switch
    {
        0 => string.Empty,
        1 => string.Format(CultureInfo.CurrentCulture, this.OneTypingText, names[0]),
        2 => string.Format(CultureInfo.CurrentCulture, this.TwoTypingText, names[0], names[1]),
        3 => string.Format(CultureInfo.CurrentCulture, this.ThreeTypingText, names[0], names[1], names[2]),
        _ => this.ManyTypingText
    };

    internal string FormatNewMessages(int count) => count == 1
        ? this.NewMessageText
        : string.Format(CultureInfo.CurrentCulture, this.NewMessagesText, count);

    internal string FormatEdited(string timestamp)
        => string.Format(CultureInfo.CurrentCulture, this.EditedText, timestamp);

    internal string FormatTimestamp(DateTimeOffset timestamp, DateTime today)
    {
        var culture = CultureInfo.CurrentCulture;
        if (timestamp.Date == today)
            return timestamp.ToString(this.TimeFormat ?? "t", culture);

        return timestamp.ToString(this.DateTimeFormat ?? DefaultDateTimeFormat(culture), culture);
    }

    /// <summary>The culture's month-day pattern with the month abbreviated, then its short time ("MMM d, h:mm tt" in English).</summary>
    static string DefaultDateTimeFormat(CultureInfo culture)
    {
        var format = culture.DateTimeFormat;
        var monthDay = format.MonthDayPattern.Replace("MMMM", "MMM", StringComparison.Ordinal);
        var separator = culture.TwoLetterISOLanguageName == "en" ? ", " : " ";
        return monthDay + separator + format.ShortTimePattern;
    }
}
