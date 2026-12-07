using System;

namespace HotelsManager
{
    /// <summary>
    /// Общая часть ценовых стратегий: проверка входных данных и суммирование по ночам.
    /// Наследники определяют только цену одной ночи.
    /// </summary>
    public abstract class PriceStrategyBase : IPriceStrategy
    {
        public decimal CalculatePrice(decimal basePrice, int days, DateTime checkInDate)
        {
            if (basePrice < 0m)
                throw new ArgumentOutOfRangeException(nameof(basePrice), "Цена не может быть отрицательной.");
            if (days <= 0)
                throw new ArgumentOutOfRangeException(nameof(days), "Количество ночей должно быть больше нуля.");

            decimal total = 0m;
            for (int i = 0; i < days; i++)
            {
                total += GetNightPrice(basePrice, checkInDate.Date.AddDays(i));
            }
            return Math.Round(total, 2);
        }

        /// <summary>Цена одной ночи, начинающейся в указанную дату.</summary>
        protected abstract decimal GetNightPrice(decimal basePrice, DateTime night);
    }
}
