using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace QLTN.Models
{
    /// <summary>
    /// Model cho bảng Payments
    /// </summary>
    public class Payment
    {
        public int Id { get; set; }
        public string RoomId { get; set; }
        public string Month { get; set; } // Format: yyyy-MM
        public int Amount { get; set; }
        public string Note { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }

    /// <summary>
    /// Model cho bảng PaymentQrHistory
    /// </summary>
    public class PaymentQrHistory
    {
        public int Id { get; set; }
        public string RoomId { get; set; }
        public string Month { get; set; }
        public int Amount { get; set; }
        public string BankId { get; set; }
        public string AccountNo { get; set; }
        public string AccountName { get; set; }
        public string Template { get; set; }
        public string Message { get; set; }
        public string QrUrl { get; set; }
        public string SavedPath { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    /// <summary>
    /// Model cho thông tin ngân hàng (hỗ trợ cả API v1 và v2)
    /// </summary>
    public class BankInfo
    {
        // Properties từ API v2
        [Newtonsoft.Json.JsonProperty("id")]
        public int? Id { get; set; }
        
        [Newtonsoft.Json.JsonProperty("name")]
        public string Name { get; set; }
        
        [Newtonsoft.Json.JsonProperty("code")]
        public string Code { get; set; }
        
        [Newtonsoft.Json.JsonProperty("bin")]
        public string Bin { get; set; }
        
        [Newtonsoft.Json.JsonProperty("shortName")]
        public string ShortName { get; set; }
        
        [Newtonsoft.Json.JsonProperty("short_name")]
        public string ShortNameAlt { get; set; }
        
        [Newtonsoft.Json.JsonProperty("logo")]
        public string Logo { get; set; }
        
        [Newtonsoft.Json.JsonProperty("transferSupported")]
        public int? TransferSupported { get; set; }
        
        [Newtonsoft.Json.JsonProperty("lookupSupported")]
        public int? LookupSupported { get; set; }
        
        [Newtonsoft.Json.JsonProperty("support")]
        public int? Support { get; set; }
        
        [Newtonsoft.Json.JsonProperty("isTransfer")]
        public int? IsTransfer { get; set; }
        
        [Newtonsoft.Json.JsonProperty("swift_code")]
        public string SwiftCode { get; set; }

        // Properties tương thích với code cũ
        public string DisplayName 
        { 
            get => ShortName ?? ShortNameAlt ?? Name ?? BankName ?? string.Empty;
            set => ShortName = value;
        }
        
        public bool SupportsTransfer 
        { 
            get => (TransferSupported ?? IsTransfer ?? 0) == 1;
            set 
            {
                TransferSupported = value ? 1 : 0;
                IsTransfer = value ? 1 : 0;
            }
        }
        
        public string BankId 
        { 
            get => Bin ?? Code ?? string.Empty;
            set => Bin = value;
        }
        
        public string BankName 
        { 
            get => Name ?? DisplayName ?? string.Empty;
            set => Name = value;
        }
    }

    /// <summary>
    /// Model cho cấu hình VietQR
    /// </summary>
    public class VietQRConfig
    {
        public string BaseUrl { get; set; }
        public string ApiKeyHeader { get; set; }
        public string ApiKey { get; set; }
        public string AcqId { get; set; }
        public string BankCode { get; set; }
        public string BankName { get; set; }
        public string AccountNo { get; set; }
        public string AccountName { get; set; }
        public string Template { get; set; }
        public string MessagePattern { get; set; }
    }

    /// <summary>
    /// Model cho PaymentInfo (compatibility với code cũ)
    /// </summary>
    public class PaymentInfo
    {
        public string ContractId { get; set; }
        public string TenantName { get; set; }
        public string Period { get; set; }
        public int Amount { get; set; }
        public DateTime DueDate { get; set; }
        public string OrderId { get; set; }
        public PaymentStatus Status { get; set; }
        public string QrCodeUrl { get; set; }
        public string PaymentLink { get; set; }
        public DateTime? PaidAt { get; set; }
        public string RoomId { get; set; }
        public string Month { get; set; }
        public string Description { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    /// <summary>
    /// Model cho VietQRRequest (compatibility với code cũ)
    /// </summary>
    public class VietQRRequest
    {
        public string AcqId { get; set; }
        public string AddInfo { get; set; }
        public long Amount { get; set; }
        public string Format { get; set; }
        public string BankId { get; set; }
        public string AccountNo { get; set; }
        public string AccountName { get; set; }
        public string Template { get; set; }
        public string Description { get; set; }
    }

    /// <summary>
    /// Model cho VietQRResponse (compatibility với code cũ)
    /// </summary>
    public class VietQRResponse
    {
        public string Code { get; set; }
        public string Desc { get; set; }
        public VietQRData Data { get; set; }
        public bool Success { get; set; }
        public string Message { get; set; }
        public string QrUrl { get; set; }
        public string PaymentId { get; set; }
    }

    /// <summary>
    /// Model cho VietQRData
    /// </summary>
    public class VietQRData
    {
        public string QrCodeUrl { get; set; }
        public string PaymentLink { get; set; }
        public string OrderId { get; set; }
    }

    /// <summary>
    /// Model cho BankResponse (compatibility với code cũ)
    /// </summary>
    public class BankResponse
    {
        public string Code { get; set; }
        public string Desc { get; set; }
        public List<BankInfo> Data { get; set; }
        public bool Success { get; set; }
        public string Message { get; set; }
        public List<BankInfo> Banks { get; set; }
    }

    /// <summary>
    /// Model cho PaymentStatusResponse (compatibility với code cũ)
    /// </summary>
    public class PaymentStatusResponse
    {
        public string Code { get; set; }
        public string Desc { get; set; }
        public PaymentStatusData Data { get; set; }
        public bool Success { get; set; }
        public string Message { get; set; }
        public PaymentStatus Status { get; set; }
        public PaymentInfo PaymentInfo { get; set; }
    }

    /// <summary>
    /// Model cho PaymentStatusData
    /// </summary>
    public class PaymentStatusData
    {
        public PaymentStatus Status { get; set; }
        public DateTime? PaidAt { get; set; }
        public string OrderId { get; set; }
    }

    /// <summary>
    /// Model cho PaymentLinkResponse (compatibility với code cũ)
    /// </summary>
    public class PaymentLinkResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public string PaymentLink { get; set; }
        public string QrUrl { get; set; }
    }

    /// <summary>
    /// Enum cho PaymentStatus (compatibility với code cũ)
    /// </summary>
    public enum PaymentStatus
    {
        Pending,
        Processing,
        Completed,
        Failed,
        Cancelled,
        Expired
    }
}