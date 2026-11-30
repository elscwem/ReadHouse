using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using MySqlConnector;

namespace ReadHouse.Pages;

public class LoginModel : PageModel
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<LoginModel> _logger;

    public LoginModel(IConfiguration configuration, ILogger<LoginModel> logger)
    {
        _configuration = configuration;
        _logger = logger;
    }

    [BindProperty(SupportsGet = true)]
    public string? ReturnUrl { get; set; }

    [BindProperty]
    [Required(ErrorMessage = "Zadej e-mail.")]
    [EmailAddress(ErrorMessage = "Zadej platný e-mail.")]
    public string Email { get; set; } = "";

    [BindProperty]
    [Required(ErrorMessage = "Zadej heslo.")]
    public string Password { get; set; } = "";

    public IActionResult OnGet()
    {
        if (User.Identity?.IsAuthenticated == true)
            return LocalRedirect(GetSafeReturnUrl());

        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
            return Page();

        var connectionString = _configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            _logger.LogError("The database connection string is not configured.");
            ModelState.AddModelError(string.Empty, "Přihlášení se dočasně nepodařilo. Zkus to prosím později.");
            return Page();
        }

        try
        {
            await using var connection = new MySqlConnection(connectionString);
            await connection.OpenAsync();

            await using var command = new MySqlCommand(
                "SELECT Id, Username, Email, PasswordHash FROM Users WHERE Email = @Email LIMIT 1",
                connection);
            command.Parameters.AddWithValue("@Email", Email);

            await using var reader = await command.ExecuteReaderAsync();
            if (!await reader.ReadAsync() || !VerifyPassword(Password, reader.GetString("PasswordHash")))
            {
                ModelState.AddModelError(string.Empty, "E-mail nebo heslo není správné.");
                return Page();
            }

            var userId = reader.GetInt32("Id").ToString();
            var username = reader.GetString("Username");
            var email = reader.GetString("Email");
            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, userId),
                new Claim(ClaimTypes.Name, username),
                new Claim(ClaimTypes.Email, email)
            };
            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(identity));

            return LocalRedirect(GetSafeReturnUrl());
        }
        catch (MySqlException ex)
        {
            _logger.LogError(ex, "Database error while signing in to ReadHouse.");
            ModelState.AddModelError(string.Empty, "Přihlášení se dočasně nepodařilo. Zkus to prosím později.");
            return Page();
        }
    }

    public async Task<IActionResult> OnPostLogoutAsync()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToPage("/Index");
    }

    private static bool VerifyPassword(string password, string storedHash)
    {
        var parts = storedHash.Split('$');
        if (parts.Length != 3 || parts[0] != "PBKDF2")
            return false;

        try
        {
            var salt = Convert.FromBase64String(parts[1]);
            var expectedHash = Convert.FromBase64String(parts[2]);
            if (salt.Length != 16 || expectedHash.Length != 32)
                return false;

            var actualHash = Rfc2898DeriveBytes.Pbkdf2(
                password, salt, 600000, HashAlgorithmName.SHA256, expectedHash.Length);
            return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private string GetSafeReturnUrl()
    {
        return Url.IsLocalUrl(ReturnUrl) ? ReturnUrl! : "/";
    }
}
