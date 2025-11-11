using System;

namespace QLTN.Models
{
    /// <summary>
    /// Thực thể ánh xạ 1-1 với bảng dbo.fingerprint_enrollments, đi kèm thông tin phòng và khách thuê.
    /// </summary>
    public sealed class FingerprintEnrollment
    {
        public int EnrollmentId { get; set; }
        public string House { get; set; } = "Plumeria";
        public int RoomId { get; set; }
        public string RoomCode { get; set; } = string.Empty;
        public int? TenantId { get; set; }
        public string TenantName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public FingerprintStatus Status { get; set; } = FingerprintStatus.NotSet;
        public DateTime? LastInviteAt { get; set; }
        public DateTime? LastUpdateAt { get; set; }
        public string Note { get; set; } = string.Empty;

        public string StatusText => Status.ToString().ToUpperInvariant();
    }
}

