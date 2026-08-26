using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Task4.Data;
using Task4.Models;
using Task4.Models.ViewModels;
using Task4.Services;

namespace Task4.Controllers;

public class AccountController : Controller
{
    private readonly ApplicationDbContext _dbContext;
    private readonly IPasswordHasher<ApplicationUser> _passwordHasher;
    private readonly EmailQueue _emailQueue;
    private readonly ITimeLimitedDataProtector _emailConfirmationProtector;

    public AccountController(
        ApplicationDbContext dbContext,
        IPasswordHasher<ApplicationUser> passwordHasher,
        IDataProtectionProvider dataProtectionProvider,
        EmailQueue emailQueue)
    {
        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
        _emailQueue = emailQueue;
        _emailConfirmationProtector = dataProtectionProvider
            .CreateProtector("Task4.EmailConfirmation")
            .ToTimeLimitedDataProtector();
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Register()
    {
        return View();
    }

    [AllowAnonymous]
    [HttpPost]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = new ApplicationUser
        {
            Name = model.Name.Trim(),
            Email = NormalizeEmail(model.Email),
            EmailConfirmed = false,
            IsBlocked = false
        };
        user.PasswordHash = _passwordHasher.HashPassword(user, model.Password);

        _dbContext.Users.Add(user);

        try
        {
            await _dbContext.SaveChangesAsync();
        }
        catch (DbUpdateException exception)
        {
            if (!IsUniqueConstraintViolation(exception))
            {
                throw;
            }

            ModelState.AddModelError(nameof(model.Email), "An account with this email already exists.");
            return View(model);
        }

        var token = _emailConfirmationProtector.Protect(
            user.Id.ToString(),
            lifetime: TimeSpan.FromDays(1));
        var confirmationUrl = Url.Action(
            nameof(ConfirmEmail),
            "Account",
            new { userId = user.Id, token },
            Request.Scheme)!;

        var encodedName = HtmlEncoder.Default.Encode(user.Name);
        var encodedUrl = HtmlEncoder.Default.Encode(confirmationUrl);
        var htmlContent = $"<p>Hello {encodedName},</p><p><a href=\"{encodedUrl}\">Confirm your email</a></p>";

        _emailQueue.Enqueue(new EmailMessage
        {
            Recipient = user.Email,
            Subject = "Confirm your email",
            HtmlContent = htmlContent
        });

        TempData["StatusMessage"] =
            "Registration completed successfully. Check your email for the confirmation link.";

        return RedirectToAction(nameof(Login));
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Login(string? returnUrl = null, bool sessionEnded = false)
    {
        if (sessionEnded)
        {
            TempData["ErrorMessage"] = "Your session ended because the account is blocked or no longer exists.";
        }

        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [AllowAnonymous]
    [HttpPost]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var email = NormalizeEmail(model.Email);
        var user = await _dbContext.Users
            .SingleOrDefaultAsync(item => item.Email == email);

        if (user is null)
        {
            ModelState.AddModelError(string.Empty, "Invalid email or password.");
            return View(model);
        }

        var passwordResult = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, model.Password);

        if (passwordResult == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError(string.Empty, "Invalid email or password.");
            return View(model);
        }

        if (user.IsBlocked)
        {
            ModelState.AddModelError(string.Empty, "This account is blocked.");
            return View(model);
        }

        user.LastLoginAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync();

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.Email)
        };
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);

        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity),
            new AuthenticationProperties { IsPersistent = model.RememberMe });

        if (Url.IsLocalUrl(model.ReturnUrl))
        {
            return LocalRedirect(model.ReturnUrl);
        }

        return RedirectToAction("Index", "Users");
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction(nameof(Login));
    }

    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> ConfirmEmail(
        int? userId,
        string? token)
    {
        if (userId is null || string.IsNullOrWhiteSpace(token))
        {
            return InvalidConfirmationLink();
        }

        try
        {
            var protectedUserId = _emailConfirmationProtector.Unprotect(token);

            if (!int.TryParse(protectedUserId, out var tokenUserId) ||
                tokenUserId != userId.Value)
            {
                return InvalidConfirmationLink();
            }
        }
        catch (CryptographicException)
        {
            return InvalidConfirmationLink();
        }

        var user = await _dbContext.Users.FindAsync(new object[] { userId.Value });

        if (user is null)
        {
            return InvalidConfirmationLink();
        }

        user.EmailConfirmed = true;
        await _dbContext.SaveChangesAsync();
        TempData["StatusMessage"] = "Email confirmed successfully.";

        return RedirectToAction(nameof(Login));
    }

    private IActionResult InvalidConfirmationLink()
    {
        TempData["ErrorMessage"] = "The email confirmation link is invalid or has expired.";
        return RedirectToAction(nameof(Login));
    }

    private static string NormalizeEmail(string email)
    {
        return email.Trim().ToLowerInvariant();
    }

    private static bool IsUniqueConstraintViolation(DbUpdateException exception)
    {
        var sqliteException = exception.InnerException as SqliteException;

        return sqliteException != null &&
               sqliteException.SqliteErrorCode == 19 &&
               sqliteException.SqliteExtendedErrorCode == 2067;
    }
}
