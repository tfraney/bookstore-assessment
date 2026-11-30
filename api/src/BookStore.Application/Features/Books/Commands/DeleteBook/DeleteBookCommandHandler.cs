using BookStore.Application.Abstractions.Messaging;
using BookStore.Application.Common.Exceptions;
using Microsoft.Extensions.Logging;

namespace BookStore.Application.Features.Books.Commands.DeleteBook;

internal sealed class DeleteBookCommandHandler(IBookRepository books, ILogger<DeleteBookCommandHandler> logger)
    : IRequestHandler<DeleteBookCommand, Unit>
{
    public async Task<Unit> Handle(DeleteBookCommand command, CancellationToken cancellationToken)
    {
        var book = await books.GetByIdAsync(command.Id, cancellationToken)
                   ?? throw new NotFoundException("Book", command.Id);

        books.Remove(book);
        await books.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Deleted book {BookId} ({OpenLibraryKey})", book.Id, book.OpenLibraryKey);
        return Unit.Value;
    }
}
