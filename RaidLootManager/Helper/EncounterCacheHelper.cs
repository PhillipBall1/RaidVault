using RaidLootManager.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace RaidLootManager.Helper
{
    public class EncounterCacheHelper
    {
        private static readonly string CachePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "encounterCache.json");

        public static void SaveCache(Dictionary<int, EncounterModel> cache)
        {
            try
            {
                var json = JsonSerializer.Serialize(cache, new JsonSerializerOptions
                {
                    WriteIndented = false,
                    DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
                });

                File.WriteAllText(CachePath, json);
            }
            catch (Exception ex)
            {

            }
        }

        public static Dictionary<int, EncounterModel> LoadCache()
        {
            try
            {
                if (!File.Exists(CachePath))
                    return new Dictionary<int, EncounterModel>();

                var json = File.ReadAllText(CachePath);
                var cache = JsonSerializer.Deserialize<Dictionary<int, EncounterModel>>(json);
                return cache ?? new Dictionary<int, EncounterModel>();
            }
            catch (Exception ex)
            {
                return new Dictionary<int, EncounterModel>();
            }
        }
    }
}
