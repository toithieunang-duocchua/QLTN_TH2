using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using QLTN.Database;
using QLTN.Models;

namespace QLTN.Services
{
    /// <summary>
    /// Tập trung logic nghiệp vụ cho trang tài khoản (tổng hợp hồ sơ, bảo mật, nhật ký).
    /// </summary>
    public sealed class AccountService
    {
        private readonly UserService userService = new UserService();

        public AccountProfile GetProfile(int userId)
        {
            User user = userService.GetUserById(userId)
                         ?? throw new InvalidOperationException("Không tìm thấy người dùng.");

            AccountPreference preference = new AccountPreference
            {
                PreferredLanguage = string.IsNullOrWhiteSpace(user.PreferredLanguage) ? "vi" : user.PreferredLanguage,
                PreferredTheme = string.IsNullOrWhiteSpace(user.PreferredTheme) ? "light" : user.PreferredTheme,
                NotifyEmail = user.NotifyEmail,
                NotifySms = user.NotifySms,
                NotifyApp = user.NotifyApp,
                TwoFactorEnabled = user.TwoFactorEnabled
            };

            AccountSecurityStatus security = BuildSecurityStatus(user);

            int managedContracts = ExecuteScalar(
                "SELECT COUNT(*) FROM hopdong WHERE idNguoiDaiDien = @UserId",
                new SqlParameter("@UserId", userId));

            int pendingNotices = ExecuteScalar(
                "SELECT COUNT(*) FROM thongbaophi WHERE ISNULL(trangThaiThanhToan, N'') <> N'Da thanh toan'",
                Array.Empty<SqlParameter>());

            return new AccountProfile(user, preference, security, managedContracts, pendingNotices);
        }

        public void UpdatePreferences(int userId, AccountPreference preference)
        {
            if (preference == null)
            {
                throw new ArgumentNullException(nameof(preference));
            }

            const string query = @"
UPDATE nguoidung
SET preferredLanguage = @Lang,
    preferredTheme = @Theme,
    notifyEmail = @NotifyEmail,
    notifySms = @NotifySms,
    notifyApp = @NotifyApp,
    isTwoFactorEnabled = @TwoFactor,
    ngayCapNhat = GETDATE()
WHERE id = @Id";

            SqlParameter[] parameters =
            {
                new SqlParameter("@Lang", (object)preference.PreferredLanguage ?? "vi"),
                new SqlParameter("@Theme", (object)preference.PreferredTheme ?? "light"),
                new SqlParameter("@NotifyEmail", preference.NotifyEmail),
                new SqlParameter("@NotifySms", preference.NotifySms),
                new SqlParameter("@NotifyApp", preference.NotifyApp),
                new SqlParameter("@TwoFactor", preference.TwoFactorEnabled),
                new SqlParameter("@Id", userId)
            };

            DatabaseConnection.Instance.ExecuteNonQuery(query, parameters);
        }

        public IReadOnlyList<AccountActivityLog> GetActivityLogs(
            int? userId,
            DateTime? from,
            DateTime? to,
            string keyword,
            int limit = 250)
        {
            const string query = @"
SELECT TOP (@Limit) ISNULL(thoiGian, GETDATE()) AS thoiGian,
       hoatDong,
       bangTacDong,
       chiTiet,
       ISNULL(ipThucHien, '') AS ipThucHien
FROM loghoatdong
WHERE (@UserId IS NULL OR idNguoiDung = @UserId)
  AND (@FromDate IS NULL OR thoiGian >= @FromDate)
  AND (@ToDate IS NULL OR thoiGian <= @ToDate)
  AND (@Keyword = '' OR hoatDong LIKE @KeywordLike OR chiTiet LIKE @KeywordLike)
ORDER BY thoiGian DESC";

            SqlParameter[] parameters =
            {
                new SqlParameter("@Limit", limit),
                new SqlParameter("@UserId", userId.HasValue ? (object)userId.Value : DBNull.Value),
                new SqlParameter("@FromDate", from.HasValue ? (object)from.Value : DBNull.Value),
                new SqlParameter("@ToDate", to.HasValue ? (object)to.Value : DBNull.Value),
                new SqlParameter("@Keyword", string.IsNullOrWhiteSpace(keyword) ? string.Empty : keyword),
                new SqlParameter("@KeywordLike", string.IsNullOrWhiteSpace(keyword) ? string.Empty : $"%{keyword}%")
            };

            DataTable table = DatabaseConnection.Instance.ExecuteQuery(query, parameters);
            List<AccountActivityLog> logs = new List<AccountActivityLog>(table.Rows.Count);
            foreach (DataRow row in table.Rows)
            {
                logs.Add(new AccountActivityLog
                {
                    Timestamp = row.Field<DateTime?>("thoiGian") ?? DateTime.Now,
                    Activity = row.Field<string>("hoatDong") ?? "Hoạt động chưa rõ",
                    Module = row.Field<string>("bangTacDong") ?? "-",
                    Detail = row.Field<string>("chiTiet") ?? string.Empty,
                    IpAddress = row.Field<string>("ipThucHien") ?? "-"
                });
            }

            return logs;
        }

        private AccountSecurityStatus BuildSecurityStatus(User user)
        {
            int failedIn24h = ExecuteScalar(
                @"SELECT COUNT(*) FROM loghoatdong 
                  WHERE idNguoiDung = @UserId AND hoatDong LIKE N'%Dang nhap that bai%' 
                    AND thoiGian >= DATEADD(HOUR, -24, GETDATE())",
                new SqlParameter("@UserId", user.Id));

            return new AccountSecurityStatus(user.TwoFactorEnabled, user.UpdatedDate, user.LastLoginDate, failedIn24h);
        }

        private int ExecuteScalar(string query, params SqlParameter[] parameters)
        {
            object result = DatabaseConnection.Instance.ExecuteScalar(query, parameters);
            return Convert.ToInt32(result ?? 0);
        }
    }
}
