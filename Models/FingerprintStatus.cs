namespace QLTN.Models
{
    /// <summary>
    /// Các trạng thái vân tay được hỗ trợ giữa WinForms, Google Form và Apps Script.
    /// </summary>
    public enum FingerprintStatus
    {
        NotSet,
        Invited,
        Enrolled,
        Conflict
    }
}

