using BookStore.Application.Features.Catalog;
using BookStore.Application.Features.Books.Queries.GetGenreCounts;
using BookStore.Application.Features.Catalog.Queries.SearchCatalog;
using BookStore.Application.Tests.Support;
using BookStore.Domain.Books;
using FluentValidation;

namespace BookStore.Application.Tests.Features;

public sealed class GenreCountsAndCatalogTests : IAsyncLifetime
{
    private readonly TestApp _app = new();

    [Fact]
    public async Task Genre_counts_come_from_the_raw_SQL_query_and_include_empty_genres()
    {
        await _app.AddBookDirectly("/works/OL1W", "A", Genre.Fantasy);
        await _app.AddBookDirectly("/works/OL2W", "B", Genre.Fantasy);
        await _app.AddBookDirectly("/works/OL3W", "C", Genre.History);

        var counts = await _app.Send(new GetGenreCountsQuery());

        Assert.Equal(Enum.GetValues<Genre>().Length, counts.Count);
        Assert.Equal(2, counts.Single(c => c.Genre == Genre.Fantasy).Count);
        Assert.Equal(1, counts.Single(c => c.Genre == Genre.History).Count);
        Assert.Equal(0, counts.Single(c => c.Genre == Genre.Mystery).Count);
    }

    [Fact]
    public async Task Search_flags_results_already_in_the_store_and_persists_nothing()
    {
        await _app.AddBookDirectly("/works/OL1W", "Stocked");
        _app.Catalog.Books.Add(new CatalogBook("/works/OL1W", "Stocked", "X", null, null, null));
        _app.Catalog.Books.Add(new CatalogBook("/works/OL2W", "New", "Y", null, null, null));

        var result = await _app.Send(new SearchCatalogQuery("anything"));

        Assert.True(result.Items.Single(i => i.OpenLibraryKey == "/works/OL1W").AlreadyInStore);
        Assert.False(result.Items.Single(i => i.OpenLibraryKey == "/works/OL2W").AlreadyInStore);
        Assert.Equal(1, await _app.CountBooks());
    }

    [Fact]
    public async Task Search_surfaces_catalog_outages_as_CatalogUnavailableException()
    {
        _app.Catalog.Failure = new CatalogUnavailableException("down");

        await Assert.ThrowsAsync<CatalogUnavailableException>(() => _app.Send(new SearchCatalogQuery("dune")));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" a ")]
    public async Task Search_rejects_terms_that_are_too_short(string term)
    {
        await Assert.ThrowsAsync<ValidationException>(() => _app.Send(new SearchCatalogQuery(term)));
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public Task DisposeAsync() => _app.DisposeAsync().AsTask();
}
