using System;

namespace HotelsManager
{
    /// <summary>Дополнительный канал: push-уведомление в мобильное приложение отеля.</summary>
    public class PushNotification : INotification
    {
        public NotificationType Type => NotificationType.Push;

        public bool Send(string message, string recipient)
        {
            Console.WriteLine($"🔔 Push для {recipient}: {message}");
            return true;
        }
    }
}
