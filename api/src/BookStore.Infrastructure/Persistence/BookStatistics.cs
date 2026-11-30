using BookStore.Application.Abstractions.Persistence;
using BookStore.Domain.Books;
using Microsoft.EntityFrameworkCore;

namespace BookStore.Infrastructure.Persistence;

/// <summary>
/// Hand-written SQL for reporting queries. This is the "raw SQL against SQLite"
/// part of the assessment: books grouped by genre with a count per genre.
/// </summary>
internal sealed class BookStatistics(BookStoreDbContext db) : IBookStatistics
{
    public async Task<IReadOnlyDictionary<Genre, int>> CountBooksByGenreAsync(CancellationToken cancellationToken)
    {
        var rows = await db.Database
            .SqlQuery<GenreCountRow>($"""
                SELECT b.Genre    AS Genre,
                       COUNT(*)   AS Count
                FROM   Books AS b
                GROUP  BY b.Genre
                """)
            .ToListAsync(cancellationToken);

        // Genre is stored as text; skip anything that no longer maps to the enum.
        return rows
            .Where(r => Enum.TryParse<Genre>(r.Genre, out _))
            .ToDictionary(r => Enum.Parse<Genre>(r.Genre), r => r.Count);
    }

    private sealed record GenreCountRow(string Genre, int Count);
}
