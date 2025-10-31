using System;

namespace QLTN.Models
{
    /// <summary>
    /// Lightweight projection of contract information for list displays.
    /// </summary>
    public sealed class ContractListItem
    {
        public int Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string CustomerName { get; set; } = string.Empty;
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public string RoomCode { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public int? HouseId { get; set; }
        public string HouseName { get; set; } = string.Empty;
        public string HouseCode { get; set; } = string.Empty;
        public string HouseAddress { get; set; } = string.Empty;
    }
}
