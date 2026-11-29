using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using MySqlConnector;
using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;

namespace ReadHouse.Pages;

public class RegisterModel : PageModel
{
    private readonly IConfiguration _configuration;

    public RegisterModel(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    [BindProperty]
    public RegisterInput Input { get; set; } = new();

    public bool Registered { get; set; } = false;

    public class RegisterInput
    {
        [Required(ErrorMessage = "Zadej uživatelské jméno.")]
        public string Username { get; set; } = "";

        [Required(ErrorMessage = "Zadej e-mail.")]
        [EmailAddress(ErrorMessage = "Zadej platný e-mail.")]
        public string Email { get; set; } = "";

        [Required(ErrorMessage = "Zadej heslo.")]
        [MinLength(8, ErrorMessage = "Heslo musí mít alespoň 8 znaků.")]
        public string Password { get; set; } = "";

        [Required(ErrorMessage = "Potvrď heslo.")]
        [Compare("Password", ErrorMessage = "Hesla se neshodují.")]
        public string ConfirmPassword { get; set; } = "";
    }

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
            return Page();

        string connectionString =
            _configuration.GetConnectionString("DefaultConnection")!;

        try
        {
            await using var connection =
                new MySqlConnection(connectionString);

            await connection.OpenAsync();

            // Kontrola, zda e-mail již existuje
            var checkCommand = new MySqlCommand(
                "SELECT COUNT(*) FROM Users WHERE Email = @Email",
                connection);

            checkCommand.Parameters.AddWithValue("@Email", Input.Email);

            long count = Convert.ToInt64(
                await checkCommand.ExecuteScalarAsync());

            if (count > 0)
            {
                ModelState.AddModelError(
                    "Input.Email",
                    "Tento e-mail už je registrovaný.");

                return Page();
            }

            // Bezpečné zahashování hesla pomocí PBKDF2
            byte[] salt = RandomNumberGenerator.GetBytes(16);

            byte[] hash = Rfc2898DeriveBytes.Pbkdf2(
                Input.Password,
                salt,
                600000,
                HashAlgorithmName.SHA256,
                32);

            string passwordHash =
                $"PBKDF2${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";

            // Uložení uživatele do databáze
            var insertCommand = new MySqlCommand(
                @"INSERT INTO Users
                  (Username, Email, PasswordHash)
                  VALUES (@Username, @Email, @PasswordHash)",
                connection);

            insertCommand.Parameters.AddWithValue(
                "@Username", Input.Username);

            insertCommand.Parameters.AddWithValue(
                "@Email", Input.Email);

            insertCommand.Parameters.AddWithValue(
                "@PasswordHash", passwordHash);

            await insertCommand.ExecuteNonQueryAsync();

            Registered = true;
            return Page();
        }
        catch (Exception)
        {
            ModelState.AddModelError(
                string.Empty,
                "Registrace se nezdařila. Zkus to prosím znovu.");

            return Page();
        }
    }
}