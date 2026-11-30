using BookStore.Application.Common.Exceptions;
using BookStore.Application.Features.Books.Commands.DeleteBook;
using BookStore.Application.Features.Books.Queries.GetBookById;
using BookStore.Application.Features.Books.Commands.UpdateBook;
using BookStore.Application.Tests.Support;
using BookStore.Domain.Books;

namespace BookStore.Application.Tests.Features;

public sealed class UpdateAndDeleteBookTests : IAsyncLifetime
{
    private readonly TestApp _app = new();

    [Fact]
    public async Task Update_changes_store_fields_and_keeps_catalog_fields()
    {
        var book = await _app.AddBookDirectly("/works/OL1W", "Alpha", Genre.Fiction, price: 5m);

        await _app.Send(new UpdateBookCommand(book.Id, Genre.Mystery, 7.25m, 9, "  Signed copy  "));
        var stored = await _app.Send(new GetBookByIdQuery(book.Id));

        Assert.Equal(Genre.Mystery, stored.Genre);
        Assert.Equal(7.25m, stored.Price);
        Assert.Equal(9, stored.Stock);
        Assert.Equal("Signed copy", stored.Description);
        Assert.Equal("Alpha", stored.Title);
        Assert.Equal("/works/OL1W", stored.OpenLibraryKey);
    }

    [Fact]
    public async Task Update_of_a_missing_book_is_not_found()
    {
        await Assert.ThrowsAsync<NotFoundException>(
            () => _app.Send(new UpdateBookCommand(Guid.NewGuid(), Genre.Fiction, 1m, 1, null)));
    }

    [Fact]
    public async Task Delete_removes_the_book()
    {
        var book = await _app.AddBookDirectly("/works/OL1W", "Alpha");

        await _app.Send(new DeleteBookCommand(book.Id));

        Assert.Equal(0, await _app.CountBooks());
        await Assert.ThrowsAsync<NotFoundException>(() => _app.Send(new DeleteBookCommand(book.Id)));
    }

    public Task InitializeAsync() => Task.CompletedTask;

    public Task DisposeAsync() => _app.DisposeAsync().AsTask();
}
