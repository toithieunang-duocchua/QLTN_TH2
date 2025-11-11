using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using QLTN.Database;
using QLTN.Models;

namespace QLTN.Services
{
    public sealed class FingerprintEnrollmentService
    {
        private readonly DatabaseConnection database = DatabaseConnection.Instance;
        private readonly FingerprintIntegrationSettings settings;
        private readonly bool fingerprintSchemaAvailable;

        public FingerprintEnrollmentService(FingerprintIntegrationSettings settings = null)
        {
            this.settings = settings ?? new FingerprintIntegrationSettings();
            fingerprintSchemaAvailable = CheckFingerprintSchema();
        }

        public IReadOnlyList<FingerprintRoom> GetRooms()
        {
            return fingerprintSchemaAvailable
                ? LoadRoomsFromFingerprintSchema()
                : LoadRoomsFromLegacySchema();
        }

        public IReadOnlyList<FingerprintEnrollment> GetEnrollments(string roomFilter, string tenantKeyword)
        {
            return fingerprintSchemaAvailable
                ? LoadEnrollmentsFromFingerprintSchema(roomFilter, tenantKeyword)
                : LoadEnrollmentsFromLegacySchema(roomFilter, tenantKeyword);
        }

        public int EnsureEnrollmentRecord(int roomId, int? tenantId)
        {
            const string selectSql = @"
SELECT TOP 1 id
FROM dbo.fingerprint_enrollments
WHERE roomId = @RoomId
  AND ISNULL(tenantId, -1) = ISNULL(@TenantId, -1);";

            SqlParameter[] parameters =
            {
                new SqlParameter("@RoomId", roomId),
                new SqlParameter("@TenantId", tenantId.HasValue ? (object)tenantId.Value : DBNull.Value)
            };

            if (!fingerprintSchemaAvailable)
            {
                return 0;
            }

            object existing = database.ExecuteScalar(selectSql, parameters);
            if (existing != null && existing != DBNull.Value)
            {
                return Convert.ToInt32(existing);
            }

            const string insertSql = @"
INSERT INTO dbo.fingerprint_enrollments (house, roomId, tenantId, status, lastInviteAt, lastUpdateAt, note)
VALUES (@House, @RoomId, @TenantId, 'NOT_SET', NULL, NULL, NULL);
SELECT CAST(SCOPE_IDENTITY() AS INT);";

            SqlParameter[] insertParams =
            {
                new SqlParameter("@House", settings.HouseName),
                new SqlParameter("@RoomId", roomId),
                new SqlParameter("@TenantId", tenantId.HasValue ? (object)tenantId.Value : DBNull.Value)
            };

            object inserted = database.ExecuteScalar(insertSql, insertParams);
            return Convert.ToInt32(inserted);
        }

        public void UpdateStatus(int enrollmentId, FingerprintStatus status)
        {
            const string sql = @"
UPDATE dbo.fingerprint_enrollments
SET status = @Status,
    lastUpdateAt = GETDATE()
WHERE id = @Id;";

            SqlParameter[] parameters =
            {
                new SqlParameter("@Status", MapStatusToDatabase(status)),
                new SqlParameter("@Id", enrollmentId)
            };

            if (!fingerprintSchemaAvailable)
            {
                return;
            }

            database.ExecuteNonQuery(sql, parameters);
        }

        public void MarkInviteSent(int enrollmentId)
        {
            const string sql = @"
UPDATE dbo.fingerprint_enrollments
SET status = 'INVITED',
    lastInviteAt = GETDATE(),
    lastUpdateAt = GETDATE()
WHERE id = @Id;";

            if (!fingerprintSchemaAvailable)
            {
                return;
            }

            SqlParameter[] parameters =
            {
                new SqlParameter("@Id", enrollmentId)
            };

            database.ExecuteNonQuery(sql, parameters);
        }

