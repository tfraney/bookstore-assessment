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
    public static BookResponse From(Book book) => new(
        book.Id,
        book.Title,
        book.Author,
        book.Isbn,
        book.PublishedYear,
        book.CoverUrl,
        book.OpenLibraryKey,
        book.Description,
        book.Genre,
        book.Price,
        book.Stock);
}
