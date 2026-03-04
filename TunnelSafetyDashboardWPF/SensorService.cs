// File: SensorService.cs
using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;

namespace TunnelSafetyDashboardWPF
{
    internal class SensorService
    {
        private readonly HttpClient _http = new();
        private readonly AuthService _auth;

        private const int CompanyCode = 85;
        private const int ShopId = 2030;

        // DB connection for reading dbo.vw_GasLatest
        private readonly string _connStr;

        public SensorService(AuthService auth, string connStr)
        {
            _auth = auth;
            _connStr = connStr;
        }

        // ────────────────────── HTTP METHODS (kept for other uses) ──────────────────────
        /// <summary>
        /// Fetches the latest reading value for a single sensorType (e.g. O₂=81) via HTTP.
        /// </summary>
        public async Task<string> GetSensorValueAsync(int sensorType)
        {
            string token = await _auth.GetAccessTokenAsync();
            string baseUrl = "https://iot.safetv.kr/safetv/iot_ed/sensor/api_sensor_list.jsp";
            string uri = $"{baseUrl}"
                         + $"?company_code={CompanyCode}"
                         + $"&shop_id={ShopId}"
                         + $"&sensor_type={sensorType}"
                         + $"&access_token={Uri.EscapeDataString(token)}";

            Debug.WriteLine($"Calling → {uri}");

            using var resp = await _http.GetAsync(uri);
            resp.EnsureSuccessStatusCode();

            using var doc = await JsonDocument.ParseAsync(await resp.Content.ReadAsStreamAsync());
            var arr = doc.RootElement.GetProperty("searchResult").EnumerateArray();

            return arr.Any()
                 ? arr.First().GetProperty("value").GetString()!
                 : "0";
        }

        /// <summary>
        /// Fetches the full list of sensors for a given sensorType via HTTP.
        /// </summary>
        public async Task<List<SensorDto>> GetSensorListAsync(int sensorType)
        {
            string token = await _auth.GetAccessTokenAsync();
            string baseUrl = "https://iot.safetv.kr/safetv/iot_ed/sensor/api_sensor_list.jsp";
            string uri = $"{baseUrl}"
                         + $"?company_code={CompanyCode}"
                         + $"&shop_id={ShopId}"
                         + $"&sensor_type={sensorType}"
                         + $"&access_token={Uri.EscapeDataString(token)}";

            Debug.WriteLine($"Calling → {uri}");

            using var resp = await _http.GetAsync(uri);
            resp.EnsureSuccessStatusCode();

            using var doc = await JsonDocument.ParseAsync(await resp.Content.ReadAsStreamAsync());
            var arr = doc.RootElement.GetProperty("searchResult").EnumerateArray();

            var list = new List<SensorDto>();
            foreach (var el in arr)
            {
                list.Add(new SensorDto
                {
                    SensorCode = el.GetProperty("sensor_code").GetString() ?? "",
                    SensorName = el.GetProperty("sensor_name").GetString() ?? "",
                    State = el.GetProperty("state").GetString() ?? "",
                    Value = el.GetProperty("value").GetString() ?? "",
                });
            }

            return list;
        }

        // ────────────────────── DB METHODS (used for the dashboard) ──────────────────────
        /// <summary>
        /// Reads dbo.vw_GasLatest for the specified sensor codes and returns a map: SensorCode -> GasRow.
        /// </summary>
        public async Task<Dictionary<int, GasRow>> GetLatestBySensorCodesAsync(IEnumerable<int> sensorCodes)
        {
            var codes = sensorCodes?.Distinct().ToArray() ?? Array.Empty<int>();
            var result = new Dictionary<int, GasRow>();

            if (codes.Length == 0) return result;

            // Build a parameterized IN clause: SensorCode IN (@c0,@c1,...)
            var paramNames = new List<string>();
            for (int i = 0; i < codes.Length; i++) paramNames.Add($"@c{i}");

            string sql = $@"
SELECT SensorType, SensorName, SensorCode, State, ValueNumeric, ValueRaw, FetchedAtUtc
FROM dbo.vw_GasLatest
WHERE SensorCode IN ({string.Join(",", paramNames)});
";

            using var conn = new SqlConnection(_connStr);
            await conn.OpenAsync();

            using var cmd = new SqlCommand(sql, conn) { CommandType = CommandType.Text };
            for (int i = 0; i < codes.Length; i++)
                cmd.Parameters.AddWithValue(paramNames[i], codes[i]);

            using var rdr = await cmd.ExecuteReaderAsync();
            while (await rdr.ReadAsync())
            {
                var row = new GasRow
                {
                    SensorType = rdr.GetInt32(0),
                    SensorName = rdr.IsDBNull(1) ? "" : rdr.GetString(1),
                    SensorCode = rdr.GetInt32(2),
                    State = rdr.IsDBNull(3) ? "" : rdr.GetString(3),
                    ValueNumeric = rdr.IsDBNull(4) ? (decimal?)null : rdr.GetDecimal(4),
                    ValueRaw = rdr.IsDBNull(5) ? null : rdr.GetString(5),
                    FetchedAtUtc = rdr.GetDateTime(6)
                };

                result[row.SensorCode] = row;
            }

            return result;
        }
    }

    /// <summary>
    /// DTO for HTTP list items
    /// </summary>
    internal class SensorDto
    {
        public required string SensorCode { get; set; }
        public required string SensorName { get; set; }
        public required string State { get; set; }
        public required string Value { get; set; }
    }

    /// <summary>
    /// Row shape returned by dbo.vw_GasLatest
    /// </summary>
    public sealed class GasRow
    {
        public int SensorType { get; set; }           // 81/82/83/84
        public string SensorName { get; set; } = "";
        public int SensorCode { get; set; }           // e.g., 82409
        public string State { get; set; } = "";       // "좋음", "OFF", ...
        public decimal? ValueNumeric { get; set; }    // parsed numeric (preferred)
        public string? ValueRaw { get; set; }         // original text if any
        public DateTime FetchedAtUtc { get; set; }
    }
}
