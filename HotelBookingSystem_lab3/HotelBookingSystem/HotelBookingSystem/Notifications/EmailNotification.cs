using System;

namespace HotelsManager
{
    public class EmailNotification : INotification
    {
        public NotificationType Type => NotificationType.Email;

        public bool Send(string message, string recipient)
        {
            Console.WriteLine($"📧 Email для {recipient}: {message}");
            return true;
        }
    }
}
