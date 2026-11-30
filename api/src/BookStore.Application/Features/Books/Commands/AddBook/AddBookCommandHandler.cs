using BookStore.Application.Abstractions.Messaging;
using BookStore.Application.Common.Exceptions;
using BookStore.Application.Features.Books.Common;
using BookStore.Domain.Books;
using Microsoft.Extensions.Logging;

namespace BookStore.Application.Features.Books.Commands.AddBook;

internal sealed class AddBookCommandHandler(
    IBookRepository books,
    TimeProvider timeProvider,
    ILogger<AddBookCommandHandler> logger)
    : IRequestHandler<AddBookCommand, BookResponse>
{
    public async Task<BookResponse> Handle(AddBookCommand command, CancellationToken cancellationToken)
    {
        // A book is a duplicate when the same Open Library work, or the same ISBN,
        // is already stocked. A unique index on OpenLibraryKey backs this up.
        var isbn = string.IsNullOrWhiteSpace(command.Isbn) ? null : command.Isbn.Trim();
        var duplicate = await books.FindDuplicateAsync(command.OpenLibraryKey.Trim(), isbn, cancellationToken);
        if (duplicate is not null)
        {
            // Titles are not unique, so say which book clashed.
            var isbnPart = duplicate.Isbn is null ? string.Empty : $", ISBN {duplicate.Isbn}";
            throw new ConflictException(
                $"'{duplicate.Title}' by {duplicate.Author}{isbnPart} is already in the store.");
        }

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

        books.Add(book);
        await books.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            "Added book {BookId} ({OpenLibraryKey}) in genre {Genre}",
            book.Id,
            book.OpenLibraryKey,
            book.Genre);

        return BookResponse.From(book);
    }
}
