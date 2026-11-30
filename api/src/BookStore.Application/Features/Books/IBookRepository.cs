using BookStore.Application.Common;
using BookStore.Domain.Books;

namespace BookStore.Application.Features.Books;

/// <summary>
/// Persistence port for the Books feature, implemented with EF Core in
/// Infrastructure. Handlers depend on this, never on EF Core directly.
/// </summary>
public interface IBookRepository
{
    /// <summary>Loads a book for changing it (tracked by the unit of work).</summary>
    Task<Book?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>A filtered, sorted page of books for display.</summary>
    Task<PagedResult<Book>> ListAsync(BookListCriteria criteria, CancellationToken cancellationToken);

    /// <summary>The stocked book with the same Open Library key or ISBN, if any.</summary>
    Task<Book?> FindDuplicateAsync(string openLibraryKey, string? isbn, CancellationToken cancellationToken);

    /// <summary>Which of the given Open Library keys are already in the store.</summary>
    Task<IReadOnlySet<string>> GetStockedKeysAsync(
        IReadOnlyCollection<string> openLibraryKeys,
        CancellationToken cancellationToken);

    /// <summary>Number of books per genre (hand-written SQL). Genres with no books are omitted.</summary>
    Task<IReadOnlyDictionary<Genre, int>> CountByGenreAsync(CancellationToken cancellationToken);

    void Add(Book book);

    void Remove(Book book);

    /// <summary>Commits pending adds, changes and removals.</summary>
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
