using System;

namespace HotelsManager
{
    /// <summary>Критерии поиска номеров. Незаполненные (null) критерии не учитываются.</summary>
    public class RoomSearchCriteria
    {
        public RoomType? RoomType { get; set; }
        public int? MinCapacity { get; set; }
        public decimal? MaxPricePerNight { get; set; }
        public DateTime? CheckIn { get; set; }
        public DateTime? CheckOut { get; set; }
    }
}
