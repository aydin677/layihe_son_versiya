namespace Eiphorus.Domain.Enums;

public enum FlightStatus
{
    /// <summary>Flight is scheduled and available for booking</summary>
    Scheduled,
    
    /// <summary>Flight is ready for boarding</summary>
    Boarding,
    
    /// <summary>Flight has departed</summary>
    Departed,
    
    /// <summary>Flight has landed and completed</summary>
    Completed,
    
    /// <summary>Flight has been cancelled</summary>
    Cancelled,
    
    /// <summary>Flight is delayed (still bookable)</summary>
    Delayed
}
