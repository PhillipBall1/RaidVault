using OxyPlot;
using RaidLootManager.Data;
using RaidLootManager.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;

namespace RaidLootManager.Service
{
    public class BlizzardAuth
    {
        public static Dictionary<int, ItemModel> ItemCache = new();
        public static Dictionary<int, EncounterModel> EncounterCache = new();

        private static readonly HttpClient client = new HttpClient();
        private static readonly SemaphoreSlim _throttle = new(5);
        private static readonly SemaphoreSlim _iconThrottle = new(5);
        private static string _accessToken;
        private static DateTime _expiresAt;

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

            var values = new Dictionary<string, string>
            {
                { "grant_type", "client_credentials" }
            };
            var content = new FormUrlEncodedContent(values);

            var response = await client.PostAsync("https://us.battle.net/oauth/token", content);
            string responseString = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
                throw new Exception($"Blizzard token request failed: {response.StatusCode}\n{responseString}");

            var doc = JsonDocument.Parse(responseString);
            _accessToken = doc.RootElement.GetProperty("access_token").GetString();
            int expiresIn = doc.RootElement.GetProperty("expires_in").GetInt32(); 
            _expiresAt = DateTime.UtcNow.AddSeconds(expiresIn - 60); 

            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", _accessToken);
        }

        public static async Task<string> GetCharacterEquipmentRaw(string realm, string character)
        {
            string encodedCharacter = Uri.EscapeDataString(character.ToLower().Trim());
            string encodedRealm = Uri.EscapeDataString(realm.ToLower().Trim());
            string url = $"https://us.api.blizzard.com/profile/wow/character/{encodedRealm}/{encodedCharacter}/equipment?namespace=profile-classic-us&locale=en_US";

            var response = await client.GetAsync(url);
            string json = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                return "";
            }

