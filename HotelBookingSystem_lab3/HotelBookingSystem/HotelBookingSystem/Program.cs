using System.Text;

namespace HotelsManager
{
    class Program
    {
        static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.WriteLine("=== СИСТЕМА БРОНИРОВАНИЯ ОТЕЛЯ ===\n");

            // Инициализация менеджера уведомлений (три канала, Push - дополнительный)
            var notificationManager = new NotificationManager();
            notificationManager.AddNotification(new EmailNotification());
            notificationManager.AddNotification(new SMSNotification());
            notificationManager.AddNotification(new PushNotification());

            // Инициализация менеджера отеля
            var hotelManager = new HotelManager(notificationManager);

            // Запуск тестов
            RunTests(hotelManager, notificationManager);

            Console.WriteLine("\n=== ТЕСТИРОВАНИЕ ЗАВЕРШЕНО ===");
        }

        static void RunTests(HotelManager hotelManager, NotificationManager notificationManager)
        {
            Test1_BasicRoomOperations(hotelManager);
            Test2_PriceStrategies();
            Test3_NotificationSystem(notificationManager);
            Test4_BookingSystem(hotelManager);
            Test5_HotelStatistics(hotelManager);
            Test6_SearchByCriteria(hotelManager);
            Test7_DiscountsAndCancellation(hotelManager);
        }

        static void Test1_BasicRoomOperations(HotelManager hotelManager)
        {
            Console.WriteLine("--- ТЕСТ 1: Базовые операции с номерами (Factory) ---");

            try
            {
                // Номера создаются через фабрику
                var factory = new RoomFactory();
                var rooms = new List<IRoom>
                {
                    factory.CreateStandardRoom("101"),
                    factory.CreateStandardRoom("102"),
                    factory.CreateDeluxeRoom("201"),
                    factory.CreateSuite("301"),
                    factory.CreateFamilyRoom("401")   // дополнительный тип номера
                };

                foreach (var room in rooms)
                {
                    Console.WriteLine($"Создан номер: {room.GetDescription()}");
                    hotelManager.AddRoom(room);
                }

                Console.WriteLine("✅ Базовые операции с номерами выполнены успешно");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Ошибка: {ex.Message}");
            }
        }

        static void Test2_PriceStrategies()
        {
            Console.WriteLine("\n--- ТЕСТ 2: Стратегии ценообразования (Strategy) ---");

            try
            {
                var basePrice = 3000m;
                var days = 3;
                var checkInDate = new DateTime(2024, 12, 25); // Праздничные даты

                var regularStrategy = new RegularPriceStrategy();
                var weekendStrategy = new WeekendPriceStrategy();
                var seasonalStrategy = new SeasonalPriceStrategy();

                Console.WriteLine($"Базовая цена: {basePrice} руб./ночь");
                Console.WriteLine($"Период: {days} ночей");
                Console.WriteLine($"Заезд: {checkInDate:dd.MM.yyyy}");

                Console.WriteLine($"Обычный тариф: {regularStrategy.CalculatePrice(basePrice, days, checkInDate)} руб.");
                Console.WriteLine($"Выходной тариф: {weekendStrategy.CalculatePrice(basePrice, days, checkInDate)} руб.");
                Console.WriteLine($"Сезонный тариф: {seasonalStrategy.CalculatePrice(basePrice, days, checkInDate)} руб.");

                Console.WriteLine("✅ Стратегии ценообразования работают");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Ошибка: {ex.Message}");
            }
        }

        static void Test3_NotificationSystem(NotificationManager notificationManager)
        {
            Console.WriteLine("\n--- ТЕСТ 3: Система уведомлений ---");

            try
            {
                var testMessage = "Тестовое уведомление от системы бронирования";
                var testRecipient = "client@example.com";

                Console.WriteLine("Отправка тестовых уведомлений...");
                notificationManager.Broadcast(testMessage, testRecipient);

                Console.WriteLine("✅ Система уведомлений работает");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Ошибка: {ex.Message}");
            }
        }

