using System;
using System.Data.SqlClient;
using QLTN.Database;
using QLTN.Models;

namespace QLTN.Services
{
    /// <summary>
    /// Service để quản lý cấu hình VietQR trong database
    /// </summary>
    public static class VietQRConfigService
    {
        /// <summary>
        /// Lưu hoặc cập nhật cấu hình VietQR vào database
        /// </summary>
        public static void SaveVietQRConfig(VietQRConfig config)
        {
            if (config == null)
            {
                throw new ArgumentNullException(nameof(config));
            }

            try
            {
                using (SqlConnection connection = DatabaseConnection.Instance.GetConnection())
                {
                    connection.Open();

                    // Sử dụng stored procedure hoặc direct SQL
                    SaveConfigValue(connection, "VietQR_BaseUrl", config.BaseUrl);
                    SaveConfigValue(connection, "VietQR_ApiKeyHeader", config.ApiKeyHeader);
                    SaveConfigValue(connection, "VietQR_ApiKey", config.ApiKey);
                    SaveConfigValue(connection, "VietQR_AcqId", config.AcqId);
                    SaveConfigValue(connection, "VietQR_BankCode", config.BankCode);
                    SaveConfigValue(connection, "VietQR_BankName", config.BankName);
                    SaveConfigValue(connection, "VietQR_AccountNo", config.AccountNo);
                    SaveConfigValue(connection, "VietQR_AccountName", config.AccountName);
                    SaveConfigValue(connection, "VietQR_Template", config.Template);
                    SaveConfigValue(connection, "VietQR_MessagePattern", config.MessagePattern);
                }
            }
            catch (Exception ex)
            {
                AuditLogger.LogError($"Lỗi khi lưu cấu hình VietQR: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// Lưu hoặc cập nhật một giá trị cấu hình
        /// </summary>
        private static void SaveConfigValue(SqlConnection connection, string configKey, string configValue)
        {
            if (string.IsNullOrWhiteSpace(configKey))
            {
                return;
            }

            // Sử dụng stored procedure nếu có, nếu không thì dùng direct SQL
            try
            {
                using (SqlCommand command = new SqlCommand("sp_UpdateVietQRConfig", connection))
                {
                    command.CommandType = System.Data.CommandType.StoredProcedure;
                    command.Parameters.AddWithValue("@ConfigKey", configKey);
                    command.Parameters.AddWithValue("@ConfigValue", configValue ?? string.Empty);
                    command.ExecuteNonQuery();
                }
            }
            catch
            {
                // Fallback to direct SQL nếu stored procedure không tồn tại
                const string sql = @"
                    IF EXISTS (SELECT 1 FROM VietQRConfig WHERE ConfigKey = @ConfigKey AND IsActive = 1)
                    BEGIN
                        UPDATE VietQRConfig 
                        SET ConfigValue = @ConfigValue,
                            UpdatedAt = GETDATE()
                        WHERE ConfigKey = @ConfigKey AND IsActive = 1;
                    END
                    ELSE
                    BEGIN
                        INSERT INTO VietQRConfig (ConfigKey, ConfigValue, IsActive, CreatedAt, UpdatedAt)
                        VALUES (@ConfigKey, @ConfigValue, 1, GETDATE(), GETDATE());
                    END";

                using (SqlCommand command = new SqlCommand(sql, connection))
                {
                    command.Parameters.AddWithValue("@ConfigKey", configKey);
                    command.Parameters.AddWithValue("@ConfigValue", configValue ?? string.Empty);
                    command.ExecuteNonQuery();
                }
            }
        }

        /// <summary>
        /// Cập nhật thông tin tài khoản ngân hàng
        /// </summary>
        public static void UpdateAccountInfo(string accountName, string accountNo, string bankCode = null, string bankName = null, string acqId = null)
        {
            if (string.IsNullOrWhiteSpace(accountName))
            {
                throw new ArgumentException("Tên tài khoản không được để trống.", nameof(accountName));
            }

            if (string.IsNullOrWhiteSpace(accountNo))
            {
                throw new ArgumentException("Số tài khoản không được để trống.", nameof(accountNo));
            }

            try
            {
                using (SqlConnection connection = DatabaseConnection.Instance.GetConnection())
                {
                    connection.Open();

                    SaveConfigValue(connection, "VietQR_AccountName", accountName);
                    SaveConfigValue(connection, "VietQR_AccountNo", accountNo);

                    if (!string.IsNullOrWhiteSpace(bankCode))
                    {
                        SaveConfigValue(connection, "VietQR_BankCode", bankCode);
                    }

                    if (!string.IsNullOrWhiteSpace(bankName))
                    {
                        SaveConfigValue(connection, "VietQR_BankName", bankName);
                    }

                    if (!string.IsNullOrWhiteSpace(acqId))
                    {
                        SaveConfigValue(connection, "VietQR_AcqId", acqId);
                    }
                }

                AuditLogger.LogInfo($"Đã cập nhật thông tin tài khoản VietQR: {accountName} - {accountNo}");
            }
            catch (Exception ex)
            {
                AuditLogger.LogError($"Lỗi khi cập nhật thông tin tài khoản VietQR: {ex.Message}");
                throw;
            }
        }
    }
}

