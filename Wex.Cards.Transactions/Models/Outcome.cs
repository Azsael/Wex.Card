namespace Wex.Cards.Transactions.Models;

public abstract record Outcome<T>;

public sealed record NotFoundOutcome<T> : Outcome<T>;

public sealed record BadRequestOutcome<T>(string Message) : Outcome<T>;

public sealed record OkOutcome<T>(T Value) : Outcome<T>;
