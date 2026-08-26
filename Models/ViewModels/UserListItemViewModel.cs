namespace Task4.Models.ViewModels;

public class UserListItemViewModel
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public DateTime? LastLoginAt { get; set; }

    public bool EmailConfirmed { get; set; }

    public bool IsBlocked { get; set; }

    public string Status
    {
        get
        {
            if (IsBlocked)
            {
                return "Blocked";
            }

            if (EmailConfirmed)
            {
                return "Active";
            }

            return "Unverified";
        }
    }

    public string StatusBadgeClass
    {
        get
        {
            if (IsBlocked)
            {
                return "text-bg-danger";
            }

            if (EmailConfirmed)
            {
                return "text-bg-success";
            }

            return "text-bg-secondary";
        }
    }
}
