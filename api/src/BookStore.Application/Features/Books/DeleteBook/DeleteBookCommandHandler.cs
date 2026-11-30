using BookStore.Application.Abstractions.Messaging;
using BookStore.Application.Abstractions.Persistence;
using BookStore.Application.Common.Exceptions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace BookStore.Application.Features.Books.DeleteBook;

internal sealed class DeleteBookCommandHandler(IBookStoreDbContext db, ILogger<DeleteBookCommandHandler> logger)
    : IRequestHandler<DeleteBookCommand, Unit>
{
    public async Task<Unit> Handle(DeleteBookCommand command, CancellationToken cancellationToken)
    {
        var book = await db.Books.FirstOrDefaultAsync(b => b.Id == command.Id, cancellationToken)
                   ?? throw new NotFoundException("Book", command.Id);

        db.Books.Remove(book);
        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Deleted book {BookId} ({OpenLibraryKey})", book.Id, book.OpenLibraryKey);
        return Unit.Value;
    }
}
