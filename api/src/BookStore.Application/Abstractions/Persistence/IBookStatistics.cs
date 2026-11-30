using BookStore.Domain.Books;

namespace BookStore.Application.Abstractions.Persistence;

/// <summary>Read-side reporting queries that are written by hand in Infrastructure.</summary>
public interface IBookStatistics
{
    /// <summary>Number of books per genre. Genres with no books are not returned.</summary>
    Task<IReadOnlyDictionary<Genre, int>> CountBooksByGenreAsync(CancellationToken cancellationToken);
}
