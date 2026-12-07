using System;

namespace HotelsManager
{
    /// <summary>Выходной тариф: надбавка 20% за ночи с пятницы на субботу и с субботы на воскресенье.</summary>
    public class WeekendPriceStrategy : PriceStrategyBase
    {
        private const decimal WeekendSurcharge = 1.20m;

        protected override decimal GetNightPrice(decimal basePrice, DateTime night)
        {
            bool isWeekendNight = night.DayOfWeek == DayOfWeek.Friday || night.DayOfWeek == DayOfWeek.Saturday;
            return isWeekendNight ? basePrice * WeekendSurcharge : basePrice;
        }
    }
}
