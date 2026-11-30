using BookStore.Application.Abstractions.Messaging;
using BookStore.Application.Common;
using BookStore.Application.Features.Books;
using BookStore.Application.Features.Books.Commands.AddBook;
using BookStore.Application.Features.Books.Common;
using BookStore.Application.Features.Books.Commands.DeleteBook;
using BookStore.Application.Features.Books.Queries.GetBookById;
using BookStore.Application.Features.Books.Queries.GetBooks;
using BookStore.Application.Features.Books.Queries.GetGenreCounts;
using BookStore.Application.Features.Books.Commands.UpdateBook;
using BookStore.Domain.Books;
using Microsoft.AspNetCore.Http.HttpResults;

namespace BookStore.Api.Endpoints;

/// <summary>
/// HTTP edge for the book slices. Each endpoint only translates HTTP into a
/// command or query and sends it through the mediator; no logic lives here.
/// </summary>
internal static class BookEndpoints
{
    public static IEndpointRouteBuilder MapBookEndpoints(this IEndpointRouteBuilder app)
    {
        var books = app.MapGroup("/api/books").WithTags("Books");

        books.MapGet("/", GetBooks).WithName("GetBooks");
        books.MapGet("/genres", GetGenreCounts).WithName("GetGenreCounts");
        books.MapGet("/{id:guid}", GetBookById).WithName("GetBookById");
        books.MapPost("/", AddBook).WithName("AddBook");
        books.MapPut("/{id:guid}", UpdateBook).WithName("UpdateBook");
        books.MapDelete("/{id:guid}", DeleteBook).WithName("DeleteBook");

        return app;
    }

    private static Task<PagedResult<BookResponse>> GetBooks(
        ISender sender,
        CancellationToken cancellationToken,
        Genre? genre = null,
        int page = 1,
        int pageSize = 10,
        BookSortField sortBy = BookSortField.Title,
        SortDirection sortDirection = SortDirection.Asc) =>
        sender.Send(new GetBooksQuery(genre, page, pageSize, sortBy, sortDirection), cancellationToken);

    private static Task<IReadOnlyList<GenreCountResponse>> GetGenreCounts(
        ISender sender,
        CancellationToken cancellationToken) =>
        sender.Send(new GetGenreCountsQuery(), cancellationToken);

    private static Task<BookResponse> GetBookById(Guid id, ISender sender, CancellationToken cancellationToken) =>
        sender.Send(new GetBookByIdQuery(id), cancellationToken);

    private static async Task<CreatedAtRoute<BookResponse>> AddBook(
        AddBookCommand command,
        ISender sender,
        CancellationToken cancellationToken)
    {
        var book = await sender.Send(command, cancellationToken);
        return TypedResults.CreatedAtRoute(book, "GetBookById", new { id = book.Id });
    }

    private static Task<BookResponse> UpdateBook(
        Guid id,
        UpdateBookRequest request,
        ISender sender,
        CancellationToken cancellationToken) =>
        sender.Send(
            new UpdateBookCommand(id, request.Genre, request.Price, request.Stock, request.Description),
            cancellationToken);

    private static async Task<NoContent> DeleteBook(Guid id, ISender sender, CancellationToken cancellationToken)
    {
        await sender.Send(new DeleteBookCommand(id), cancellationToken);
        return TypedResults.NoContent();
    }

    /// <summary>Body of PUT /api/books/{id}; the id comes from the route.</summary>
    internal sealed record UpdateBookRequest(Genre Genre, decimal Price, int Stock, string? Description);
}
