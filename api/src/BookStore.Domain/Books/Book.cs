namespace BookStore.Domain.Books;

/// <summary>
/// A book owned by the store. Bibliographic fields are copied from Open Library
/// once, when the book is added; after that only the store-owned fields
/// (genre, price, stock, description) can change.
/// </summary>
public sealed class Book
{
    // Required by EF Core for materialization.
    private Book()
    {
    }

    public Guid Id { get; private set; }

    // Copied from Open Library at add-time. Never refreshed afterwards.
    public string Title { get; private set; } = string.Empty;
    public string Author { get; private set; } = string.Empty;
    public string? Isbn { get; private set; }
    public int? PublishedYear { get; private set; }
    public string? CoverUrl { get; private set; }
    public string OpenLibraryKey { get; private set; } = string.Empty;

    // Owned by the store.
    public string? Description { get; private set; }
    public Genre Genre { get; private set; }
    public decimal Price { get; private set; }
    public int Stock { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }

    public static Book Create(
        BibliographicInfo info,
        Genre genre,
        decimal price,
        int stock,
        string? description,
        DateTime nowUtc)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(info.Title);
        ArgumentException.ThrowIfNullOrWhiteSpace(info.OpenLibraryKey);

        var book = new Book
        {
            Id = Guid.NewGuid(),
            Title = info.Title.Trim(),
            Author = string.IsNullOrWhiteSpace(info.Author) ? "Unknown" : info.Author.Trim(),
            Isbn = NullIfBlank(info.Isbn),
            PublishedYear = info.PublishedYear,
            CoverUrl = NullIfBlank(info.CoverUrl),
            OpenLibraryKey = info.OpenLibraryKey.Trim(),
            CreatedAtUtc = nowUtc,
        };

        book.UpdateStoreDetails(genre, price, stock, description, nowUtc);
        return book;
    }

    public void UpdateStoreDetails(Genre genre, decimal price, int stock, string? description, DateTime nowUtc)
    {
        if (!Enum.IsDefined(genre))
        {
            throw new ArgumentOutOfRangeException(nameof(genre), genre, "Unknown genre.");
        }

        ArgumentOutOfRangeException.ThrowIfNegative(price);
        ArgumentOutOfRangeException.ThrowIfNegative(stock);

        Genre = genre;
        Price = decimal.Round(price, 2, MidpointRounding.AwayFromZero);
        Stock = stock;
        Description = NullIfBlank(description);
        UpdatedAtUtc = nowUtc;
    }

    private static string? NullIfBlank(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
