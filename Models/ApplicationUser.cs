namespace Task4.Models;

public class ApplicationUser
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string PasswordHash { get; set; } = string.Empty;

    public DateTime? LastLoginAt { get; set; }

    public bool IsBlocked { get; set; }

    public bool EmailConfirmed { get; set; }
}
