using RaidLootManager.Models;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Windows.Media.TextFormatting;

namespace RaidLootManager.Service
{
    public static class WCLAuth
    {
        private static readonly HttpClient client = new HttpClient();
        private static string? _accessToken;
        private static DateTime _expiresAt;
        public static readonly Dictionary<string, JsonNode> _cache = new();

        public static async Task SetAccessToken(string clientId, string clientSecret)
        {
            if (!string.IsNullOrEmpty(_accessToken) && DateTime.UtcNow < _expiresAt)
            {
                client.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", _accessToken);
                return;
            }

            var auth = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{clientId}:{clientSecret}"));
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", auth);

            var form = new FormUrlEncodedContent(new[]
            {
                new KeyValuePair<string, string>("grant_type", "client_credentials")
            });

            var response = await client.PostAsync("https://www.warcraftlogs.com/oauth/token", form);
            string json = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
                throw new Exception($"WCL token request failed: {response.StatusCode}\n{json}");

            var doc = JsonDocument.Parse(json);
            _accessToken = doc.RootElement.GetProperty("access_token").GetString();

            int expiresIn = doc.RootElement.GetProperty("expires_in").GetInt32();
            _expiresAt = DateTime.UtcNow.AddSeconds(expiresIn - 60);

            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", _accessToken);
        }

        public static async Task<JsonNode> FetchReport(string reportId)
        {
            string query = $@"
                   query {{
                       reportData {{
                           report(code: ""{reportId}"") {{
                               title
                               startTime  
                               
                               fights {{
                                   id
                                   name
                                   startTime
                                   gameZone {{
                                     id
                                     name
                                   }}
                                   endTime
                                   kill
                               }}
                           }}
                       }}
                   }}";

            var json = await PostGraphQLAsync(query);
            return json["data"]?["reportData"]?["report"];
        }

        public static IEnumerable<JsonNode> GetKilledFights(JsonNode reportNode)
        {
            #pragma warning disable CS8619 
            return reportNode["fights"]?.AsArray()
                         .Where(f => f?["kill"]?.GetValue<bool>() == true)
                   ?? Enumerable.Empty<JsonNode>();
            #pragma warning restore CS8619 
        }

        public static async Task<JsonNode> FetchFightTables(string reportId, int fightId)
        {
            string query = $@"
                   query {{
                       reportData {{
                           report(code: ""{reportId}"") {{
                               damage: table(dataType: DamageDone, fightIDs:[{fightId}])                               
                               damagetaken: table(dataType: DamageTaken, fightIDs:[{fightId}])
                               healing: table(dataType: Healing, fightIDs:[{fightId}])
                               deaths: table(dataType: Deaths, fightIDs:[{fightId}])
                           }}
                       }}
                   }}";

            var json = await PostGraphQLAsync(query);
            return json["data"]?["reportData"]?["report"];
        }

        public static async Task<double> GetClassicDPSParseAverage(string characterName, string characterRealm)
        {
            var query = $@"
                query {{
                    characterData {{
                        character(
                            name: ""{characterName}"",                            
                            serverSlug: ""{characterRealm}"",                            
                            serverRegion: ""US""
                        ) {{
                            zoneRankings(metric: dps)
                        }}
                    }}
                }}";

            var root = await PostGraphQLAsync(query);

            var zoneRankingsNode = root?["data"]?["characterData"]?["character"]?["zoneRankings"];

            IEnumerable<JsonNode> zoneRankings = zoneRankingsNode switch
            {
                JsonArray arr => arr,
                JsonObject obj => new[] { obj },
                _ => Enumerable.Empty<JsonNode>()
            };

            var heroic25 = zoneRankings
                .Where(z => z?["difficulty"]?.GetValue<int>() == 4 && z?["size"]?.GetValue<int>() == 25);

            var best = heroic25
                .Select(z => z?["bestPerformanceAverage"]?.GetValue<double>() ?? 0)
                .DefaultIfEmpty(0)
                .Max();

            return best;
        }

