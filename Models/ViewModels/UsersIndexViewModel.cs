namespace Task4.Models.ViewModels;

public class UsersIndexViewModel
{
    public List<UserListItemViewModel> Users { get; set; } = new List<UserListItemViewModel>();

    public string? Filter { get; set; }

    public string SortBy { get; set; } = string.Empty;

    public string SortDirection { get; set; } = string.Empty;

    public bool IsSortedBy(string column)
    {
        return SortBy == column;
    }

    public string GetNextSortDirection(string column)
    {
        if (IsSortedBy(column) && SortDirection == "asc")
        {
            return "desc";
        }

        return "asc";
    }
}
