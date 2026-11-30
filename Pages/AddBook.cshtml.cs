
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using MySqlConnector;

namespace ReadHouse.Pages
{
    public class AddBookModel : PageModel
    {
        private readonly IConfiguration _configuration;
        private readonly IWebHostEnvironment _environment;

        public AddBookModel(
            IConfiguration configuration,
            IWebHostEnvironment environment)
        {
            _configuration = configuration;
            _environment = environment;
        }

        [BindProperty]
        [Required(ErrorMessage = "Zadej název knihy.")]
        public string Title { get; set; } = "";

        [BindProperty]
        [Required(ErrorMessage = "Zadej autora.")]
        public string Author { get; set; } = "";

        [BindProperty]
        public string Genre { get; set; } = "";

        [BindProperty]
        public string Description { get; set; } = "";

        [BindProperty]
        public IFormFile? BookFile { get; set; }

        [BindProperty]
        public IFormFile? CoverFile { get; set; }

        public string? ErrorMessage { get; set; }

        public void OnGet()
        {
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (User.Identity?.IsAuthenticated != true)
                return RedirectToPage("/Login");

            if (!ModelState.IsValid)
                return Page();

            if (BookFile == null || BookFile.Length == 0)
            {
                ErrorMessage = "Vyber soubor EPUB.";
                return Page();
            }

            if (Path.GetExtension(BookFile.FileName)
                .ToLowerInvariant() != ".epub")
            {
                ErrorMessage = "Povolený je pouze formát EPUB.";
                return Page();
            }

            if (BookFile.Length > 30 * 1024 * 1024)
            {
                ErrorMessage = "Soubor může mít maximálně 30 MB.";
                return Page();
            }

            if (CoverFile != null)
            {
                string extension = Path.GetExtension(CoverFile.FileName)
                    .ToLowerInvariant();

                string[] allowedExtensions =
                    { ".jpg", ".jpeg", ".png", ".webp" };

                if (!allowedExtensions.Contains(extension))
                {
                    ErrorMessage = "Obálka musí být JPG, PNG nebo WEBP.";
                    return Page();
                }

                if (CoverFile.Length > 5 * 1024 * 1024)
                {
                    ErrorMessage = "Obálka může mít maximálně 5 MB.";
                    return Page();
                }
            }

            string? userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (!int.TryParse(userId, out int parsedUserId))
                return RedirectToPage("/Login");

            string? bookFileName = null;
            string? coverFileName = null;

            string booksDirectory = Path.Combine(
                _environment.WebRootPath, "books");

            string coversDirectory = Path.Combine(
                _environment.WebRootPath, "covers");

            Directory.CreateDirectory(booksDirectory);
            Directory.CreateDirectory(coversDirectory);

            try
            {
                // Ověření, že soubor začíná ZIP signaturou EPUB.
                await using (var stream = BookFile.OpenReadStream())
                {
                    byte[] signature = new byte[2];
                    int bytesRead = await stream.ReadAsync(signature);

                    if (bytesRead != 2 ||
                        signature[0] != 0x50 ||
                        signature[1] != 0x4B)
                    {
                        ErrorMessage = "Soubor není platný EPUB archiv.";
                        return Page();
                    }
                }

                bookFileName = $"{Guid.NewGuid():N}.epub";

                string bookPath = Path.Combine(
                    booksDirectory, bookFileName);

                await using (var stream = new FileStream(
                    bookPath, FileMode.CreateNew))
                {
                    await BookFile.CopyToAsync(stream);
                }

                if (CoverFile != null && CoverFile.Length > 0)
                {
                    string extension = Path.GetExtension(
                        CoverFile.FileName).ToLowerInvariant();

                    coverFileName = $"{Guid.NewGuid():N}{extension}";

                    string coverPath = Path.Combine(
                        coversDirectory, coverFileName);

                    await using var stream = new FileStream(
                        coverPath, FileMode.CreateNew);

                    await CoverFile.CopyToAsync(stream);
                }

                string connectionString =
                    _configuration.GetConnectionString(
                        "DefaultConnection")!;

                await using var connection =
                    new MySqlConnection(connectionString);

                await connection.OpenAsync();

                await using var transaction =
                    await connection.BeginTransactionAsync();

                try
                {
                    string sql = @"
                        INSERT INTO Books
                        (Title, Author, Genre, Description,
                         FilePath, CoverPath, FileFormat)
                        VALUES
                        (@Title, @Author, @Genre, @Description,
                         @FilePath, @CoverPath, 'EPUB');";

                    await using var command = new MySqlCommand(
                        sql, connection, transaction);

                    command.Parameters.AddWithValue("@Title", Title);
                    command.Parameters.AddWithValue("@Author", Author);
                    command.Parameters.AddWithValue("@Genre", Genre);
                    command.Parameters.AddWithValue(
                        "@Description", Description);
                    command.Parameters.AddWithValue(
                        "@FilePath", "/books/" + bookFileName);
                    command.Parameters.AddWithValue(
                        "@CoverPath",
                        coverFileName == null
                            ? DBNull.Value
                            : "/covers/" + coverFileName);

                    await command.ExecuteNonQueryAsync();

                    long bookId = command.LastInsertedId;

                    string linkSql = @"
                        INSERT INTO UserBooks (UserId, BookId)
                        VALUES (@UserId, @BookId);";

                    await using var linkCommand = new MySqlCommand(
                        linkSql, connection, transaction);

                    linkCommand.Parameters.AddWithValue(
                        "@UserId", parsedUserId);

                    linkCommand.Parameters.AddWithValue(
                        "@BookId", bookId);

                    await linkCommand.ExecuteNonQueryAsync();

                    await transaction.CommitAsync();
                }
                catch
                {
                    await transaction.RollbackAsync();
                    throw;
                }

                return RedirectToPage("/Library");
            }
            catch (Exception)
            {
                if (bookFileName != null)
                {
                    string path = Path.Combine(
                        booksDirectory, bookFileName);

                    if (System.IO.File.Exists(path))
                        System.IO.File.Delete(path);
                }

                if (coverFileName != null)
                {
                    string path = Path.Combine(
                        coversDirectory, coverFileName);

                    if (System.IO.File.Exists(path))
                        System.IO.File.Delete(path);
                }

                ErrorMessage =
                    "Knihu se nepodařilo uložit. Zkontroluj připojení k databázi.";

                return Page();
            }
        }
    }
}
