namespace Task4.Services;

public class EmailMessage
{
    public string Recipient { get; set; } = string.Empty;

    public string Subject { get; set; } = string.Empty;

    public string HtmlContent { get; set; } = string.Empty;
}