        public static async Task<double> GetClassicHealingParseAverage(string characterName, string characterRealm)
        {
            var query = $@"
                query {{
                    characterData {{
                        character(
                            name: ""{characterName}"",                            
                            serverSlug: ""{characterRealm}"",                            
                            serverRegion: ""US""
                        ) {{
                            zoneRankings(metric: hps)
                        }}
                    }}
                }}";
            var root = await PostGraphQLAsync(query);

            var zoneRankingsNode = root?["data"]?["characterData"]?["character"]?["zoneRankings"];

            IEnumerable<JsonNode> zoneRankings = zoneRankingsNode switch
            {
                JsonArray arr => arr,
                JsonObject obj => new[] { obj },
                _ => Enumerable.Empty<JsonNode>()
            };

            var heroic25 = zoneRankings
                .Where(z => z?["difficulty"]?.GetValue<int>() == 4 && z?["size"]?.GetValue<int>() == 25);

            var best = heroic25
                .Select(z => z?["bestPerformanceAverage"]?.GetValue<double>() ?? 0)
                .DefaultIfEmpty(0)
                .Max();

            return best;
        }

        public static async Task<List<string>> GetPlayerAttendanceAsync(string report)
        {
            var query = $@"
                query {{
                  reportData {{
                    report(code: ""{report}"") {{
                      masterData {{
                        actors {{
                          id
                          name
                          type
                        }}
                      }}
                    }}
                  }}
                }}";

            var root = await PostGraphQLAsync(query);
            if (root == null) return new List<string>
            {
                "Bad Gateway"
            };
            var actors = root?["data"]?["reportData"]?["report"]?["masterData"]?["actors"]?.AsArray();

            if (actors == null) return new List<string>
            {
                "No Players"
            };

            var playerNames = actors
                .Where(a => a["type"]?.ToString() == "Player")
                .Select(a => a["name"]?.ToString())
                .Where(n => n != null)
                .ToList();

            return playerNames;
        }

        public static async Task<List<string>> GetGuildReportsByDaysAsync(int guildID, DateTime rangeStart,DateTime rangeEnd,string tag)
        {
            var startMs = new DateTimeOffset(rangeStart).ToUnixTimeMilliseconds();
            var endMs = new DateTimeOffset(rangeEnd).ToUnixTimeMilliseconds();

            var query = $@"
                query {{
                  reportData {{
                    reports(guildID: {guildID}, startTime: {startMs}, endTime: {endMs}, limit: 100, page: 1) {{
                      data {{
                        code
                        title
                        startTime
                        guildTag {{
                          name
                        }}
                      }}
                    }}
                  }}
                }}";

            var root = await PostGraphQLAsync(query);
            if (root == null)
                return new List<string> { "Bad Gateway" };

            var reports = root?["data"]?["reportData"]?["reports"]?["data"]?.AsArray();
            if (reports == null) return new List<string> { "No Reports" };

            var matchingReports = reports
                .Select(r => new
                {
                    Code = r?["code"]?.ToString(),
                    Tag = r?["guildTag"]?["name"]?.ToString(),
                    Time = DateTimeOffset.FromUnixTimeMilliseconds(
                               r?["startTime"]?.GetValue<long>() ?? 0).DateTime
                })
                .Where(r =>
                    !string.IsNullOrEmpty(r.Code) &&
                    !string.IsNullOrEmpty(r.Tag) &&
                    r.Tag.Equals(tag, StringComparison.OrdinalIgnoreCase))
                .OrderBy(r => r.Time)
                .Select(r => r.Code)
                .ToList();

            return matchingReports;
        }


        private static async Task<JsonNode?> PostGraphQLAsync(string query, string info = null, bool cache = true)
        {
            string cacheKey = query.GetHashCode().ToString();

            if (cache && _cache.TryGetValue(cacheKey, out var entry))
            {
                return entry;

            }

            var payload = new { query };
            var content = new StringContent(
                JsonSerializer.Serialize(payload),
                Encoding.UTF8,
                "application/json");

            var resp = await client.PostAsync(
                "https://classic.warcraftlogs.com/api/v2/client",
                content);

            var json = await resp.Content.ReadAsStringAsync();
            
            if (!resp.IsSuccessStatusCode) return null;

            var parsed = JsonNode.Parse(json)!;
            if (cache) _cache[cacheKey] = parsed;

            return parsed;
        }

        private static readonly string CachePath = Path.Combine(AppContext.BaseDirectory,"Data", "cache.json");

        public static void SaveCacheToDisk()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(CachePath)!);
            var json = JsonSerializer.Serialize(_cache);
            File.WriteAllText(CachePath, json);
        }

        public static void LoadCacheFromDisk()
        {
            if (File.Exists(CachePath))
            {
                var json = File.ReadAllText(CachePath);
                var temp = JsonSerializer.Deserialize<Dictionary<string, JsonNode>>(json);
                if (temp != null) _cache.Clear();
                foreach (var kvp in temp) _cache[kvp.Key] = kvp.Value;
            }
        }

    }
}
