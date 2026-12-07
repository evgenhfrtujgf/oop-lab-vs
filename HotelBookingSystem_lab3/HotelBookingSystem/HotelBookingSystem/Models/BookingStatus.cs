namespace HotelsManager
{
    public enum BookingStatus
    {
        Pending,    // создано, ждёт подтверждения
        Confirmed,  // подтверждено
        Cancelled   // отменено, номер снова свободен на эти даты
    }
}
