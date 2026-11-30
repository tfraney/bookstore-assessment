using BookStore.Application.Abstractions.Messaging;
using BookStore.Application.Common.Exceptions;
using BookStore.Application.Features.Books.Common;
using Microsoft.Extensions.Logging;

namespace BookStore.Application.Features.Books.Commands.UpdateBook;

internal sealed class UpdateBookCommandHandler(
    IBookRepository books,
    TimeProvider timeProvider,
    ILogger<UpdateBookCommandHandler> logger)
    : IRequestHandler<UpdateBookCommand, BookResponse>
{
    public async Task<BookResponse> Handle(UpdateBookCommand command, CancellationToken cancellationToken)
    {
        var book = await books.GetByIdAsync(command.Id, cancellationToken)
                   ?? throw new NotFoundException("Book", command.Id);

        book.UpdateStoreDetails(
            command.Genre,
            command.Price,
            command.Stock,
            command.Description,
            timeProvider.GetUtcNow().UtcDateTime);

        await books.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Updated store details of book {BookId}", book.Id);
        return BookResponse.From(book);
    }
}
