using BookStore.Application.Abstractions.Messaging;
using BookStore.Application.Features.Books.Common;
using BookStore.Domain.Books;

namespace BookStore.Application.Features.Books.Commands.AddBook;

/// <summary>
/// Persists a catalog result the user selected, together with the store-owned
/// fields they entered. Open Library is not called here: the bibliographic fields
/// come from the search result the client already holds.
/// </summary>
public sealed record AddBookCommand(
    string OpenLibraryKey,
    string Title,
    string Author,
    string? Isbn,
    int? PublishedYear,
    string? CoverUrl,
    string? Description,
    Genre Genre,
    decimal Price,
    int Stock) : ICommand<BookResponse>;
