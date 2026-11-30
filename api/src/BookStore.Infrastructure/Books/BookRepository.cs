using System.Linq.Expressions;
using BookStore.Application.Common;
using BookStore.Application.Features.Books;
using BookStore.Domain.Books;
using BookStore.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BookStore.Infrastructure.Books;

/// <summary>EF Core implementation of the Books feature's persistence port.</summary>
internal sealed class BookRepository(BookStoreDbContext db) : IBookRepository
{
    public Task<Book?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        db.Books.FirstOrDefaultAsync(b => b.Id == id, cancellationToken);

    public async Task<PagedResult<Book>> ListAsync(BookListCriteria criteria, CancellationToken cancellationToken)
    {
        var books = db.Books.AsNoTracking();

        if (criteria.Genre is { } genre)
        {
            books = books.Where(b => b.Genre == genre);
        }

        var totalCount = await books.CountAsync(cancellationToken);

        var items = await ApplySort(books, criteria.SortBy, criteria.SortDirection)
            .Skip((criteria.Page - 1) * criteria.PageSize)
            .Take(criteria.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<Book>(items, totalCount, criteria.Page, criteria.PageSize);
    }

    public Task<Book?> FindDuplicateAsync(string openLibraryKey, string? isbn, CancellationToken cancellationToken) =>
        db.Books
            .AsNoTracking()
            .FirstOrDefaultAsync(
                b => b.OpenLibraryKey == openLibraryKey || (isbn != null && b.Isbn == isbn),
                cancellationToken);

    public async Task<IReadOnlySet<string>> GetStockedKeysAsync(
        IReadOnlyCollection<string> openLibraryKeys,
        CancellationToken cancellationToken)
    {
        if (openLibraryKeys.Count == 0)
        {
            return new HashSet<string>();
        }

        var stocked = await db.Books
            .AsNoTracking()
            .Where(b => openLibraryKeys.Contains(b.OpenLibraryKey))
            .Select(b => b.OpenLibraryKey)
            .ToListAsync(cancellationToken);

        return stocked.ToHashSet(StringComparer.Ordinal);
    }

    /// <summary>
    /// The hand-written SQL query required by the assessment: books grouped by
    /// genre with a count per genre. It powers the header's genre filter.
    /// </summary>
    public async Task<IReadOnlyDictionary<Genre, int>> CountByGenreAsync(CancellationToken cancellationToken)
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

    public void Add(Book book) => db.Books.Add(book);

    public void Remove(Book book) => db.Books.Remove(book);

    public Task SaveChangesAsync(CancellationToken cancellationToken) => db.SaveChangesAsync(cancellationToken);

    private static IQueryable<Book> ApplySort(IQueryable<Book> books, BookSortField field, SortDirection direction)
    {
        var ordered = field switch
        {
            BookSortField.Author => OrderBy(books, b => b.Author, direction),
            BookSortField.PublishedYear => OrderBy(books, b => b.PublishedYear, direction),
            BookSortField.Genre => OrderBy(books, b => b.Genre, direction),
            BookSortField.Price => OrderBy(books, b => b.Price, direction),
            BookSortField.Stock => OrderBy(books, b => b.Stock, direction),
            _ => OrderBy(books, b => b.Title, direction),
        };

        // Tie-breakers keep paging stable when the sort key has duplicates.
        return ordered.ThenBy(b => b.Title).ThenBy(b => b.Id);
    }

    private static IOrderedQueryable<Book> OrderBy<TKey>(
        IQueryable<Book> books,
        Expression<Func<Book, TKey>> key,
        SortDirection direction) =>
        direction == SortDirection.Desc ? books.OrderByDescending(key) : books.OrderBy(key);

    private sealed record GenreCountRow(string Genre, int Count);
}
