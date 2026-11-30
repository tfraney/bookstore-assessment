using BookStore.Application.Features.Books;
using BookStore.Application.Features.Books.Queries.GetBooks;
using BookStore.Application.Tests.Support;
using BookStore.Domain.Books;

namespace BookStore.Application.Tests.Features;

public sealed class GetBooksTests : IAsyncLifetime
{
    private readonly TestApp _app = new();

    public async Task InitializeAsync()
    {
        await _app.AddBookDirectly("/works/OL1W", "Alpha", Genre.Fantasy, price: 9.99m);
        await _app.AddBookDirectly("/works/OL2W", "bravo", Genre.SciFi, price: 10.00m);
        await _app.AddBookDirectly("/works/OL3W", "Charlie", Genre.Fantasy, price: 100.00m);
        await _app.AddBookDirectly("/works/OL4W", "Delta", Genre.History, price: 2.50m);
    }

    [Fact]
    public async Task Filters_by_genre()
    {
        var result = await _app.Send(new GetBooksQuery(Genre: Genre.Fantasy));

        Assert.Equal(2, result.TotalCount);
        Assert.All(result.Items, b => Assert.Equal(Genre.Fantasy, b.Genre));
    }

    [Fact]
    public async Task Sorts_price_numerically_not_as_text()
    {
        var result = await _app.Send(new GetBooksQuery(SortBy: BookSortField.Price, SortDirection: SortDirection.Desc));

        Assert.Equal([100.00m, 10.00m, 9.99m, 2.50m], result.Items.Select(b => b.Price));
    }

    [Fact]
    public async Task Sorts_titles_case_insensitively()
    {
        var result = await _app.Send(new GetBooksQuery());

        Assert.Equal(["Alpha", "bravo", "Charlie", "Delta"], result.Items.Select(b => b.Title));
    }

    [Fact]
    public async Task Pages_after_filtering_and_reports_the_total()
    {
        var result = await _app.Send(new GetBooksQuery(Page: 2, PageSize: 3));

        Assert.Equal(4, result.TotalCount);
        Assert.Equal(["Delta"], result.Items.Select(b => b.Title));
    }

    public Task DisposeAsync() => _app.DisposeAsync().AsTask();
}
