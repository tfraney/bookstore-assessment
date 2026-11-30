using BookStore.Application.Common.Exceptions;
using BookStore.Application.Features.Books.Commands.AddBook;
using BookStore.Application.Tests.Support;
using BookStore.Domain.Books;
using FluentValidation;

namespace BookStore.Application.Tests.Features;

public sealed class AddBookTests : IAsyncLifetime
{
    private readonly TestApp _app = new();

    [Fact]
    public async Task Persists_catalog_fields_together_with_store_fields()
    {
        var result = await _app.Send(ValidCommand());

        Assert.NotEqual(Guid.Empty, result.Id);
        Assert.Equal("Dune", result.Title);
        Assert.Equal("/works/OL893415W", result.OpenLibraryKey);
        Assert.Equal(Genre.SciFi, result.Genre);
        Assert.Equal(18.99m, result.Price);
        Assert.Equal(1, await _app.CountBooks());
    }

    [Fact]
    public async Task Rejects_a_book_whose_Open_Library_key_is_already_stocked()
    {
        await _app.AddBookDirectly("/works/OL893415W", "Dune");

        await Assert.ThrowsAsync<ConflictException>(() => _app.Send(ValidCommand() with { Isbn = null }));
        Assert.Equal(1, await _app.CountBooks());
    }

    [Fact]
    public async Task Rejects_a_different_edition_with_the_same_ISBN()
    {
        await _app.AddBookDirectly("/works/OL1W", "Dune (other record)", isbn: "9780441172719");

        var ex = await Assert.ThrowsAsync<ConflictException>(() => _app.Send(ValidCommand()));
        Assert.Equal("'Dune (other record)' by Some Author, ISBN 9780441172719 is already in the store.", ex.Message);
    }

    [Theory]
    [InlineData("not-a-key")]
    [InlineData("")]
    public async Task Rejects_an_invalid_Open_Library_key(string key)
    {
        var ex = await Assert.ThrowsAsync<ValidationException>(() => _app.Send(ValidCommand() with { OpenLibraryKey = key }));

        Assert.Contains(ex.Errors, e => e.PropertyName == nameof(AddBookCommand.OpenLibraryKey));
    }

    [Fact]
    public async Task Rejects_cover_urls_that_do_not_point_at_Open_Library_covers()
    {
        var ex = await Assert.ThrowsAsync<ValidationException>(
            () => _app.Send(ValidCommand() with { CoverUrl = "https://example.com/cover.jpg" }));

        Assert.Contains(ex.Errors, e => e.PropertyName == nameof(AddBookCommand.CoverUrl));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(12.345)]
    public async Task Rejects_invalid_prices(double price)
    {
        var ex = await Assert.ThrowsAsync<ValidationException>(
            () => _app.Send(ValidCommand() with { Price = (decimal)price }));

        Assert.Contains(ex.Errors, e => e.PropertyName == nameof(AddBookCommand.Price));
    }

    private static AddBookCommand ValidCommand() => new(
        OpenLibraryKey: "/works/OL893415W",
        Title: "Dune",
        Author: "Frank Herbert",
        Isbn: "9780441172719",
        PublishedYear: 1965,
        CoverUrl: "https://covers.openlibrary.org/b/isbn/9780441172719-M.jpg",
        Description: null,
        Genre: Genre.SciFi,
        Price: 18.99m,
        Stock: 3);

    public Task InitializeAsync() => Task.CompletedTask;

    public Task DisposeAsync() => _app.DisposeAsync().AsTask();
}
