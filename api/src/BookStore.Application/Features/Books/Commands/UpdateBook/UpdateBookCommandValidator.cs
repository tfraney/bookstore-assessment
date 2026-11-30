using BookStore.Application.Features.Books.Common;
using FluentValidation;

namespace BookStore.Application.Features.Books.Commands.UpdateBook;

internal sealed class UpdateBookCommandValidator : AbstractValidator<UpdateBookCommand>
{
    public UpdateBookCommandValidator()
    {
        RuleFor(c => c.Id).NotEmpty();
        RuleFor(c => c.Genre).IsInEnum();
        RuleFor(c => c.Price).ValidPrice();
        RuleFor(c => c.Stock).ValidStock();
        RuleFor(c => c.Description).ValidDescription();
    }
}
