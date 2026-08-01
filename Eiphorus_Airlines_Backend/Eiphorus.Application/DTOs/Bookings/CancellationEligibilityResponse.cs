namespace Eiphorus.Application.DTOs.Bookings;

/// <summary>
/// Describes whether a booking can be cancelled and how much of the
/// ticket price would be refunded, based on time remaining until departure.
///
/// Refund rules (applied to TicketPrice only — seat and extras are non-refundable):
///   > 7 days  before departure  →  100 % refund
///   24h – 7d  before departure  →   80 % refund
///   3h  – 24h before departure  →   50 % refund
///   < 3h      before departure  →    0 % refund (cancellation not allowed)
///   After online check-in       →    0 % refund (cancellation not allowed)
/// </summary>
public class CancellationEligibilityResponse
{
    /// <summary>Whether cancellation is currently allowed.</summary>
    public bool   CanCancel      { get; set; }

    /// <summary>
    /// Refund percentage that applies to the ticket price (0–100).
    /// 0 when cancellation is not allowed.
    /// </summary>
    public int    RefundPercent  { get; set; }

    /// <summary>
    /// Calculated refund amount in USD (= TicketPrice × RefundPercent / 100).
    /// 0 when cancellation is not allowed.
    /// </summary>
    public decimal RefundAmount  { get; set; }

    /// <summary>
    /// Human-readable reason key (matches a frontend i18n key) that
    /// explains why cancellation is blocked, or the applicable refund tier.
    /// </summary>
    public string  ReasonKey     { get; set; } = string.Empty;

    /// <summary>
    /// UTC timestamp of the flight's departure (FlightDate + DepartureTime
    /// treated as UTC for eligibility calculation).
    /// </summary>
    public DateTime DepartureUtc { get; set; }

    /// <summary>
    /// Hours remaining until departure at the time this response was computed.
    /// Negative means the flight has already departed.
    /// </summary>
    public double HoursUntilDeparture { get; set; }
}
