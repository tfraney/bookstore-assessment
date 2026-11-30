using FluentValidation;

namespace BookStore.Application.Features.Books.Common;

/// <summary>Validation limits for the store-owned fields, shared by AddBook and UpdateBook.</summary>
internal static class StoreDetailsRules
{
    public const decimal MaxPrice = 10_000m;
    public const int MaxStock = 100_000;
    public const int MaxDescriptionLength = 4_000;

    public static IRuleBuilderOptions<T, decimal> ValidPrice<T>(this IRuleBuilder<T, decimal> rule) =>
        rule.InclusiveBetween(0m, MaxPrice)
            .PrecisionScale(7, 2, ignoreTrailingZeros: true)
            .WithMessage("Price must be between 0 and 10,000 with at most two decimal places.");

    public static IRuleBuilderOptions<T, int> ValidStock<T>(this IRuleBuilder<T, int> rule) =>
        rule.InclusiveBetween(0, MaxStock);

    public static IRuleBuilderOptions<T, string?> ValidDescription<T>(this IRuleBuilder<T, string?> rule) =>
        rule.MaximumLength(MaxDescriptionLength);
}
