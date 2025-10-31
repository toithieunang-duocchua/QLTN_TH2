using System;

namespace QLTN.Models
{
    /// <summary>
    /// Domain model representing a rental contract between a tenant and a room.
    /// </summary>
    public sealed class Contract
    {
        public int Id { get; set; }
        public int RoomId { get; set; }
        public string RoomCode { get; set; } = string.Empty;
        public string HouseName { get; set; } = string.Empty;
        public int TenantId { get; set; }
        public string TenantName { get; set; } = string.Empty;
        public string TenantPhone { get; set; } = string.Empty;
        public string TenantCitizenId { get; set; } = string.Empty;
        public string TenantEmail { get; set; } = string.Empty;
        public string ContractNumber { get; set; } = string.Empty;
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public decimal DepositAmount { get; set; }
        public string Notes { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string ContractFilePath { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public decimal? MonthlyRent { get; set; }

        public bool IsActive => string.Equals(Status, "Dang hieu luc", StringComparison.OrdinalIgnoreCase);
        public bool IsExpired => string.Equals(Status, "Het han", StringComparison.OrdinalIgnoreCase);
        public bool IsCancelled => string.Equals(Status, "Da huy", StringComparison.OrdinalIgnoreCase);
    }
}
