namespace BookStore.Application.Abstractions.Messaging;

/// <summary>Response type for commands that return nothing.</summary>
public readonly record struct Unit
{
    public static readonly Unit Value = default;
}
