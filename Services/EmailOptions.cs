namespace Task4.Services;

public class EmailOptions
{
    public const string SectionName = "Email";

    public string ApiKey { get; set; } = string.Empty;

    public string Sender { get; set; } = string.Empty;

    public string ApiUrl { get; set; } = string.Empty;
}
