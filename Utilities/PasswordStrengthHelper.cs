using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text.RegularExpressions;

namespace QLTN.Utilities
{
    public static class PasswordStrengthHelper
    {
        private static readonly Regex LowerRegex = new Regex("[a-z]", RegexOptions.Compiled);
        private static readonly Regex UpperRegex = new Regex("[A-Z]", RegexOptions.Compiled);
        private static readonly Regex DigitRegex = new Regex("[0-9]", RegexOptions.Compiled);
        private static readonly Regex SpecialRegex = new Regex("[!@#$%^&*()_+\\-=[\\]{};':\"\\|,.<>/?]", RegexOptions.Compiled);

        private static readonly Color WeakColor = Color.FromArgb(255, 107, 107);
        private static readonly Color MediumColor = Color.FromArgb(255, 211, 61);
        private static readonly Color StrongColor = Color.FromArgb(107, 207, 127);

        public static PasswordStrengthInfo Evaluate(string password)
        {
            if (string.IsNullOrWhiteSpace(password))
            {
                return PasswordStrengthInfo.Empty;
            }

            bool hasLower = LowerRegex.IsMatch(password);
            bool hasUpper = UpperRegex.IsMatch(password);
            bool hasDigit = DigitRegex.IsMatch(password);
            bool hasSpecial = SpecialRegex.IsMatch(password);
            bool hasLength8 = password.Length >= 8;
            bool hasLength12 = password.Length >= 12;

            List<string> missingEssentials = new List<string>();
            if (!hasLength8) missingEssentials.Add("ít nhất 8 ký tự");
            if (!hasLower) missingEssentials.Add("chữ thường");
            if (!hasUpper) missingEssentials.Add("chữ hoa");
            if (!hasDigit) missingEssentials.Add("chữ số");
            if (!hasSpecial) missingEssentials.Add("ký tự đặc biệt");

            List<string> improvements = new List<string>();
            if (missingEssentials.Count == 0 && !hasLength12)
            {
                improvements.Add("độ dài ≥ 12 ký tự");
            }

            int score = 0;
            if (hasLength8) score++;
            if (hasLength12) score++;
            if (hasLower && hasUpper) score++;
            if (hasDigit) score++;
            if (hasSpecial) score++;

            PasswordStrengthLevel level;
            string message;
            Color color;

            if (missingEssentials.Count > 0)
            {
                level = PasswordStrengthLevel.Weak;
                message = $"Mật khẩu yếu: cần bổ sung {FormatRequirementList(missingEssentials)}.";
                color = WeakColor;
            }
            else if (improvements.Count > 0)
            {
                level = PasswordStrengthLevel.Medium;
                message = $"Mật khẩu trung bình: hãy thêm {FormatRequirementList(improvements)} để đạt mức mạnh.";
                color = MediumColor;
            }
            else
            {
                level = PasswordStrengthLevel.Strong;
                message = "Mật khẩu mạnh: đáp ứng đầy đủ yêu cầu.";
                color = StrongColor;
            }

            return new PasswordStrengthInfo(
                level,
                message,
                color,
                score,
                missingEssentials.AsReadOnly(),
                improvements.AsReadOnly());
        }

        public static string FormatRequirementList(IReadOnlyList<string> items)
        {
            if (items == null || items.Count == 0)
            {
                return string.Empty;
            }

            if (items.Count == 1)
            {
                return items[0];
            }

            if (items.Count == 2)
            {
                return $"{items[0]} và {items[1]}";
            }

            string last = items[items.Count - 1];
            return string.Join(", ", items.Take(items.Count - 1)) + " và " + last;
        }
    }

    public enum PasswordStrengthLevel
    {
        Empty,
        Weak,
        Medium,
        Strong
    }

    public sealed class PasswordStrengthInfo
    {
        internal PasswordStrengthInfo(
            PasswordStrengthLevel level,
            string message,
            Color color,
            int score,
            IReadOnlyList<string> missingEssentials,
            IReadOnlyList<string> improvements)
        {
            Level = level;
            Message = message;
            Color = color;
            Score = score;
            MissingEssentialRequirements = missingEssentials ?? Array.Empty<string>();
            RecommendedImprovements = improvements ?? Array.Empty<string>();
        }

        public static PasswordStrengthInfo Empty { get; } = new PasswordStrengthInfo(
            PasswordStrengthLevel.Empty,
            string.Empty,
            Color.Empty,
            0,
            Array.Empty<string>(),
            Array.Empty<string>());

        public PasswordStrengthLevel Level { get; }
        public string Message { get; }
        public Color Color { get; }
        public int Score { get; }
        public IReadOnlyList<string> MissingEssentialRequirements { get; }
        public IReadOnlyList<string> RecommendedImprovements { get; }

        public bool IsEmpty => Level == PasswordStrengthLevel.Empty;
        public bool HasAllEssentialRequirements => MissingEssentialRequirements.Count == 0;
    }
}

