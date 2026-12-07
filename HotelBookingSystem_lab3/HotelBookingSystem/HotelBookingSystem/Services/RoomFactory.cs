using System;

namespace HotelsManager
{
    /// <summary>
    /// Паттерн Factory: единственное место создания номеров.
    /// Новый тип номера = новый класс-наследник RoomBase + одна ветка в Create.
    /// </summary>
    public class RoomFactory
    {
        public IRoom CreateStandardRoom(string roomNumber) => new StandardRoom(Check(roomNumber));

        public IRoom CreateDeluxeRoom(string roomNumber) => new DeluxeRoom(Check(roomNumber));

        public IRoom CreateSuite(string roomNumber) => new Suite(Check(roomNumber));

        public IRoom CreateFamilyRoom(string roomNumber) => new FamilyRoom(Check(roomNumber));

        public IRoom Create(RoomType type, string roomNumber)
        {
            return type switch
            {
                RoomType.Standard => CreateStandardRoom(roomNumber),
                RoomType.Deluxe => CreateDeluxeRoom(roomNumber),
                RoomType.Suite => CreateSuite(roomNumber),
                RoomType.Family => CreateFamilyRoom(roomNumber),
                _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Неизвестный тип номера.")
            };
        }

        private static string Check(string roomNumber)
        {
            if (string.IsNullOrWhiteSpace(roomNumber))
                throw new ArgumentException("Номер комнаты не может быть пустым.", nameof(roomNumber));
            return roomNumber;
        }
    }
}
