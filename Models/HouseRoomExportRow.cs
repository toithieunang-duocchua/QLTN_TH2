using System;

namespace QLTN.Models
{
    /// <summary>
    /// Projection model used when exporting the Houses & Rooms dataset.
    /// </summary>
    public sealed class HouseRoomExportRow
    {
        public int HouseId { get; set; }
        public string HouseCode { get; set; } = string.Empty;
        public string HouseName { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public decimal? HouseArea { get; set; }
        public int? FloorCount { get; set; }
        public int TotalRooms { get; set; }
        public string RoomCode { get; set; } = string.Empty;
        public int? RoomFloor { get; set; }
        public decimal? RoomArea { get; set; }
        public decimal? RoomRent { get; set; }
        public string RoomStatus { get; set; } = string.Empty;
    }
}
