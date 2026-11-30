using BookStore.Application.Abstractions.Messaging;

namespace BookStore.Application.Features.Catalog.Queries.SearchCatalog;

/// <summary>
/// Searches the external catalog (title, author or ISBN). Results are transient:
/// nothing here is written to the store.
/// </summary>
public sealed record SearchCatalogQuery(string Query, int Page = 1, int PageSize = 10)
    : IQuery<CatalogSearchResponse>
{
    public const int MaxPageSize = 20;
}

public sealed record CatalogSearchResponse(
    IReadOnlyList<CatalogResultResponse> Items,
    int TotalCount,
    int Page,
    int PageSize);

/// <summary>A normalized catalog result, flagged when the store already has it.</summary>
public sealed record CatalogResultResponse(
    string OpenLibraryKey,
    string Title,
    string Author,
    string? Isbn,
    int? PublishedYear,
    string? CoverUrl,
    bool AlreadyInStore);
