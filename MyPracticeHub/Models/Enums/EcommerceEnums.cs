namespace MyPracticeHub.Models.Enums;

public enum OrderStatus
{
    Pending = 1,
    Confirmed = 2,
    Processing = 3,
    Shipped = 4,
    Delivered = 5,
    Cancelled = 6,
    Returned = 7
}

public enum PaymentMethod
{
    CashOnDelivery = 1,
    SimulatedOnline = 2
}

public enum PaymentStatus
{
    Pending = 1,
    Successful = 2,
    Failed = 3,
    Refunded = 4
}
