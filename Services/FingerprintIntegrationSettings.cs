using System;
using System.Configuration;

namespace QLTN.Services
{
    public sealed class FingerprintIntegrationSettings
    {
        private const string DefaultHouse = "Plumeria";

        public string AppsScriptInviteUrl { get; }
        public string GoogleFormPublicUrl { get; }
        public string HouseName { get; }
        public string N8nWebhookUrl { get; }

        public FingerprintIntegrationSettings()
        {
            AppsScriptInviteUrl = Read("GOOGLE_APPS_SCRIPT_INVITE_URL");
            GoogleFormPublicUrl = Read("GOOGLE_FORM_PUBLIC_URL");
            N8nWebhookUrl = Read("N8N_WEBHOOK_URL");

            string configuredHouse = Read("HOUSE_NAME");
            HouseName = string.IsNullOrWhiteSpace(configuredHouse) ? DefaultHouse : configuredHouse;
        }

        private static string Read(string key)
        {
            return ConfigurationManager.AppSettings[key] ?? string.Empty;
        }

        public void EnsureInviteUrl()
        {
            if (string.IsNullOrWhiteSpace(AppsScriptInviteUrl))
            {
                throw new InvalidOperationException("GOOGLE_APPS_SCRIPT_INVITE_URL chưa được cấu hình trong App.config.");
            }
        }
    }
}
