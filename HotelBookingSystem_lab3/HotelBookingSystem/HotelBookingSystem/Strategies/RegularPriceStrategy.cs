using System;

namespace HotelsManager
{
    /// <summary>Обычный тариф: базовая цена за каждую ночь.</summary>
    public class RegularPriceStrategy : PriceStrategyBase
    {
        protected override decimal GetNightPrice(decimal basePrice, DateTime night)
        {
            return basePrice;
        }
    }
}
