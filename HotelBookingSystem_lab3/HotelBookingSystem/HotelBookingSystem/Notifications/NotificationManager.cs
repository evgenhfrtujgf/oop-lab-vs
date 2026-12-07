using System;
using System.Collections.Generic;

namespace HotelsManager
{
    /// <summary>
    /// Хранит набор каналов уведомлений. Новые бронирования подписываются на все каналы менеджера.
    /// </summary>
    public class NotificationManager
    {
        private readonly List<INotification> _notifications = new List<INotification>();

        public IReadOnlyList<INotification> Notifications => _notifications;

        public void AddNotification(INotification notification)
        {
            ArgumentNullException.ThrowIfNull(notification);
            _notifications.Add(notification);
        }

        public void RemoveNotification(INotification notification)
        {
            _notifications.Remove(notification);
        }

        public void Broadcast(string message, string recipient)
        {
            foreach (var notification in _notifications)
            {
                notification.Send(message, recipient);
            }
        }
    }
}
