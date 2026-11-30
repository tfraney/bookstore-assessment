using BookStore.Domain.Books;

namespace BookStore.Application.Features.Books;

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

/// <summary>Filter, paging and sorting for listing books.</summary>
public sealed record BookListCriteria(
    Genre? Genre,
    int Page,
    int PageSize,
    BookSortField SortBy,
    SortDirection SortDirection);
