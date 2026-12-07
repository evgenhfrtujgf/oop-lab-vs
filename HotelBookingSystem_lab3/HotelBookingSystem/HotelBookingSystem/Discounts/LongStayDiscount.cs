namespace HotelsManager
{
    /// <summary>Длительное проживание: от 7 ночей 10%, от 14 ночей 15%.</summary>
    public class LongStayDiscount : IDiscountPolicy
    {
        public string Name => "Длительное проживание";

        public decimal GetRate(Booking booking)
        {
            if (booking.Nights >= 14) return 0.15m;
            if (booking.Nights >= 7) return 0.10m;
            return 0m;
        }
    }
}
