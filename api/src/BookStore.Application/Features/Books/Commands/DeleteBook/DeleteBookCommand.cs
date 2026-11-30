using BookStore.Application.Abstractions.Messaging;

namespace BookStore.Application.Features.Books.Commands.DeleteBook;

public sealed record DeleteBookCommand(Guid Id) : ICommand<Unit>;
