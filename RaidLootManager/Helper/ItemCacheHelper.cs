using RaidLootManager.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace RaidLootManager.Helper
{
    public static class ItemCacheHelper
    {
        private static readonly string CachePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "itemcache.json");

        public static void SaveCache(Dictionary<int, ItemModel> cache)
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

        public static Dictionary<int, ItemModel> LoadCache()
        {
            try
            {
                if (!File.Exists(CachePath))
                    return new Dictionary<int, ItemModel>();

                var json = File.ReadAllText(CachePath);
                var cache = JsonSerializer.Deserialize<Dictionary<int, ItemModel>>(json);
                return cache ?? new Dictionary<int, ItemModel>();
            }
            catch (Exception ex)
            {
                return new Dictionary<int, ItemModel>();
            }
        }
    }

}
