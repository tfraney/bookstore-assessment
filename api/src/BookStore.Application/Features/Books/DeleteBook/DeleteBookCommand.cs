using BookStore.Application.Abstractions.Messaging;

namespace BookStore.Application.Features.Books.DeleteBook;

public sealed record DeleteBookCommand(Guid Id) : ICommand<Unit>;
