using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using QLTN.Database;
using QLTN.Models;
using QLTN.Utilities;
using System.Text.RegularExpressions;

namespace QLTN.Services
{
    /// <summary>
    /// Data access helpers for listing and managing rental contracts.
    /// </summary>
    public sealed class ContractService
    {
        /// <summary>
        /// Truy vấn DB để lấy danh sách trạng thái hợp đồng hợp lệ theo CHECK constraint cột trangThai.
        /// Trả về danh sách literal đúng như DB yêu cầu (ví dụ: dang_hieu_luc, cho_thanh_toan, ...).
        /// </summary>
        public IReadOnlyList<string> GetAllowedStatusesFromDatabase()
        {
            const string sql = @"SELECT TOP 1 cc.definition
FROM sys.check_constraints AS cc
INNER JOIN sys.tables AS t ON cc.parent_object_id = t.object_id
INNER JOIN sys.columns AS c ON c.object_id = t.object_id AND cc.definition LIKE '%' + c.name + '%' 
WHERE t.name = 'hopdong' AND cc.definition LIKE '%trangThai%';";

            DataTable dt = DatabaseConnection.Instance.ExecuteQuery(sql);
            if (dt.Rows.Count == 0)
            {
                // Không tìm thấy constraint: trả về rỗng, UI nên yêu cầu người dùng chọn từ danh sách có sẵn
                return Array.Empty<string>();
            }

            string definition = dt.Rows[0].Field<string>(0) ?? string.Empty;
            return ParseAllowedStatuses(definition);
        }

        /// <summary>
        /// Map nhãn UI tiếng Việt sang literal DB. Nếu không map được sẽ trả về null.
        /// </summary>
        public string MapUiStatusToDatabase(string uiStatus)
        {
            if (string.IsNullOrWhiteSpace(uiStatus))
            {
                return null;
            }

            IReadOnlyList<string> allowed = GetAllowedStatusesFromDatabase();
            if (allowed.Count == 0)
            {
                return null;
            }

            string normUi = InputSanitizer.RemoveDiacritics(uiStatus).ToLowerInvariant().Trim()
                .Replace(' ', '_');

            // Thử khớp trực tiếp theo chuẩn hóa cơ bản
            foreach (string a in allowed)
            {
                string na = a?.Trim() ?? string.Empty;
                string normA = InputSanitizer.RemoveDiacritics(na).ToLowerInvariant().Trim();
                if (normA == normUi || normA.Replace(" ", "_") == normUi)
                {
                    return na;
                }
            }

            // Thử heuristic theo nhóm nghĩa
            foreach (string a in allowed)
            {
                string na = a?.Trim() ?? string.Empty;
                string normA = InputSanitizer.RemoveDiacritics(na).ToLowerInvariant();

                bool isActive = normUi.Contains("dang") && (normUi.Contains("hieu") || normUi.Contains("luc"));
                bool isPaid = normUi.Contains("da") && normUi.Contains("thanh") && normUi.Contains("toan");
                bool isPending = normUi.Contains("cho") && normUi.Contains("thanh");
                bool isProcessing = normUi.Contains("dang") && normUi.Contains("xu") && normUi.Contains("ly");
                bool isOverdue = normUi.Contains("qua") && normUi.Contains("han");
                bool isCancelled = (normUi.Contains("da") || normUi.Contains("bi")) && normUi.Contains("huy");
                bool isStopped = normUi.Contains("tam") && normUi.Contains("dung");
                bool isExpired = normUi.Contains("het") && normUi.Contains("han");

                if (isActive && normA.Contains("dang") && normA.Contains("hieu") && normA.Contains("luc")) return na;
                if (isPaid && normA.Contains("da") && normA.Contains("thanh") && normA.Contains("toan")) return na;
                if (isPending && normA.Contains("cho") && normA.Contains("thanh")) return na;
                if (isProcessing && normA.Contains("dang") && normA.Contains("xu") && normA.Contains("ly")) return na;
                if (isOverdue && normA.Contains("qua") && normA.Contains("han")) return na;
                if (isCancelled && normA.Contains("huy")) return na;
                if (isStopped && normA.Contains("tam") && normA.Contains("dung")) return na;
                if (isExpired && normA.Contains("het") && normA.Contains("han")) return na;
            }

            return null;
        }

        /// <summary>
        /// Kiểm tra nhanh giá trị đã hợp lệ theo DB chưa.
        /// </summary>
        public bool IsValidDatabaseStatus(string value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return false;
            }
            var allowed = GetAllowedStatusesFromDatabase();
            foreach (string a in allowed)
            {
                if (string.Equals(a?.Trim(), value.Trim(), StringComparison.Ordinal))
                {
                    return true;
                }
            }
            return false;
        }

