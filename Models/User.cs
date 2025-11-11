using System;

namespace QLTN.Models
{
    public class User
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Username { get; set; }
        public string Phone { get; set; }
        public string Email { get; set; }
        public string Password { get; set; }
        public string Gender { get; set; }
        public string Role { get; set; }
        public DateTime CreatedDate { get; set; }
        public DateTime? UpdatedDate { get; set; }
        public bool IsActive { get; set; }
        public DateTime? LastLoginDate { get; set; }
        public bool TwoFactorEnabled { get; set; }
        public string PreferredLanguage { get; set; }
        public string PreferredTheme { get; set; }
        public bool NotifyEmail { get; set; }
        public bool NotifySms { get; set; }
        public bool NotifyApp { get; set; }

        public User()
        {
            CreatedDate = DateTime.Now;
            IsActive = true;
            Role = "Admin";
            PreferredLanguage = "vi";
            PreferredTheme = "light";
            NotifyEmail = true;
            NotifyApp = true;
        }
    }
}
