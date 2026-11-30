namespace BookStore.Application.Abstractions.Catalog;

/// <summary>
/// The external catalog used to discover books before adding them to the store
/// (Open Library, implemented in Infrastructure). Results are transient and are
/// never persisted by the catalog itself.
/// </summary>
public interface IBookCatalog
{
    /// <exception cref="CatalogUnavailableException">The catalog failed, timed out, or returned garbage.</exception>
    Task<CatalogSearchResult> SearchAsync(string query, int page, int pageSize, CancellationToken cancellationToken);
}

public sealed record CatalogSearchResult(IReadOnlyList<CatalogBook> Items, int TotalCount);

/// <summary>A catalog entry normalized to the fields the store cares about.</summary>
public sealed record CatalogBook(
    string OpenLibraryKey,
    string Title,
    string Author,
    string? Isbn,
    int? PublishedYear,
    string? CoverUrl);
