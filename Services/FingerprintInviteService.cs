using System;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using QLTN.Models;

namespace QLTN.Services
{
    public sealed class FingerprintInviteService : IDisposable
    {
        private readonly HttpClient httpClient;
        private readonly FingerprintIntegrationSettings settings;

        public FingerprintInviteService(FingerprintIntegrationSettings settings)
        {
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            httpClient = new HttpClient();
        }

        public async Task<FingerprintInviteResult> SendInviteAsync(
            FingerprintInviteRequest request,
            CancellationToken cancellationToken = default)
        {
            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }

            settings.EnsureInviteUrl();

            string json = JsonConvert.SerializeObject(request);
            using var content = new StringContent(json, Encoding.UTF8, "application/json");

            HttpResponseMessage response = await httpClient.PostAsync(
                settings.AppsScriptInviteUrl,
                content,
                cancellationToken);

            string body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);

            if (!response.IsSuccessStatusCode)
            {
                throw new InvalidOperationException($"Apps Script trả về {(int)response.StatusCode}: {body}");
            }

            FingerprintInviteResult result = JsonConvert.DeserializeObject<FingerprintInviteResult>(body)
                ?? new FingerprintInviteResult { Ok = false, Error = "Invalid response" };

            if (!result.Ok)
            {
                throw new InvalidOperationException(result.Error ?? "Apps Script trả về ok=false.");
            }

            return result;
        }

        public void Dispose()
        {
            httpClient?.Dispose();
        }
    }
}
