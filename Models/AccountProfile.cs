using System;
using System.Collections.Generic;

namespace QLTN.Models
{
    public sealed class AccountProfile
    {
        public AccountProfile(User user, AccountPreference preference, AccountSecurityStatus security, int managedContracts, int pendingNotices)
        {
            User = user ?? throw new ArgumentNullException(nameof(user));
            Preference = preference ?? new AccountPreference();
            Security = security ?? new AccountSecurityStatus(false, null, null, 0);
            ManagedContractCount = managedContracts;
            PendingNotificationCount = pendingNotices;
        }

        public User User { get; }
        public AccountPreference Preference { get; }
        public AccountSecurityStatus Security { get; }
        public int ManagedContractCount { get; }
        public int PendingNotificationCount { get; }
    }

    public sealed class AccountPreference
    {
        public string PreferredLanguage { get; set; } = "vi";
        public string PreferredTheme { get; set; } = "light";
        public bool NotifyEmail { get; set; } = true;
        public bool NotifySms { get; set; }
        public bool NotifyApp { get; set; } = true;
        public bool TwoFactorEnabled { get; set; }
    }

    public sealed class AccountSecurityStatus
    {
        public AccountSecurityStatus(bool twoFactorEnabled, DateTime? passwordUpdatedAt, DateTime? lastLogin, int failedLogin24h)
        {
            TwoFactorEnabled = twoFactorEnabled;
            PasswordUpdatedAt = passwordUpdatedAt;
            LastLoginAt = lastLogin;
            FailedLogin24h = failedLogin24h;

            Score = CalculateScore();
            HasAllEssentialRequirements = TwoFactorEnabled && PasswordUpdatedAt.HasValue && PasswordUpdatedAt.Value >= DateTime.Now.AddMonths(-6) && FailedLogin24h == 0;
            Recommendations = BuildRecommendations().AsReadOnly();
        }

        public bool TwoFactorEnabled { get; }
        public DateTime? PasswordUpdatedAt { get; }
        public DateTime? LastLoginAt { get; }
        public int FailedLogin24h { get; }
        public int Score { get; }
        public bool HasAllEssentialRequirements { get; }
        public string StateLabel => Score >= 80 ? "Tot" : Score >= 50 ? "Trung binh" : "Nguy co";
        public IReadOnlyList<string> Recommendations { get; }

        private int CalculateScore()
        {
            int score = 50;
            if (TwoFactorEnabled) score += 25;
            if (PasswordUpdatedAt.HasValue && PasswordUpdatedAt.Value >= DateTime.Now.AddMonths(-6)) score += 15;
            if (FailedLogin24h == 0) score += 10;
            if (FailedLogin24h > 3) score -= 10;
            return Math.Max(0, Math.Min(100, score));
        }

        private List<string> BuildRecommendations()
        {
            List<string> tips = new List<string>();
            if (!TwoFactorEnabled) tips.Add("Bat xac thuc 2 lop de bao ve tai khoan.");
            if (!PasswordUpdatedAt.HasValue || PasswordUpdatedAt.Value < DateTime.Now.AddMonths(-6)) tips.Add("Doi mat khau dinh ky (6 thang/l?n).");
            if (FailedLogin24h > 0) tips.Add("Kiem tra lich su dang nhap vi co dau hieu dang nhap that bai.");
            if (tips.Count == 0) tips.Add("Tai khoan dang an toan. Tiep tuc duy tri thoi quen tot!");
            return tips;
        }
    }

    public sealed class AccountActivityLog
    {
        public DateTime Timestamp { get; set; }
        public string Activity { get; set; } = string.Empty;
        public string Module { get; set; } = string.Empty;
        public string Detail { get; set; } = string.Empty;
        public string IpAddress { get; set; } = string.Empty;
    }
}
