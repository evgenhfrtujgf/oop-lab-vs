using System;
using System.Collections.Generic;

namespace HotelsManager
{
    /// <summary>Складывает скидки всех правил, но не больше 30%.</summary>
    public class DiscountCalculator
    {
        public const decimal MaxRate = 0.30m;

        private readonly List<IDiscountPolicy> _policies = new List<IDiscountPolicy>();

        public DiscountCalculator()
        {
            _policies.Add(new LongStayDiscount());
            _policies.Add(new EarlyBookingDiscount());
        }

        public DiscountCalculator(IEnumerable<IDiscountPolicy> policies)
        {
            _policies.AddRange(policies);
        }

        public void AddPolicy(IDiscountPolicy policy)
        {
            ArgumentNullException.ThrowIfNull(policy);
            _policies.Add(policy);
        }

        public (decimal Rate, string Description) Calculate(Booking booking)
        {
            decimal total = 0m;
            var parts = new List<string>();

            foreach (IDiscountPolicy policy in _policies)
            {
                decimal rate = policy.GetRate(booking);
                if (rate <= 0m) continue;
                total += rate;
                parts.Add($"{policy.Name} {rate * 100:0.#}%");
            }

            if (parts.Count == 0) return (0m, "без скидки");

            decimal capped = Math.Min(total, MaxRate);
            string description = string.Join(" + ", parts);
            if (capped < total) description += $" (ограничено {MaxRate * 100:0.#}%)";
            return (capped, description);
        }
    }
}
