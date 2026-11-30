using BookStore.Application.Abstractions.Messaging;
using BookStore.Application.Features.Books;

namespace BookStore.Application.Features.Catalog.Queries.SearchCatalog;

internal sealed class SearchCatalogQueryHandler(IBookCatalog catalog, IBookRepository books)
    : IRequestHandler<SearchCatalogQuery, CatalogSearchResponse>
{
    public async Task<CatalogSearchResponse> Handle(SearchCatalogQuery query, CancellationToken cancellationToken)
    {
        var result = await catalog.SearchAsync(query.Query.Trim(), query.Page, query.PageSize, cancellationToken);

        // Flag results the store already owns so the UI can block re-adding them
        // up front, instead of only failing with a 409 on save.
        var stocked = await books.GetStockedKeysAsync(
            result.Items.Select(i => i.OpenLibraryKey).ToList(),
            cancellationToken);

        var items = result.Items
            .Select(i => new CatalogResultResponse(
                i.OpenLibraryKey,
                i.Title,
                i.Author,
                i.Isbn,
                i.PublishedYear,
                i.CoverUrl,
                stocked.Contains(i.OpenLibraryKey)))
            .ToList();

        return new CatalogSearchResponse(items, result.TotalCount, query.Page, query.PageSize);
    }
}
