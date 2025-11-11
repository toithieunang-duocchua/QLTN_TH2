using Newtonsoft.Json;

namespace QLTN.Models
{
    /// <summary>
    /// Payload gửi sang Apps Script web app khi bấm Gửi form.
    /// </summary>
    public sealed class FingerprintInviteRequest
    {
        [JsonProperty("house")]
        public string House { get; set; } = "Plumeria";

        [JsonProperty("room")]
        public string Room { get; set; } = string.Empty;

        [JsonProperty("fullName")]
        public string FullName { get; set; } = string.Empty;

        [JsonProperty("email")]
        public string Email { get; set; } = string.Empty;

        [JsonProperty("phone")]
        public string Phone { get; set; } = string.Empty;

        [JsonProperty("regCode")]
        public string RegistrationCode { get; set; } = string.Empty;
    }

    public sealed class FingerprintInviteResult
    {
        [JsonProperty("ok")]
        public bool Ok { get; set; }

        [JsonProperty("prefillUrl")]
        public string PrefillUrl { get; set; } = string.Empty;

        [JsonProperty("error")]
        public string Error { get; set; } = string.Empty;
    }
}

