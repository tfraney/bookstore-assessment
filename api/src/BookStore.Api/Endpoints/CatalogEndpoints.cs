using BookStore.Application.Abstractions.Messaging;
using BookStore.Application.Features.Catalog.Queries.SearchCatalog;

namespace BookStore.Api.Endpoints;

internal static class CatalogEndpoints
{
    public static IEndpointRouteBuilder MapCatalogEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/catalog/search", Search)
            .WithTags("Catalog")
            .WithName("SearchCatalog");

        return app;
    }

    private static Task<CatalogSearchResponse> Search(
        ISender sender,
        CancellationToken cancellationToken,
        string? q = null,
        int page = 1,
        int pageSize = 10) =>
        sender.Send(new SearchCatalogQuery(q ?? string.Empty, page, pageSize), cancellationToken);
}
