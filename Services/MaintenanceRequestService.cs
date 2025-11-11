using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using QLTN.Database;

namespace QLTN.Services
{
    /// <summary>
    /// Provides persistence helpers for maintenance request workflow.
    /// </summary>
    public sealed class MaintenanceRequestService
    {
        public IReadOnlyList<RoomOption> GetRoomOptions()
        {
            const string query = @"
SELECT id, maPhong
FROM phong
ORDER BY maPhong";

            DataTable table = DatabaseConnection.Instance.ExecuteQuery(query);
            List<RoomOption> rooms = new List<RoomOption>(table.Rows.Count);
            foreach (DataRow row in table.Rows)
            {
                rooms.Add(new RoomOption
                {
                    Id = row.Field<int>("id"),
                    Code = row.Field<string>("maPhong") ?? "N/A"
                });
            }

            return rooms;
        }

        public int CreateRequest(MaintenanceRequestCreateModel model)
        {
            if (model == null)
            {
                throw new ArgumentNullException(nameof(model));
            }

            const string insertQuery = @"
INSERT INTO yeucaubaotri
    (idPhong, nguoiYeuCau, loaiYeuCau, moTa, mucDoUuTien, trangThai, ngayYeuCau, chiPhi, ghiChu)
VALUES
    (@RoomId, @Requester, @Category, @Description, @Priority, @Status, @RequestDate, @Cost, @Notes);
SELECT CAST(SCOPE_IDENTITY() AS INT);";

            SqlParameter[] parameters =
            {
                new SqlParameter("@RoomId", model.RoomId),
                new SqlParameter("@Requester", model.Requester ?? string.Empty),
                new SqlParameter("@Category", model.Category ?? string.Empty),
                new SqlParameter("@Description", model.Description ?? string.Empty),
                new SqlParameter("@Priority", model.Priority ?? "Trung bình"),
                new SqlParameter("@Status", model.Status ?? "Chờ xử lý"),
                new SqlParameter("@RequestDate", model.RequestDate),
                new SqlParameter("@Cost", model.Cost ?? (object)DBNull.Value),
                new SqlParameter("@Notes", string.IsNullOrWhiteSpace(model.Notes) ? (object)DBNull.Value : model.Notes)
            };

            object result = DatabaseConnection.Instance.ExecuteScalar(insertQuery, parameters);
            return Convert.ToInt32(result);
        }

        public sealed class RoomOption
        {
            public int Id { get; set; }
            public string Code { get; set; } = string.Empty;

            public override string ToString() => Code;
        }

        public sealed class MaintenanceRequestCreateModel
        {
            public int RoomId { get; set; }
            public string Requester { get; set; } = string.Empty;
            public string Category { get; set; } = string.Empty;
            public string Description { get; set; } = string.Empty;
            public string Priority { get; set; } = "Trung bình";
            public string Status { get; set; } = "Chờ xử lý";
            public DateTime RequestDate { get; set; } = DateTime.Today;
            public decimal? Cost { get; set; }
            public string Notes { get; set; } = string.Empty;
        }
    }
}
