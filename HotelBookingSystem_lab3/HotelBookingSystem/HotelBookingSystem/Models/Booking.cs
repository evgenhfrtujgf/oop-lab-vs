using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace HotelsManager
{
    /// <summary>
    /// Бронирование. Одновременно является субъектом паттерна Observer:
    /// подписчики (INotification) получают сообщения при подтверждении и отмене.
    /// </summary>
    public class Booking
    {
        private static int _counter;
        private readonly List<INotification> _notifications = new List<INotification>();

        public int BookingId { get; }
        public IRoom Room { get; }
        public string GuestName { get; }
        public string GuestEmail { get; }
        public string GuestPhone { get; }
        public DateTime CheckIn { get; }
        public DateTime CheckOut { get; }
        public DateTime CreatedAt { get; }
        public IPriceStrategy PriceStrategy { get; }
        public BookingStatus Status { get; private set; } = BookingStatus.Pending;

        /// <summary>Стоимость проживания по выбранной ценовой стратегии, до скидок.</summary>
        public decimal PriceBeforeDiscount { get; }
        public decimal DiscountRate { get; private set; }
        public string DiscountDescription { get; private set; } = "без скидки";

        public int Nights => (CheckOut.Date - CheckIn.Date).Days;
        public decimal TotalPrice => Math.Round(PriceBeforeDiscount * (1m - DiscountRate), 2);

        public Booking(IRoom room, string guestName, DateTime checkIn, DateTime checkOut,
                       IPriceStrategy priceStrategy, string guestEmail = "", string guestPhone = "")
        {
            ArgumentNullException.ThrowIfNull(room);
            ArgumentNullException.ThrowIfNull(priceStrategy);
            if (string.IsNullOrWhiteSpace(guestName))
                throw new ArgumentException("Имя гостя не может быть пустым.", nameof(guestName));
            if (checkOut.Date <= checkIn.Date)
                throw new ArgumentException("Дата выезда должна быть позже даты заезда.");

            BookingId = Interlocked.Increment(ref _counter);
            Room = room;
            GuestName = guestName;
            GuestEmail = guestEmail ?? "";
            GuestPhone = guestPhone ?? "";
            CheckIn = checkIn;
            CheckOut = checkOut;
            CreatedAt = DateTime.Now;
            PriceStrategy = priceStrategy;
            PriceBeforeDiscount = priceStrategy.CalculatePrice(room.BasePrice, Nights, checkIn);
        }

        // --- Observer: подписка на уведомления ---

        public void Subscribe(INotification notification)
        {
            ArgumentNullException.ThrowIfNull(notification);
            if (!_notifications.Contains(notification))
                _notifications.Add(notification);
        }

        public void Unsubscribe(INotification notification)
        {
            _notifications.Remove(notification);
        }

        public void ApplyDiscount(decimal rate, string description)
        {
            if (rate < 0m || rate > 1m)
                throw new ArgumentOutOfRangeException(nameof(rate), "Скидка должна быть от 0 до 1.");
            DiscountRate = rate;
            DiscountDescription = description;
        }

        public void Confirm()
        {
            if (Status != BookingStatus.Pending)
                throw new InvalidOperationException($"Нельзя подтвердить бронирование в статусе «{Status}».");

            Status = BookingStatus.Confirmed;
            Notify($"Бронирование №{BookingId} подтверждено: {Room.GetDescription()}, " +
                   $"{CheckIn:dd.MM.yyyy} - {CheckOut:dd.MM.yyyy} ({Nights} ноч.), итого {TotalPrice:N2} руб.");
        }

        public void Cancel()
        {
            if (Status == BookingStatus.Cancelled)
                throw new InvalidOperationException("Бронирование уже отменено.");

            Status = BookingStatus.Cancelled;
            Notify($"Бронирование №{BookingId} ({Room.GetDescription()}) отменено.");
        }

        private void Notify(string message)
        {
            foreach (INotification notification in _notifications.ToList())
            {
                string recipient = notification.Type == NotificationType.SMS ? GuestPhone : GuestEmail;
                if (string.IsNullOrWhiteSpace(recipient)) continue;
                notification.Send(message, recipient);
            }
        }
    }
}
