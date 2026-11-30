using BookStore.Application.Abstractions.Messaging;
using BookStore.Application.Features.Books.Common;
using BookStore.Domain.Books;

namespace BookStore.Application.Features.Books.Commands.UpdateBook;

/// <summary>Changes the store-owned fields of a book. Bibliographic fields are read-only.</summary>
public sealed record UpdateBookCommand(
    Guid Id,
    Genre Genre,
    decimal Price,
    int Stock,
    string? Description) : ICommand<BookResponse>;