        private static IReadOnlyList<string> ParseAllowedStatuses(string checkDefinition)
        {
            // Tìm mẫu IN ('a','b','c')
            Match m = Regex.Match(checkDefinition ?? string.Empty, "IN\\s*\\((.*?)\\)", RegexOptions.IgnoreCase | RegexOptions.Singleline);
            if (m.Success)
            {
                string inside = m.Groups[1].Value;
                // Tách theo dấu phẩy, loại bỏ nháy đơn
                string[] parts = Regex.Split(inside, ",");
                List<string> values = new List<string>();
                foreach (string p in parts)
                {
                    string v = p.Trim().Trim('\'', '"');
                    if (!string.IsNullOrEmpty(v))
                    {
                        values.Add(v);
                    }
                }
                return values;
            }

            // Fallback: tìm các so sánh = '...'
            MatchCollection mc = Regex.Matches(checkDefinition ?? string.Empty, "=\\s*'([^']+)'", RegexOptions.IgnoreCase);
            if (mc.Count > 0)
            {
                List<string> values = new List<string>();
                foreach (Match x in mc)
                {
                    values.Add(x.Groups[1].Value);
                }
                return values;
            }

            return Array.Empty<string>();
        }
        public IReadOnlyList<ContractListItem> GetContracts()
        {
            const string query = @"
SELECT
    hd.id,
    hd.soHopDong,
    ISNULL(nt.hoTen, '') AS hoTen,
    hd.ngayBatDau,
    hd.ngayKetThuc,
    ISNULL(p.maPhong, '') AS maPhong,
    ISNULL(hd.trangThai, '') AS trangThai,
    c.id          AS HouseId,
    ISNULL(c.tenNha, '') AS tenNha,
    ISNULL(c.maNha, '')  AS maNha,
    ISNULL(NULLIF(c.streetAddress, ''), ISNULL(c.diaChi, '')) AS diaChi
FROM hopdong AS hd
LEFT JOIN nguoithue AS nt ON nt.id = hd.idNguoiDaiDien
LEFT JOIN phong AS p ON p.id = hd.idPhong
LEFT JOIN cannha AS c ON c.id = p.idCanNha
ORDER BY hd.ngayBatDau DESC, hd.id DESC;";

            DataTable table = DatabaseConnection.Instance.ExecuteQuery(query);
            List<ContractListItem> contracts = new List<ContractListItem>(table.Rows.Count);

            foreach (DataRow row in table.Rows)
            {
                contracts.Add(MapContract(row));
            }

            return contracts;
        }

        public bool DeleteContract(int contractId)
        {
            const string query = "DELETE FROM hopdong WHERE id = @Id";
            SqlParameter[] parameters = { new SqlParameter("@Id", contractId) };
            int affected = DatabaseConnection.Instance.ExecuteNonQuery(query, parameters);
            return affected > 0;
        }

        private static ContractListItem MapContract(DataRow row)
        {
            return new ContractListItem
            {
                Id = row.Field<int>("id"),
                Code = row.Field<string>("soHopDong") ?? string.Empty,
                CustomerName = row.Field<string>("hoTen") ?? string.Empty,
                StartDate = row.Field<DateTime>("ngayBatDau"),
                EndDate = row.Field<DateTime>("ngayKetThuc"),
                RoomCode = row.Field<string>("maPhong") ?? string.Empty,
                Status = NormalizeStatus(row.Field<string>("trangThai") ?? string.Empty),
                HouseId = row.IsNull("HouseId") ? (int?)null : Convert.ToInt32(row["HouseId"]),
                HouseName = row.Field<string>("tenNha") ?? string.Empty,
                HouseCode = row.Field<string>("maNha") ?? string.Empty,
                HouseAddress = row.Field<string>("diaChi") ?? string.Empty
            };
        }

        private static string NormalizeStatus(string status)
        {
            if (string.IsNullOrWhiteSpace(status))
            {
                return string.Empty;
            }

            string normalized = InputSanitizer.RemoveDiacritics(status).ToLowerInvariant().Trim();

            if (normalized.Contains("dang") && normalized.Contains("hieu") && normalized.Contains("luc"))
            {
                return "Đang hiệu lực";
            }

            if (normalized.Contains("het") && normalized.Contains("han"))
            {
                return "Đã hết hạn";
            }

            if (normalized.Contains("tam") && normalized.Contains("dung"))
            {
                return "Tạm dừng";
            }

            return status.Trim();
        }

        /// <summary>
        /// Ném lỗi nếu trạng thái UI không map được sang giá trị hợp lệ trong DB.
        /// </summary>
        public void EnsureStatusValidOrThrow(string uiStatus)
        {
            string mapped = MapUiStatusToDatabase(uiStatus);
            if (string.IsNullOrEmpty(mapped))
            {
                var allowed = string.Join(", ", GetAllowedStatusesFromDatabase());
                throw new InvalidOperationException(
                    string.IsNullOrEmpty(allowed)
                        ? "Trạng thái không hợp lệ theo ràng buộc CSDL."
                        : $"Trạng thái không hợp lệ. Giá trị cho phép: {allowed}");
            }
        }

