namespace Eiphorus.Domain.ValueObjects;

/// <summary>
/// Bir uçuşun kalkış ve varış havalimanını (IATA kodu) temsil eder.
/// </summary>
public sealed class Route
{
    public string From { get; private set; }
    public string To { get; private set; }

    // EF Core için parametresiz constructor
    private Route() { From = string.Empty; To = string.Empty; }

    public Route(string from, string to)
    {
        if (string.IsNullOrWhiteSpace(from))
            throw new ArgumentException("Departure airport code cannot be empty.", nameof(from));

        if (string.IsNullOrWhiteSpace(to))
            throw new ArgumentException("Destination airport code cannot be empty.", nameof(to));

        if (from.Equals(to, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Departure and destination airports cannot be the same.");

        From = from.ToUpperInvariant();
        To   = to.ToUpperInvariant();
    }

    public override string ToString() => $"{From} → {To}";

    public override bool Equals(object? obj)
        => obj is Route other && From == other.From && To == other.To;

    public override int GetHashCode() => HashCode.Combine(From, To);
}
