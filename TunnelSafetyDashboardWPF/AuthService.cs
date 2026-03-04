using System;
using System.Globalization;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace TunnelSafetyDashboardWPF
{
    internal class AuthService
    {


        private readonly HttpClient _http = new();
        private string _currentToken = "";
        private DateTime _expiresAt = DateTime.MinValue;

        // ── your real refresh token key ──
        private const string RefreshTokenKey = "knrailway";

        // the exact URL for getting a new dq_access_token
        private static readonly string AuthUrl =
            "https://push.safetv.kr/auth/knrailway/"
          + $"?refresh_token_key={RefreshTokenKey}";

        public async Task<string> GetAccessTokenAsync()
        {
            // reuse if still fresh
            if (!string.IsNullOrEmpty(_currentToken) && DateTime.Now < _expiresAt)
                return _currentToken;

            using var resp = await _http.GetAsync(AuthUrl);
            resp.EnsureSuccessStatusCode();

            using var doc = await JsonDocument.ParseAsync(await resp.Content.ReadAsStreamAsync());
            var root = doc.RootElement;

            _currentToken = root.GetProperty("dq_access_token").GetString()!;

            // get the raw timestamp (might be empty or invalid)
            string timeStr = root.GetProperty("dq_access_token_time").GetString() ?? "";

            // parse it safely — if blank or malformed, fall back to now
            if (!DateTime.TryParseExact(
                    timeStr,
                    "yyyy-MM-dd HH:mm:ss",
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out var issued))
            {
                issued = DateTime.Now;
            }

            // token is valid for 1 hour; expire 1 minute early
            _expiresAt = issued.AddHours(1).AddMinutes(-1);

            return _currentToken;
        }

    }
}
