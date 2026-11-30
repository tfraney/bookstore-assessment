using BookStore.Application.Abstractions.Messaging;
using BookStore.Application.Common;
using BookStore.Application.Features.Books.Common;
using BookStore.Domain.Books;

namespace BookStore.Application.Features.Books.GetBooks;

public enum BookSortField
{
    Title,
    Author,
    PublishedYear,
    Genre,
    Price,
    Stock,
}

public enum SortDirection
{
    Asc,
    Desc,
}

/// <summary>Lists store books with optional genre filter, server-side paging and sorting.</summary>
public sealed record GetBooksQuery(
    Genre? Genre = null,
    int Page = 1,
    int PageSize = 10,
    BookSortField SortBy = BookSortField.Title,
    SortDirection SortDirection = SortDirection.Asc) : IQuery<PagedResult<BookResponse>>
{
    public const int MaxPageSize = 100;
}
