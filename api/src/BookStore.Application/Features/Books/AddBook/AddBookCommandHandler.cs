using BookStore.Application.Abstractions.Messaging;
using BookStore.Application.Abstractions.Persistence;
using BookStore.Application.Common.Exceptions;
using BookStore.Application.Features.Books.Common;
using BookStore.Domain.Books;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace BookStore.Application.Features.Books.AddBook;

internal sealed class AddBookCommandHandler(
    IBookStoreDbContext db,
    TimeProvider timeProvider,
    ILogger<AddBookCommandHandler> logger)
    : IRequestHandler<AddBookCommand, BookResponse>
{
    public async Task<BookResponse> Handle(AddBookCommand command, CancellationToken cancellationToken)
    {
        await EnsureNotAlreadyStockedAsync(command, cancellationToken);

        var book = Book.Create(
            new BibliographicInfo(
                command.Title,
                command.Author,
                command.Isbn,
                command.PublishedYear,
                command.CoverUrl,
                command.OpenLibraryKey),
            command.Genre,
            command.Price,
            command.Stock,
            command.Description,
            timeProvider.GetUtcNow().UtcDateTime);

        db.Books.Add(book);
        await db.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Added book {BookId} ({OpenLibraryKey}) in genre {Genre}",
            book.Id,
            book.OpenLibraryKey,
            book.Genre);

        return BookResponse.From(book);
    }

    /// <summary>
    /// A book is a duplicate when the same Open Library work, or the same ISBN, is
    /// already in the store. A unique index on OpenLibraryKey backs this up.
    /// </summary>
    private async Task EnsureNotAlreadyStockedAsync(AddBookCommand command, CancellationToken cancellationToken)
    {
        var key = command.OpenLibraryKey.Trim();
        var isbn = string.IsNullOrWhiteSpace(command.Isbn) ? null : command.Isbn.Trim();

        var existing = await db.Books
            .AsNoTracking()
            .Where(b => b.OpenLibraryKey == key || (isbn != null && b.Isbn == isbn))
            .Select(b => new { b.Id, b.Title })
            .FirstOrDefaultAsync(cancellationToken);

        if (existing is not null)
        {
            throw new ConflictException($"'{existing.Title}' is already in the store.");
        }
    }
}
