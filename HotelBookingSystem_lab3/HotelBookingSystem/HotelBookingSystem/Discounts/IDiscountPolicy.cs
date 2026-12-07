namespace HotelsManager
{
    /// <summary>Правило скидки (Strategy). Возвращает долю от 0 до 1.</summary>
    public interface IDiscountPolicy
    {
        string Name { get; }
        decimal GetRate(Booking booking);
    }
}
