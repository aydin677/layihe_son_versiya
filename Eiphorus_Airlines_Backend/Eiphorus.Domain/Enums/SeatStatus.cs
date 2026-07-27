namespace Eiphorus.Domain.Enums;

public enum SeatStatus
{
    Available,
    /// <summary>Temporarily held by a user during their booking session (expires automatically).</summary>
    Pending,
    Reserved,
    Occupied,
    Confirmed
}
