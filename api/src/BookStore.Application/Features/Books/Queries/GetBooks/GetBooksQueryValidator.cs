using FluentValidation;

namespace BookStore.Application.Features.Books.Queries.GetBooks;

internal sealed class GetBooksQueryValidator : AbstractValidator<GetBooksQuery>
{
    public GetBooksQueryValidator()
    {
        RuleFor(q => q.Genre).IsInEnum().When(q => q.Genre.HasValue);
        RuleFor(q => q.Page).GreaterThanOrEqualTo(1);
        RuleFor(q => q.PageSize).InclusiveBetween(1, GetBooksQuery.MaxPageSize);
        RuleFor(q => q.SortBy).IsInEnum();
        RuleFor(q => q.SortDirection).IsInEnum();
    }
}
