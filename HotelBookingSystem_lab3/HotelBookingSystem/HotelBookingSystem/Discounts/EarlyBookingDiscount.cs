namespace HotelsManager
{
    /// <summary>Раннее бронирование: заезд не раньше чем через 30 дней после создания брони, скидка 5%.</summary>
    public class EarlyBookingDiscount : IDiscountPolicy
    {
        public string Name => "Раннее бронирование";

        public decimal GetRate(Booking booking)
        {
            int daysAhead = (booking.CheckIn.Date - booking.CreatedAt.Date).Days;
            return daysAhead >= 30 ? 0.05m : 0m;
        }
    }
}
