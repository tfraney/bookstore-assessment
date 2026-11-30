using System.Linq.Expressions;
using BookStore.Domain.Books;

namespace BookStore.Application.Features.Books.Common;

public sealed record BookResponse(
    Guid Id,
    string Title,
    string Author,
    string? Isbn,
    int? PublishedYear,
    string? CoverUrl,
    string OpenLibraryKey,
    string? Description,
    Genre Genre,
    decimal Price,
    int Stock)
{
    /// <summary>Projection usable inside EF Core queries, so only needed columns are read.</summary>
    public static readonly Expression<Func<Book, BookResponse>> Projection = b => new BookResponse(
        b.Id,
        b.Title,
        b.Author,
        b.Isbn,
        b.PublishedYear,
        b.CoverUrl,
        b.OpenLibraryKey,
        b.Description,
        b.Genre,
        b.Price,
        b.Stock);

    private static readonly Func<Book, BookResponse> Compiled = Projection.Compile();

    public static BookResponse From(Book book) => Compiled(book);
}
