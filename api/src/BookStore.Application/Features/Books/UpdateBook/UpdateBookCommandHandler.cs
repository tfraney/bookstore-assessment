using BookStore.Application.Abstractions.Messaging;
using BookStore.Application.Abstractions.Persistence;
using BookStore.Application.Common.Exceptions;
using BookStore.Application.Features.Books.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace BookStore.Application.Features.Books.UpdateBook;

internal sealed class UpdateBookCommandHandler(
    IBookStoreDbContext db,
    TimeProvider timeProvider,
    ILogger<UpdateBookCommandHandler> logger)
    : IRequestHandler<UpdateBookCommand, BookResponse>
{
    public async Task<BookResponse> Handle(UpdateBookCommand command, CancellationToken cancellationToken)
    {
        var book = await db.Books.FirstOrDefaultAsync(b => b.Id == command.Id, cancellationToken)
                   ?? throw new NotFoundException("Book", command.Id);

        book.UpdateStoreDetails(
            command.Genre,
            command.Price,
            command.Stock,
            command.Description,
            timeProvider.GetUtcNow().UtcDateTime);

        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Updated store details of book {BookId}", book.Id);
        return BookResponse.From(book);
    }
}
