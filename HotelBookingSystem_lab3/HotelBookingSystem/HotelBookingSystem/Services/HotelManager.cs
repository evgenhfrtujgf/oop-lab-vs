using System;
using System.Collections.Generic;
using System.Linq;

namespace HotelsManager
{
    public class HotelManager
    {
        private readonly List<IRoom> _rooms = new List<IRoom>();
        private readonly List<Booking> _bookings = new List<Booking>();
        private readonly NotificationManager _notificationManager;
        private readonly DiscountCalculator _discountCalculator;

        public HotelManager(NotificationManager notificationManager)
            : this(notificationManager, new DiscountCalculator())
        {
        }

        public HotelManager(NotificationManager notificationManager, DiscountCalculator discountCalculator)
        {
            _notificationManager = notificationManager ?? throw new ArgumentNullException(nameof(notificationManager));
            _discountCalculator = discountCalculator ?? throw new ArgumentNullException(nameof(discountCalculator));
        }

        public IReadOnlyList<IRoom> Rooms => _rooms;
        public IReadOnlyList<Booking> Bookings => _bookings;

        public void AddRoom(IRoom room)
        {
            ArgumentNullException.ThrowIfNull(room);
            if (_rooms.Any(r => r.RoomNumber == room.RoomNumber))
                throw new InvalidOperationException($"Номер {room.RoomNumber} уже есть в отеле.");
            _rooms.Add(room);
        }

        // --- Поиск ---

        /// <summary>Номера, находящиеся в эксплуатации (IsAvailable). Занятость по датам учитывает поиск по критериям.</summary>
        public List<IRoom> FindAvailableRooms()
        {
            return _rooms.Where(room => room.IsAvailable).ToList();
        }

        public List<IRoom> FindAvailableRooms(RoomType roomType)
        {
            return _rooms.Where(room => room.IsAvailable && room.Type == roomType).ToList();
        }

        /// <summary>Поиск по критериям: тип, вместимость, цена за ночь, свободные даты. От дешёвых к дорогим.</summary>
        public List<IRoom> FindAvailableRooms(RoomSearchCriteria criteria)
        {
            ArgumentNullException.ThrowIfNull(criteria);

            bool hasDates = false;
            DateTime periodStart = default, periodEnd = default;
            if (criteria.CheckIn is DateTime checkIn && criteria.CheckOut is DateTime checkOut)
            {
                if (checkOut.Date <= checkIn.Date)
                    throw new ArgumentException("Дата выезда должна быть позже даты заезда.");
                hasDates = true;
                periodStart = checkIn;
                periodEnd = checkOut;
            }

            return _rooms
                .Where(r => r.IsAvailable)
                .Where(r => !criteria.RoomType.HasValue || r.Type == criteria.RoomType.Value)
                .Where(r => !criteria.MinCapacity.HasValue || r.Capacity >= criteria.MinCapacity.Value)
                .Where(r => !criteria.MaxPricePerNight.HasValue || r.BasePrice <= criteria.MaxPricePerNight.Value)
                .Where(r => !hasDates || IsRoomFree(r, periodStart, periodEnd))
                .OrderBy(r => r.BasePrice)
                .ThenBy(r => r.RoomNumber)
                .ToList();
        }

        /// <summary>Свободен ли номер на период [checkIn, checkOut). Отменённые брони не мешают.</summary>
        public bool IsRoomFree(IRoom room, DateTime checkIn, DateTime checkOut)
        {
            return !_bookings.Any(b =>
                b.Room == room &&
                b.Status != BookingStatus.Cancelled &&
                b.CheckIn.Date < checkOut.Date &&
                checkIn.Date < b.CheckOut.Date);
        }

        // --- Бронирование ---

        public Booking CreateBooking(string roomNumber, string guestName, string guestEmail,
                                     DateTime checkIn, DateTime checkOut, IPriceStrategy priceStrategy,
                                     string guestPhone = "")
        {
            IRoom room = _rooms.FirstOrDefault(r => r.RoomNumber == roomNumber)
                ?? throw new InvalidOperationException($"Номер {roomNumber} не найден.");

            if (!room.IsAvailable)
                throw new InvalidOperationException($"Номер {roomNumber} выведен из эксплуатации.");

            var booking = new Booking(room, guestName, checkIn, checkOut, priceStrategy, guestEmail, guestPhone);

            if (!IsRoomFree(room, checkIn, checkOut))
                throw new InvalidOperationException($"Номер {roomNumber} занят на выбранные даты.");

            var discount = _discountCalculator.Calculate(booking);
            booking.ApplyDiscount(discount.Rate, discount.Description);

            // Observer: подписываем бронирование на все каналы уведомлений отеля
            foreach (INotification notification in _notificationManager.Notifications)
                booking.Subscribe(notification);

            _bookings.Add(booking);
            return booking;
        }

        public Booking? GetBooking(int bookingId)
        {
            return _bookings.FirstOrDefault(b => b.BookingId == bookingId);
        }

        public void CancelBooking(int bookingId)
        {
            Booking booking = GetBooking(bookingId)
                ?? throw new InvalidOperationException($"Бронирование №{bookingId} не найдено.");
            booking.Cancel();
        }

        // --- Статистика ---

        public void ShowHotelStatus()
        {
            DateTime today = DateTime.Today;
            int active = _bookings.Count(b => b.Status != BookingStatus.Cancelled);
            int cancelled = _bookings.Count(b => b.Status == BookingStatus.Cancelled);

            Console.WriteLine($"Номеров в отеле: {_rooms.Count}, активных бронирований: {active}, отменённых: {cancelled}");

            foreach (IRoom room in _rooms)
            {
                string state;
                if (!room.IsAvailable)
                    state = "выведен из эксплуатации";
                else if (_bookings.Any(b => b.Room == room && b.Status != BookingStatus.Cancelled &&
                                            b.CheckIn.Date <= today && today < b.CheckOut.Date))
                    state = "занят сегодня";
                else
                    state = "свободен сегодня";

                Console.WriteLine($"  {room.GetDescription()} - {room.BasePrice:N0} руб./ночь, {state}");
            }
        }

        public Dictionary<RoomType, int> GetRoomStatistics()
        {
            var statistics = Enum.GetValues<RoomType>().ToDictionary(type => type, type => 0);
            foreach (IRoom room in _rooms)
                statistics[room.Type]++;
            return statistics;
        }
    }
}
