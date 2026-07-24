namespace Eiphorus.Domain.ValueObjects;

/// <summary>
/// Bir uçuşun kalkış/varış saati ve toplam uçuş süresini (dakika) temsil eder.
/// </summary>
public sealed class Schedule
{
    /// <summary>Kalkış saati. Örn: "07:30"</summary>
    public TimeOnly DepartureTime { get; private set; }

    /// <summary>Varış saati. Örn: "09:55"</summary>
    public TimeOnly ArrivalTime { get; private set; }

    /// <summary>Toplam uçuş süresi (dakika).</summary>
    public int DurationMinutes { get; private set; }

    // EF Core için parametresiz constructor
    private Schedule() { }

    public Schedule(TimeOnly departureTime, TimeOnly arrivalTime, int durationMinutes)
    {
        if (durationMinutes <= 0)
            throw new ArgumentException("Duration must be greater than zero.", nameof(durationMinutes));

        DepartureTime  = departureTime;
        ArrivalTime    = arrivalTime;
        DurationMinutes = durationMinutes;
    }

    public override bool Equals(object? obj)
        => obj is Schedule other
           && DepartureTime == other.DepartureTime
           && ArrivalTime   == other.ArrivalTime
           && DurationMinutes == other.DurationMinutes;

    public override int GetHashCode()
        => HashCode.Combine(DepartureTime, ArrivalTime, DurationMinutes);
}
