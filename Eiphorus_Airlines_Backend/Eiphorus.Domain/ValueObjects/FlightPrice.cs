namespace Eiphorus.Domain.ValueObjects;

/// <summary>
/// Bir uçuşun kabin sınıfı başına fiyatlarını ve para birimini temsil eder.
/// null fiyat, o kabin sınıfının bu uçuşta mevcut olmadığını gösterir.
/// </summary>
public sealed class FlightPrice
{
    public string Currency     { get; private set; }
    public decimal? Economy    { get; private set; }
    public decimal? PremiumEconomy { get; private set; }
    public decimal? Business   { get; private set; }
    public decimal? First      { get; private set; }

    // EF Core için parametresiz constructor
    private FlightPrice() { Currency = "USD"; }

    public FlightPrice(
        string currency,
        decimal? economy,
        decimal? premiumEconomy,
        decimal? business,
        decimal? first)
    {
        if (string.IsNullOrWhiteSpace(currency))
            throw new ArgumentException("Currency cannot be empty.", nameof(currency));

        Currency       = currency.ToUpperInvariant();
        Economy        = economy;
        PremiumEconomy = premiumEconomy;
        Business       = business;
        First          = first;
    }

    /// <summary>
    /// Verilen kabin sınıfı için fiyatı döndürür.
    /// Kabin sınıfı mevcut değilse null döner.
    /// </summary>
    public decimal? GetPrice(Enums.CabinClass cabinClass) => cabinClass switch
    {
        Enums.CabinClass.Economy        => Economy,
        Enums.CabinClass.PremiumEconomy => PremiumEconomy,
        Enums.CabinClass.Business       => Business,
        Enums.CabinClass.First          => First,
        _                               => null
    };

    public override bool Equals(object? obj)
        => obj is FlightPrice other
           && Currency       == other.Currency
           && Economy        == other.Economy
           && PremiumEconomy == other.PremiumEconomy
           && Business       == other.Business
           && First          == other.First;

    public override int GetHashCode()
        => HashCode.Combine(Currency, Economy, PremiumEconomy, Business, First);
}
