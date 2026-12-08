namespace TR.HW.ResTimeout.Domain.Enums;

public enum ReservationStatus
{
    Unknown = 0,
    AwaitingPayment = 1,
    ProcessingPayment = 2,
    Confirmed = 3,
    Expired = 4,
    Cancelled = 5
}