            return json;
        }

        public static async Task<ItemModel?> GetItemInfo(int itemId)
        {
            if (ItemCache.TryGetValue(itemId, out var cached)) return cached;


            await _throttle.WaitAsync();
            try
            {
                int retries = 5;
                for (int attempt = 1; attempt <= retries; attempt++)
                {
                    var url = $"https://us.api.blizzard.com/data/wow/item/{itemId}?namespace=static-classic-us&locale=en_US";
                    var response = await client.GetAsync(url);
                    Debug.WriteLine($"{itemId}: \n{response}");
                    if (response.IsSuccessStatusCode)
                    {
                        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
                        var root = doc.RootElement;
                        Debug.WriteLine($"Parsing item: {root}\n");
                        var model = ParseItem(root);
                        ItemCache[itemId] = model;
                        return model;
                    }

                    if (response.StatusCode == HttpStatusCode.TooManyRequests)
                    {
                        int delay = 1000 * attempt;
                        if (response.Headers.TryGetValues("Retry-After", out var values))
                            int.TryParse(values.FirstOrDefault(), out delay);

                        await Task.Delay(delay);
                        continue;
                    }

                    if (response.StatusCode == HttpStatusCode.NotFound)
                    {
                        return null;
                    }
                    await Task.Delay(500 * attempt);
                }
                return null;
            }
            finally
            {
                _throttle.Release();
            }
        }

        private static ItemModel ParseItem(JsonElement root)
        {
            ItemModel model = new ItemModel();
            root.TryGetProperty("preview_item", out var preview);
            root.TryGetProperty("item_subclass", out var subclass);
            preview.TryGetProperty("inventory_type", out var invType);
            model.Id = root.GetProperty("id").GetInt32();
            model.Name = root.GetProperty("name").GetString();
            model.ItemLevel = root.GetProperty("level").GetInt32();
            model.ArmorType = subclass.GetProperty("name").GetString();
            model.Slot = invType.GetProperty("type").GetString();
            if (model.Slot == "NON_EQUIP" && model.ItemLevel == 509)
            {
                model.Token = model.Name;
                if (model.Token.Contains(StaticVariables.TIER_HELM_NAME)) model.Slot = "HEAD";
                if (model.Token.Contains(StaticVariables.TIER_SHOULDER_NAME)) model.Slot = "SHOULDER";
                if (model.Token.Contains(StaticVariables.TIER_CHEST_NAME)) model.Slot = "CHEST";
                if (model.Token.Contains(StaticVariables.TIER_LEGS_NAME)) model.Slot = "LEGS";
                if (model.Token.Contains(StaticVariables.TIER_GLOVES_NAME)) model.Slot = "HANDS";
            }
            if (preview.TryGetProperty("set", out var set)) model.IsSetPiece = true;

            if (preview.TryGetProperty("stats", out JsonElement stats))
            {
                foreach (var stat in stats.EnumerateArray())
                {
                    var typeElement = stat.GetProperty("type");
                    var typeCode = typeElement.GetProperty("type").GetString();

                    if (typeCode is "STRENGTH" or "INTELLECT" or "AGILITY" or "SPIRIT")
                    {
                        model.MainStat = typeCode;
                        break;
                    }
                }
            }
            return model;
        }

        public static async Task SetIconsForItemModels(ItemModel item)
        {
            if (ItemCache.TryGetValue(item.Id, out var cached))
            {
                if (!string.IsNullOrEmpty(cached.IconPath))
                {
                    item.IconPath = cached.IconPath;
                    return;
                }
            }

            await _iconThrottle.WaitAsync();
            try
            {
                int retries = 5;
                for (int attempt = 1; attempt <= retries; attempt++)
                {
                    string urlMedia = $"https://us.api.blizzard.com/data/wow/media/item/{item.Id}?namespace=static-5.5.0_61496-classic-us&locale=en_US";
                    var response = await client.GetAsync(urlMedia);

                    if (response.IsSuccessStatusCode)
                    {
                        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
                        if (doc.RootElement.TryGetProperty("assets", out var assets))
                        {
                            foreach (var asset in assets.EnumerateArray())
                            {
                                if (asset.GetProperty("key").GetString() == "icon")
                                {
                                    var iconPath = asset.GetProperty("value").GetString();
                                    item.IconPath = iconPath;
                                    ItemCache[item.Id] = item;
                                    return;
                                }
                            }
                        }
                        return;
                    }

                    if (response.StatusCode == HttpStatusCode.TooManyRequests)
                    {
                        int delay = 1000 * attempt;
                        if (response.Headers.TryGetValues("Retry-After", out var values))
                            int.TryParse(values.FirstOrDefault(), out delay);

                        await Task.Delay(delay);
                        continue;
                    }

                    if (response.StatusCode == HttpStatusCode.NotFound)
                    {
                        return;
                    }

                    await Task.Delay(500 * attempt);
                }
            }
            finally
            {
                _iconThrottle.Release();
            }
        }

        public static async Task<ObservableCollection<ItemModel>> GetBossDropsModels(int encounterID)
        {
            if (EncounterCache.TryGetValue(encounterID, out var cached)) return cached.BossDrops;

            var bossDrops = new ObservableCollection<ItemModel>();
            string url = $"https://us.api.blizzard.com/data/wow/journal-encounter/{encounterID}?namespace=static-11.2.5_63286-us&locale=en_US";

            var response = await client.GetAsync(url);
            if (!response.IsSuccessStatusCode)
                return bossDrops;

            string json = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            string bossName = root.GetProperty("name").GetString() ?? $"Boss {encounterID}";

            if (!root.TryGetProperty("items", out JsonElement items))
                return bossDrops;

            var tasks = items.EnumerateArray().Select(async itemEntry =>
            {
                if (!itemEntry.TryGetProperty("item", out JsonElement item))
                    return;

                int itemId = item.GetProperty("id").GetInt32();

                if (itemId > 130000) return;

                var model = await GetItemInfo(itemId);
                if (model != null)
                {
                    model.Source = bossName;
                    lock (bossDrops) bossDrops.Add(model);
                }
            });

            await Task.WhenAll(tasks);

            EncounterModel encounter = new EncounterModel
            {
                Id = encounterID,
                Name = bossName,
                BossDrops = bossDrops,
            };
            EncounterCache[encounterID] = encounter;
            return bossDrops;
        }


        public static async Task<string> GetCharacterClassAndSpec(string realm, string character)
        {
            string url = $"https://us.api.blizzard.com/profile/wow/character/{realm.ToLower()}/{character.ToLower()}/appearance?namespace=profile-classic-us&locale=en_US";

            var response = await client.GetAsync(url);
            string json = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode) return $"{character} not found on {realm}";

            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            string className = root.GetProperty("playable_class").GetProperty("name").GetString();
            string specName = root.GetProperty("active_spec").GetProperty("name").GetString();

            return $"{className}-{specName}";
        }

        public static async Task<Dictionary<string, string>> GetGuildRosterAsync(string guild, string realm, List<int> rankSet)
        {
            string ns = "profile-classic-us";
            string url =
                $"https://us.api.blizzard.com/data/wow/guild/{Uri.EscapeDataString(realm.ToLower())}/{Uri.EscapeDataString(guild.ToLower())}/roster" +
                $"?namespace={ns}&locale=en_US";

            using var resp = await client.GetAsync(url);
            string json = await resp.Content.ReadAsStringAsync();
            if (!resp.IsSuccessStatusCode) return new Dictionary<string, string>();
            
            using var doc = JsonDocument.Parse(json);
            var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            foreach (var member in doc.RootElement.GetProperty("members").EnumerateArray())
            {
                var charElem = member.GetProperty("character");
                string name = charElem.GetProperty("name").GetString()!;
                string realminfo = charElem.GetProperty("realm").GetProperty("slug").GetString()!;
                int rank = member.GetProperty("rank").GetInt32();
                int level = charElem.GetProperty("level").GetInt32();
                if (!rankSet.Contains(rank) || level < 90) continue;
                result[name] = realminfo;
            }

            return result;
        }

        public static async Task<long?> GetCharacterId(string realm, string character)
        {
            string url = $"https://us.api.blizzard.com/profile/wow/character/{realm.ToLower()}/{character.ToLower()}?namespace=profile-classic-us&locale=en_US";

            var response = await client.GetAsync(url);
            if (!response.IsSuccessStatusCode)
                return 0;

            string json = await response.Content.ReadAsStringAsync();

            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            return root.GetProperty("id").GetInt64();
        }
    }
}
