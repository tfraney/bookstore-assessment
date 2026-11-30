using BookStore.Application.Abstractions.Messaging;
using BookStore.Application.Abstractions.Persistence;
using BookStore.Application.Common.Exceptions;
using BookStore.Application.Features.Books.Common;
using Microsoft.EntityFrameworkCore;

namespace BookStore.Application.Features.Books.GetBookById;

internal sealed class GetBookByIdQueryHandler(IBookStoreDbContext db)
    : IRequestHandler<GetBookByIdQuery, BookResponse>
{
    public async Task<BookResponse> Handle(GetBookByIdQuery query, CancellationToken cancellationToken) =>
        await db.Books
            .AsNoTracking()
            .Where(b => b.Id == query.Id)
            .Select(BookResponse.Projection)
            .FirstOrDefaultAsync(cancellationToken)
        ?? throw new NotFoundException("Book", query.Id);
}
