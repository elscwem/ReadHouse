using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using MySqlConnector;

namespace ReadHouse.Pages
{
    public class ReadModel : PageModel
    {
        private readonly IConfiguration _configuration;

        public ReadModel(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public Book? CurrentBook { get; set; }

        public async Task<IActionResult> OnGetAsync(int id)
        {
            string connectionString =
                _configuration.GetConnectionString("DefaultConnection")!;

            try
            {
                await using var connection =
                    new MySqlConnection(connectionString);

                await connection.OpenAsync();

                string sql = @"
                    SELECT Id, Title, Author, FilePath
                    FROM Books
                    WHERE Id = @id";

                await using var command =
                    new MySqlCommand(sql, connection);

                command.Parameters.AddWithValue("@id", id);

                await using var reader =
                    await command.ExecuteReaderAsync();

                if (await reader.ReadAsync())
                {
                    CurrentBook = new Book
                    {
                        Id = reader.GetInt32("Id"),
                        Title = reader.GetString("Title"),
                        Author = reader.GetString("Author"),
                        FilePath = reader.GetString("FilePath")
                    };

                    return Page();
                }

                return NotFound();
            }
            catch (Exception ex)
            {
                return StatusCode(500, ex.Message);
            }
        }

        public class Book
        {
            public int Id { get; set; }
            public string Title { get; set; } = "";
            public string Author { get; set; } = "";
            public string FilePath { get; set; } = "";
        }
    }
}