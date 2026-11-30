using BookStore.Domain.Books;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace BookStore.Infrastructure.Persistence.Seeding;

/// <summary>
/// Applies migrations and adds a few sample books on first run so the grid is
/// not empty. Does nothing if the store already has books.
/// </summary>
public sealed class BookSeeder(BookStoreDbContext db, TimeProvider timeProvider, ILogger<BookSeeder> logger)
{
    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        await db.Database.MigrateAsync(cancellationToken);

        if (await db.Books.AnyAsync(cancellationToken))
        {
            return;
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var books = SampleBooks.Select(s => Book.Create(s.Info, s.Genre, s.Price, s.Stock, description: null, now)).ToList();

        db.Books.AddRange(books);
        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Seeded {BookCount} sample books", books.Count);
    }

    private static BibliographicInfo FromOpenLibrary(string key, string title, string author, string isbn, int year) =>
        new(title, author, isbn, year, $"https://covers.openlibrary.org/b/isbn/{isbn}-M.jpg", key);

    private static readonly (BibliographicInfo Info, Genre Genre, decimal Price, int Stock)[] SampleBooks =
    [
        (FromOpenLibrary("/works/OL893415W", "Dune", "Frank Herbert", "9780441172719", 1965), Genre.SciFi, 18.99m, 12),
        (FromOpenLibrary("/works/OL1168083W", "Nineteen Eighty-Four", "George Orwell", "9780451524935", 1949), Genre.SciFi, 9.99m, 20),
        (FromOpenLibrary("/works/OL262758W", "The Hobbit", "J.R.R. Tolkien", "9780547928227", 1937), Genre.Fantasy, 14.50m, 8),
        (FromOpenLibrary("/works/OL27448W", "The Lord of the Rings", "J.R.R. Tolkien", "9780544003415", 1954), Genre.Fantasy, 29.99m, 4),
        (FromOpenLibrary("/works/OL66554W", "Pride and Prejudice", "Jane Austen", "9780141439518", 1813), Genre.Fiction, 7.99m, 15),
        (FromOpenLibrary("/works/OL45804W", "Fantastic Mr Fox", "Roald Dahl", "9780142410349", 1970), Genre.Children, 6.99m, 25),
        (FromOpenLibrary("/works/OL82563W", "Harry Potter and the Philosopher's Stone", "J. K. Rowling", "9780590353427", 1997), Genre.Children, 10.99m, 0),
    ];
}
