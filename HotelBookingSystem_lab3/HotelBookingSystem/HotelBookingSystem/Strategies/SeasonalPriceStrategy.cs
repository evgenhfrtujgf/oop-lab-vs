using System;

namespace HotelsManager
{
    /// <summary>
    /// Сезонный тариф: праздники (20 декабря - 10 января) x1.5, лето (июнь - август) x1.3,
    /// низкий сезон (апрель, ноябрь) x0.85, остальное время x1.
    /// </summary>
    public class SeasonalPriceStrategy : PriceStrategyBase
    {
        protected override decimal GetNightPrice(decimal basePrice, DateTime night)
        {
            return basePrice * GetCoefficient(night);
        }

        private static decimal GetCoefficient(DateTime date)
        {
            int month = date.Month;
            int day = date.Day;

            if ((month == 12 && day >= 20) || (month == 1 && day <= 10)) return 1.50m;
            if (month >= 6 && month <= 8) return 1.30m;
            if (month == 4 || month == 11) return 0.85m;
            return 1.00m;
        }
    }
}
