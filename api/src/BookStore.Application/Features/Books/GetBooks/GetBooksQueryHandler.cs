using System.Linq.Expressions;
using BookStore.Application.Abstractions.Messaging;
using BookStore.Application.Abstractions.Persistence;
using BookStore.Application.Common;
using BookStore.Application.Features.Books.Common;
using BookStore.Domain.Books;
using Microsoft.EntityFrameworkCore;

namespace BookStore.Application.Features.Books.GetBooks;

internal sealed class GetBooksQueryHandler(IBookStoreDbContext db)
    : IRequestHandler<GetBooksQuery, PagedResult<BookResponse>>
{
    public async Task<PagedResult<BookResponse>> Handle(GetBooksQuery query, CancellationToken cancellationToken)
    {
        var books = db.Books.AsNoTracking();

        if (query.Genre is { } genre)
        {
            books = books.Where(b => b.Genre == genre);
        }

        var totalCount = await books.CountAsync(cancellationToken);

        var items = await ApplySort(books, query.SortBy, query.SortDirection)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(BookResponse.Projection)
            .ToListAsync(cancellationToken);

        return new PagedResult<BookResponse>(items, totalCount, query.Page, query.PageSize);
    }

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
}
