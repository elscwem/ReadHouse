using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using MySqlConnector;
using System.Security.Claims;

namespace ReadHouse.Pages
{
    public class LibraryModel : PageModel
    {
        private readonly IConfiguration _configuration;

        public LibraryModel(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        [BindProperty(SupportsGet = true)]
        public string SearchTerm { get; set; } = string.Empty;

        public List<Book> Books { get; set; } = new();

        public string? ErrorMessage { get; set; }

        public async Task<IActionResult> OnGetAsync()
        {
            if (User.Identity?.IsAuthenticated != true)
                return RedirectToPage("/Login");

            string userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier)!;

            string connectionString =
                _configuration.GetConnectionString("DefaultConnection")!;

            try
            {
                await using var connection =
                    new MySqlConnection(connectionString);

                await connection.OpenAsync();

                string sql = @"
                    SELECT b.Id, b.Title, b.Author, b.Genre,
                           b.Description, b.FilePath, b.CoverPath,
                           b.FileFormat, b.PublicationYear
                    FROM Books b
                    INNER JOIN UserBooks ub ON b.Id = ub.BookId
                    WHERE ub.UserId = @userId
                    AND (
                        @search = ''
                        OR b.Title LIKE @pattern
                        OR b.Author LIKE @pattern
                    )
                    ORDER BY ub.AddedAt DESC;";

                await using var command =
                    new MySqlCommand(sql, connection);

                command.Parameters.AddWithValue("@userId", userId);
                command.Parameters.AddWithValue("@search", SearchTerm);
                command.Parameters.AddWithValue(
                    "@pattern", $"%{SearchTerm}%");

                await using var reader =
                    await command.ExecuteReaderAsync();

                while (await reader.ReadAsync())
                {
                    Books.Add(new Book
                    {
                        Id = reader.GetInt32("Id"),
                        Title = reader.GetString("Title"),
                        Author = reader.GetString("Author"),
                        Genre = reader.IsDBNull(reader.GetOrdinal("Genre"))
                            ? ""
                            : reader.GetString("Genre"),
                        Description = reader.IsDBNull(reader.GetOrdinal("Description"))
                            ? ""
                            : reader.GetString("Description"),
                        FilePath = reader.GetString("FilePath"),
                        CoverPath = reader.IsDBNull(reader.GetOrdinal("CoverPath"))
                            ? ""
                            : reader.GetString("CoverPath"),
                        FileFormat = reader.GetString("FileFormat"),
                        PublicationYear = reader.IsDBNull(reader.GetOrdinal("PublicationYear"))
                            ? null
                            : reader.GetInt32("PublicationYear")
                    });
                }

                return Page();
            }
            catch (Exception ex)
            {
                ErrorMessage = ex.Message;
                return Page();
            }
        }
    }

    public class Book
    {
        public int Id { get; set; }
        public string Title { get; set; } = "";
        public string Author { get; set; } = "";
        public string Genre { get; set; } = "";
        public string Description { get; set; } = "";
        public string FilePath { get; set; } = "";
        public string CoverPath { get; set; } = "";
        public string FileFormat { get; set; } = "";
        public int? PublicationYear { get; set; }
    }
}