        /// <summary>
        /// Cập nhật cột trangThai theo id hợp đồng, tự động map từ nhãn UI sang literal DB và kiểm tra hợp lệ.
        /// </summary>
        public bool UpdateContractStatus(int contractId, string uiStatus)
        {
            string dbStatus = MapUiStatusToDatabase(uiStatus);
            if (string.IsNullOrEmpty(dbStatus))
            {
                EnsureStatusValidOrThrow(uiStatus); // sẽ ném lỗi mô tả rõ
                return false;
            }

            const string sql = "UPDATE hopdong SET trangThai = @status WHERE id = @id";
            SqlParameter[] parameters =
            {
                new SqlParameter("@status", dbStatus),
                new SqlParameter("@id", contractId)
            };
            int affected = DatabaseConnection.Instance.ExecuteNonQuery(sql, parameters);
            return affected > 0;
        }

        /// <summary>
        /// Lấy chi tiết hợp đồng theo ID, bao gồm thông tin người thuê, phòng, và người cho thuê.
        /// </summary>
        public ContractDetail GetContractById(int contractId)
        {
            const string query = @"
SELECT
    hd.id,
    hd.soHopDong,
    hd.ngayBatDau,
    hd.ngayKetThuc,
    hd.tienCoc,
    hd.ghiChu,
    hd.trangThai,
    hd.idPhong,
    hd.idNguoiDaiDien,
    ISNULL(nt.hoTen, '') AS tenantName,
    ISNULL(nt.soCCCD, '') AS tenantCCCD,
    ISNULL(p.maPhong, '') AS roomCode,
    ISNULL(p.giaThue, 0) AS roomRent,
    ISNULL(c.tenNha, '') AS houseName,
    ISNULL(c.maNha, '') AS houseCode
FROM hopdong AS hd
LEFT JOIN nguoithue AS nt ON nt.id = hd.idNguoiDaiDien
LEFT JOIN phong AS p ON p.id = hd.idPhong
LEFT JOIN cannha AS c ON c.id = p.idCanNha
WHERE hd.id = @Id";

            SqlParameter[] parameters = { new SqlParameter("@Id", contractId) };
            DataTable table = DatabaseConnection.Instance.ExecuteQuery(query, parameters);

            if (table.Rows.Count == 0)
            {
                return null;
            }

            DataRow row = table.Rows[0];
            return new ContractDetail
            {
                Id = row.Field<int>("id"),
                ContractCode = row.Field<string>("soHopDong") ?? string.Empty,
                StartDate = row.Field<DateTime>("ngayBatDau"),
                EndDate = row.Field<DateTime>("ngayKetThuc"),
                Deposit = row.Field<decimal>("tienCoc"),
                Notes = row.Field<string>("ghiChu") ?? string.Empty,
                Status = row.Field<string>("trangThai") ?? string.Empty,
                RoomId = row.Field<int>("idPhong"),
                TenantId = row.Field<int>("idNguoiDaiDien"),
                TenantName = row.Field<string>("tenantName") ?? string.Empty,
                TenantCCCD = row.Field<string>("tenantCCCD") ?? string.Empty,
                RoomCode = row.Field<string>("roomCode") ?? string.Empty,
                RoomRent = row.Field<decimal>("roomRent"),
                HouseName = row.Field<string>("houseName") ?? string.Empty,
                HouseCode = row.Field<string>("houseCode") ?? string.Empty
            };
        }

        /// <summary>
        /// Cập nhật thông tin hợp đồng.
        /// </summary>
        public bool UpdateContract(int contractId, DateTime startDate, DateTime endDate, decimal deposit, string notes, int? roomId = null)
        {
            string query = @"
UPDATE hopdong
SET ngayBatDau = @StartDate,
    ngayKetThuc = @EndDate,
    tienCoc = @Deposit,
    ghiChu = @Notes,
    ngayCapNhat = GETDATE";

            if (roomId.HasValue)
            {
                query += ",\n    idPhong = @RoomId";
            }

            query += "\nWHERE id = @Id";

            List<SqlParameter> parameters = new List<SqlParameter>
            {
                new SqlParameter("@StartDate", startDate),
                new SqlParameter("@EndDate", endDate),
                new SqlParameter("@Deposit", deposit),
                new SqlParameter("@Notes", string.IsNullOrWhiteSpace(notes) ? (object)DBNull.Value : notes),
                new SqlParameter("@Id", contractId)
            };

            if (roomId.HasValue)
            {
                parameters.Add(new SqlParameter("@RoomId", roomId.Value));
            }

            int affected = DatabaseConnection.Instance.ExecuteNonQuery(query, parameters.ToArray());
            return affected > 0;
        }

        /// <summary>
        /// Chi tiết hợp đồng để hiển thị và chỉnh sửa.
        /// </summary>
        public sealed class ContractDetail
        {
            public int Id { get; set; }
            public string ContractCode { get; set; }
            public DateTime StartDate { get; set; }
            public DateTime EndDate { get; set; }
            public decimal Deposit { get; set; }
            public string Notes { get; set; }
            public string Status { get; set; }
            public int RoomId { get; set; }
            public int TenantId { get; set; }
            public string TenantName { get; set; }
            public string TenantCCCD { get; set; }
            public string RoomCode { get; set; }
            public decimal RoomRent { get; set; }
            public string HouseName { get; set; }
            public string HouseCode { get; set; }
        }
    }
}