        private static FingerprintEnrollment Map(DataRow row)
        {
            FingerprintEnrollment enrollment = new FingerprintEnrollment
            {
                EnrollmentId = row["enrollmentId"] == DBNull.Value ? 0 : Convert.ToInt32(row["enrollmentId"]),
                House = row["house"]?.ToString() ?? "Plumeria",
                RoomId = Convert.ToInt32(row["roomId"]),
                RoomCode = row["roomCode"]?.ToString() ?? string.Empty,
                TenantId = row["tenantId"] == DBNull.Value ? (int?)null : Convert.ToInt32(row["tenantId"]),
                TenantName = row["fullName"]?.ToString() ?? string.Empty,
                Email = row["email"]?.ToString() ?? string.Empty,
                Phone = row["phone"]?.ToString() ?? string.Empty,
                Status = MapStatusFromDatabase(row["status"]?.ToString()),
                LastInviteAt = row["lastInviteAt"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(row["lastInviteAt"]),
                LastUpdateAt = row["lastUpdateAt"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(row["lastUpdateAt"]),
                Note = row["note"]?.ToString() ?? string.Empty
            };

            return enrollment;
        }

        private static string MapStatusToDatabase(FingerprintStatus status)
        {
            switch (status)
            {
                case FingerprintStatus.Invited:
                    return "INVITED";
                case FingerprintStatus.Enrolled:
                    return "ENROLLED";
                case FingerprintStatus.Conflict:
                    return "CONFLICT";
                default:
                    return "NOT_SET";
            }
        }

        private static FingerprintStatus MapStatusFromDatabase(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return FingerprintStatus.NotSet;
            }

            switch (value.Trim().ToUpperInvariant())
            {
                case "INVITED":
                    return FingerprintStatus.Invited;
                case "ENROLLED":
                    return FingerprintStatus.Enrolled;
                case "CONFLICT":
                    return FingerprintStatus.Conflict;
                default:
                    return FingerprintStatus.NotSet;
            }
        }

        private IReadOnlyList<FingerprintRoom> LoadRoomsFromFingerprintSchema()
        {
            const string sql = @"
SELECT roomId,
       roomCode
FROM dbo.rooms
WHERE isActive = 1
  AND house = @House
ORDER BY roomCode;";

            SqlParameter[] parameters =
            {
                new SqlParameter("@House", settings.HouseName)
            };

            DataTable table = database.ExecuteQuery(sql, parameters);
            List<FingerprintRoom> rooms = new List<FingerprintRoom>(table.Rows.Count);

            foreach (DataRow row in table.Rows)
            {
                rooms.Add(new FingerprintRoom
                {
                    RoomId = Convert.ToInt32(row["roomId"]),
                    RoomCode = row["roomCode"]?.ToString() ?? string.Empty
                });
            }

            return rooms;
        }

        private IReadOnlyList<FingerprintRoom> LoadRoomsFromLegacySchema()
        {
            const string sql = @"
SELECT p.id AS roomId,
       p.maPhong AS roomCode
FROM phong AS p
LEFT JOIN cannha AS c ON c.id = p.idCanNha
WHERE (@House IS NULL OR c.tenNha = @House OR c.maNha = @House)
ORDER BY c.tenNha, p.maPhong;";

            object houseValue = string.IsNullOrWhiteSpace(settings.HouseName) ? (object)DBNull.Value : settings.HouseName;
            SqlParameter[] parameters = { new SqlParameter("@House", houseValue) };

            DataTable table = database.ExecuteQuery(sql, parameters);
            List<FingerprintRoom> rooms = new List<FingerprintRoom>(table.Rows.Count);

            foreach (DataRow row in table.Rows)
            {
                rooms.Add(new FingerprintRoom
                {
                    RoomId = Convert.ToInt32(row["roomId"]),
                    RoomCode = row["roomCode"]?.ToString() ?? string.Empty
                });
            }

            return rooms;
        }

        private IReadOnlyList<FingerprintEnrollment> LoadEnrollmentsFromFingerprintSchema(string roomFilter, string tenantKeyword)
        {
            const string sql = @"
SELECT r.roomId,
       r.roomCode,
       r.house,
       t.tenantId,
       t.fullName,
       t.email,
       t.phone,
       fe.id AS enrollmentId,
       fe.status,
       fe.lastInviteAt,
       fe.lastUpdateAt,
       fe.note
FROM dbo.rooms AS r
LEFT JOIN dbo.tenants AS t ON t.roomId = r.roomId
LEFT JOIN dbo.fingerprint_enrollments AS fe
       ON fe.roomId = r.roomId
      AND (
            (fe.tenantId = t.tenantId)
            OR (fe.tenantId IS NULL AND t.tenantId IS NULL)
          )
WHERE r.isActive = 1
  AND r.house = @House
  AND (@RoomCode IS NULL OR r.roomCode = @RoomCode)
  AND (
        @TenantFilter IS NULL
        OR (
            (ISNULL(t.fullName, '') + ISNULL(t.email, '') + ISNULL(t.phone, ''))
            LIKE @TenantLike
          )
      )
ORDER BY r.roomCode, t.fullName;";

            SqlParameter[] parameters =
            {
                new SqlParameter("@House", settings.HouseName),
                new SqlParameter("@RoomCode", string.IsNullOrWhiteSpace(roomFilter) ? (object)DBNull.Value : roomFilter),
                new SqlParameter("@TenantFilter", string.IsNullOrWhiteSpace(tenantKeyword) ? (object)DBNull.Value : tenantKeyword),
                new SqlParameter("@TenantLike", string.IsNullOrWhiteSpace(tenantKeyword) ? (object)DBNull.Value : $"%{tenantKeyword}%")
            };

            DataTable table = database.ExecuteQuery(sql, parameters);
            List<FingerprintEnrollment> enrollments = new List<FingerprintEnrollment>(table.Rows.Count);

            foreach (DataRow row in table.Rows)
            {
                enrollments.Add(Map(row));
            }

            return enrollments;
        }

        private IReadOnlyList<FingerprintEnrollment> LoadEnrollmentsFromLegacySchema(string roomFilter, string tenantKeyword)
        {
            const string sql = @"
SELECT p.id AS roomId,
       p.maPhong AS roomCode,
       c.tenNha AS house,
       nt.id AS tenantId,
       nt.hoTen AS tenantName,
       nt.email,
       nt.soDienThoai AS phone
FROM phong AS p
LEFT JOIN cannha AS c ON c.id = p.idCanNha
LEFT JOIN hopdong AS hd ON hd.idPhong = p.id AND hd.trangThai IN (N'Dang hieu luc', N'Da ky', N'Dang su dung')
LEFT JOIN nguoithue AS nt ON nt.id = hd.idNguoiDaiDien
WHERE (@House IS NULL OR c.tenNha = @House OR c.maNha = @House)
ORDER BY c.tenNha, p.maPhong;";

            object houseValue = string.IsNullOrWhiteSpace(settings.HouseName) ? (object)DBNull.Value : settings.HouseName;
            SqlParameter[] parameters = { new SqlParameter("@House", houseValue) };

            DataTable table = database.ExecuteQuery(sql, parameters);
            IEnumerable<FingerprintEnrollment> rows = table.AsEnumerable().Select(r => new FingerprintEnrollment
            {
                EnrollmentId = 0,
                House = r["house"]?.ToString() ?? settings.HouseName,
                RoomId = Convert.ToInt32(r["roomId"]),
                RoomCode = r["roomCode"]?.ToString() ?? string.Empty,
                TenantId = r["tenantId"] == DBNull.Value ? (int?)null : Convert.ToInt32(r["tenantId"]),
                TenantName = r["tenantName"]?.ToString() ?? string.Empty,
                Email = r["email"]?.ToString() ?? string.Empty,
                Phone = r["phone"]?.ToString() ?? string.Empty,
                Status = FingerprintStatus.NotSet
            });

            if (!string.IsNullOrWhiteSpace(roomFilter))
            {
                rows = rows.Where(r => string.Equals(r.RoomCode, roomFilter, StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrWhiteSpace(tenantKeyword))
            {
                string keyword = tenantKeyword.Trim().ToLowerInvariant();
                rows = rows.Where(r =>
                    (r.TenantName ?? string.Empty).ToLowerInvariant().Contains(keyword) ||
                    (r.Email ?? string.Empty).ToLowerInvariant().Contains(keyword) ||
                    (r.Phone ?? string.Empty).ToLowerInvariant().Contains(keyword));
            }

            return rows.ToList();
        }

        private bool CheckFingerprintSchema()
        {
            const string sql = "SELECT COUNT(*) FROM sys.objects WHERE object_id = OBJECT_ID('dbo.rooms');";
            try
            {
                object result = database.ExecuteScalar(sql);
                if (result == null || result == DBNull.Value)
                {
                    return false;
                }

                return Convert.ToInt32(result) > 0;
            }
            catch
            {
                return false;
            }
        }
    }
}
