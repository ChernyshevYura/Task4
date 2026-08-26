using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Task4.Data;
using Task4.Models;
using Task4.Models.ViewModels;

namespace Task4.Controllers;

[Authorize]
public class UsersController : Controller
{
    private readonly ApplicationDbContext _dbContext;

    public UsersController(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        string? filter,
        string? sortBy,
        string? sortDirection)
    {
        string? normalizedFilter = null;
        if (!string.IsNullOrWhiteSpace(filter))
        {
            normalizedFilter = filter.Trim();
        }

        var normalizedSortBy = NormalizeSortBy(sortBy);
        var normalizedSortDirection = NormalizeSortDirection(sortDirection, normalizedSortBy);

        var query = _dbContext.Users.AsNoTracking();

        if (normalizedFilter is not null)
        {
            var searchText = normalizedFilter.ToLower();
            query = query.Where(user =>
                user.Name.ToLower().Contains(searchText) ||
                (user.Email.ToLower().Contains(searchText)));
        }

        query = ApplySorting(query, normalizedSortBy, normalizedSortDirection);

        var users = await query
            .Select(user => new UserListItemViewModel
            {
                Id = user.Id,
                Name = user.Name,
                Email = user.Email,
                LastLoginAt = user.LastLoginAt,
                EmailConfirmed = user.EmailConfirmed,
                IsBlocked = user.IsBlocked
            })
            .ToListAsync();

        return View(new UsersIndexViewModel
        {
            Users = users,
            Filter = normalizedFilter,
            SortBy = normalizedSortBy,
            SortDirection = normalizedSortDirection
        });
    }

    [HttpPost]
    public async Task<IActionResult> Block(int[]? selectedUserIds)
    {
        var users = await FindSelectedUsersAsync(selectedUserIds);

        foreach (var user in users)
        {
            user.IsBlocked = true;
        }

        await _dbContext.SaveChangesAsync();
        TempData["StatusMessage"] = CreateOperationMessage(users.Count, "blocked");

        if (IncludesCurrentUser(users))
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login", "Account");
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Unblock(int[]? selectedUserIds)
    {
        var users = await FindSelectedUsersAsync(selectedUserIds);

        foreach (var user in users)
        {
            user.IsBlocked = false;
        }

        await _dbContext.SaveChangesAsync();
        TempData["StatusMessage"] = CreateOperationMessage(users.Count, "unblocked");

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int[]? selectedUserIds)
    {
        var users = await FindSelectedUsersAsync(selectedUserIds);
        var includesCurrentUser = IncludesCurrentUser(users);

        _dbContext.Users.RemoveRange(users);
        await _dbContext.SaveChangesAsync();
        TempData["StatusMessage"] = CreateOperationMessage(users.Count, "deleted");

        if (includesCurrentUser)
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login", "Account");
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> DeleteUnverified()
    {
        var users = await _dbContext.Users
            .Where(user => !user.EmailConfirmed && !user.IsBlocked)
            .ToListAsync();
        var includesCurrentUser = IncludesCurrentUser(users);

        _dbContext.Users.RemoveRange(users);
        await _dbContext.SaveChangesAsync();
        TempData["StatusMessage"] = CreateOperationMessage(users.Count, "deleted");

        if (includesCurrentUser)
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login", "Account");
        }

        return RedirectToAction(nameof(Index));
    }

    private static string NormalizeSortBy(string? sortBy)
    {
        var normalizedSortBy = sortBy?.Trim().ToLowerInvariant();

        switch (normalizedSortBy)
        {
            case "name":
                return "name";
            case "email":
                return "email";
            case "status":
                return "status";
            case "lastlogin":
                return "lastLogin";
            default:
                return "lastLogin";
        }
    }

    private static string NormalizeSortDirection(string? sortDirection, string sortBy)
    {
        var normalizedDirection = sortDirection?.Trim().ToLowerInvariant();

        if (normalizedDirection == "asc" || normalizedDirection == "desc")
        {
            return normalizedDirection;
        }

        if (sortBy == "lastLogin")
        {
            return "desc";
        }

        return "asc";
    }

    private static IQueryable<ApplicationUser> ApplySorting(
        IQueryable<ApplicationUser> query,
        string sortBy,
        string sortDirection)
    {
        switch (sortBy)
        {
            case "name":
                if (sortDirection == "desc")
                {
                    return query.OrderByDescending(user => user.Name.ToLower());
                }

                return query.OrderBy(user => user.Name.ToLower());

            case "email":
                if (sortDirection == "desc")
                {
                    return query.OrderByDescending(user => user.Email.ToLower());
                }

                return query.OrderBy(user => user.Email.ToLower());

            case "status":
                if (sortDirection == "desc")
                {
                    return query
                        .OrderByDescending(user => !user.IsBlocked && !user.EmailConfirmed)
                        .ThenByDescending(user => user.IsBlocked);
                }

                return query
                    .OrderByDescending(user => !user.IsBlocked && user.EmailConfirmed)
                    .ThenByDescending(user => user.IsBlocked);

            default:
                if (sortDirection == "asc")
                {
                    return query
                        .OrderByDescending(user => user.LastLoginAt.HasValue)
                        .ThenBy(user => user.LastLoginAt);
                }

                return query
                    .OrderByDescending(user => user.LastLoginAt.HasValue)
                    .ThenByDescending(user => user.LastLoginAt);
        }
    }

    private async Task<List<ApplicationUser>> FindSelectedUsersAsync(int[]? selectedUserIds)
    {
        if (selectedUserIds == null || selectedUserIds.Length == 0)
        {
            return new List<ApplicationUser>();
        }

        return await _dbContext.Users
            .Where(user => selectedUserIds.Contains(user.Id))
            .ToListAsync();
    }

    private bool IncludesCurrentUser(IEnumerable<ApplicationUser> users)
    {
        return int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var currentUserId) &&
               users.Any(user => user.Id == currentUserId);
    }

    private static string CreateOperationMessage(int count, string operation)
    {
        if (count == 1)
        {
            return $"1 user was {operation}.";
        }

        return $"{count} users were {operation}.";
    }
}