        static void Test4_BookingSystem(HotelManager hotelManager)
        {
            Console.WriteLine("\n--- ТЕСТ 4: Система бронирования (Observer) ---");

            try
            {
                var checkIn = DateTime.Now.AddDays(7);
                var checkOut = DateTime.Now.AddDays(10);

                // Поиск доступных номеров
                var availableRooms = hotelManager.FindAvailableRooms();
                Console.WriteLine($"Найдено доступных номеров: {availableRooms.Count}");

                if (availableRooms.Count > 0)
                {
                    var booking = hotelManager.CreateBooking(
                        availableRooms[0].RoomNumber,
                        "Иван Петров",
                        "ivan.petrov@mail.ru",
                        checkIn,
                        checkOut,
                        new RegularPriceStrategy(),
                        "+375291234567"
                    );

                    Console.WriteLine($"Создано бронирование #{booking.BookingId}");
                    Console.WriteLine($"Гость: {booking.GuestName}");
                    Console.WriteLine($"Стоимость: {booking.TotalPrice} руб.");

                    // Подтверждение бронирования: наблюдатели получают уведомления
                    booking.Confirm();

                    // Повторное бронирование того же номера на те же даты должно быть отклонено
                    try
                    {
                        hotelManager.CreateBooking(
                            availableRooms[0].RoomNumber, "Пётр Сидоров", "petr@mail.ru",
                            checkIn, checkOut, new RegularPriceStrategy());
                        Console.WriteLine("❌ Конфликт дат не обнаружен");
                    }
                    catch (InvalidOperationException ex)
                    {
                        Console.WriteLine($"✅ Конфликт дат обнаружен: {ex.Message}");
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Ошибка: {ex.Message}");
            }
        }

        static void Test5_HotelStatistics(HotelManager hotelManager)
        {
            Console.WriteLine("\n--- ТЕСТ 5: Статистика отеля ---");

            try
            {
                hotelManager.ShowHotelStatus();

                var statistics = hotelManager.GetRoomStatistics();
                Console.WriteLine("\nСтатистика по типам номеров:");
                foreach (var stat in statistics)
                {
                    Console.WriteLine($"  {stat.Key}: {stat.Value} номеров");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Ошибка: {ex.Message}");
            }
        }

        static void Test6_SearchByCriteria(HotelManager hotelManager)
        {
            Console.WriteLine("\n--- ТЕСТ 6: Поиск номеров по критериям ---");

            try
            {
                Console.WriteLine("От 3 гостей, до 5000 руб./ночь, на завтра-послезавтра:");
                PrintRooms(hotelManager.FindAvailableRooms(new RoomSearchCriteria
                {
                    MinCapacity = 3,
                    MaxPricePerNight = 5000m,
                    CheckIn = DateTime.Now.AddDays(1),
                    CheckOut = DateTime.Now.AddDays(2)
                }));

                Console.WriteLine("Стандартные номера на даты, когда номер 101 занят (Тест 4):");
                PrintRooms(hotelManager.FindAvailableRooms(new RoomSearchCriteria
                {
                    RoomType = RoomType.Standard,
                    CheckIn = DateTime.Now.AddDays(7),
                    CheckOut = DateTime.Now.AddDays(10)
                }));

                Console.WriteLine("Семейные номера:");
                PrintRooms(hotelManager.FindAvailableRooms(new RoomSearchCriteria { RoomType = RoomType.Family }));
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Ошибка: {ex.Message}");
            }
        }

        static void Test7_DiscountsAndCancellation(HotelManager hotelManager)
        {
            Console.WriteLine("\n--- ТЕСТ 7: Скидки и отмена бронирования ---");

            try
            {
                // 10 ночей, заезд через 40 дней: длительное проживание 10% + раннее бронирование 5%
                var checkIn = DateTime.Now.AddDays(40);
                var checkOut = checkIn.AddDays(10);

                var booking = hotelManager.CreateBooking(
                    "201", "Анна Иванова", "anna@mail.com", checkIn, checkOut,
                    new RegularPriceStrategy(), "+375291112233");

                Console.WriteLine($"Стоимость без скидки: {booking.PriceBeforeDiscount:N2} руб.");
                Console.WriteLine($"Скидка: {booking.DiscountDescription}");
                Console.WriteLine($"Итого: {booking.TotalPrice:N2} руб.");

                booking.Confirm();

                Console.WriteLine("\nОтмена бронирования:");
                hotelManager.CancelBooking(booking.BookingId);

                bool free = hotelManager.IsRoomFree(booking.Room, checkIn, checkOut);
                Console.WriteLine(free
                    ? "✅ После отмены номер снова свободен на эти даты"
                    : "❌ Номер остался занятым");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"❌ Ошибка: {ex.Message}");
            }
        }

        static void PrintRooms(List<IRoom> rooms)
        {
            if (rooms.Count == 0)
            {
                Console.WriteLine("  Подходящих номеров нет.");
                return;
            }

            foreach (var room in rooms)
            {
                Console.WriteLine($"  {room.GetDescription()} - {room.BasePrice:N0} руб./ночь, до {room.Capacity} гост.");
            }
        }
    }
}
