using RaidLootManager.Models;
using RaidLootManager.Service;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Text.Json;

namespace RaidLootManager.Data
{
    public static class BestInSlot
    {
        private static readonly string BiSDataFolder = Path.Combine(AppContext.BaseDirectory, "Data", "BiS");

        public static readonly Dictionary<string, List<ItemModel>> AllBiS = new();

        public static async Task LoadAllBiS()
        {
            if (!Directory.Exists(BiSDataFolder))
                Directory.CreateDirectory(BiSDataFolder);

            var files = Directory.GetFiles(BiSDataFolder, "*.json");
            foreach (var file in files)
            {
                var name = Path.GetFileNameWithoutExtension(file);

                try
                {
                    var json = await File.ReadAllTextAsync(file);
                    var data = JsonSerializer.Deserialize<BiSFile>(json);

                    if (data?.items == null) continue;

                    List<ItemModel> items = new List<ItemModel>();

                    int count = 0;
                    foreach (var item in data.items)
                    {
                        if(item.id != 0)
                        {
                            ItemModel? itemModel = await BlizzardAuth.GetItemInfo(item.id);
                            if(itemModel == null) continue;
                            itemModel.Slot = GetIntToSlot(count);
                            items.Add(itemModel);
                            count++;
                        }
                    }

                    AllBiS[name] = items;
                }
                catch (Exception ex)
                {
                    
                }
            }
        }

        public static string IsBiS(PlayerModel player, ItemModel item) 
        {
            int slotNumber = GetSlotToInt(item.Slot);
            string key = $"{player.PlayerClass}_{player.Spec}";
            List<ItemModel>? bisIDs = GetBiS(key);

            if (slotNumber == -1) return "(No BiS data)"; 
            if (bisIDs == null || bisIDs.Count < 15) return "(No BiS data)";

            ItemModel? match = bisIDs.FirstOrDefault(i => i.Id == item.Id);
            
            if (match != null) 
            {
                return "Current";
            } 
            else if (slotNumber == 10 || slotNumber == 11) 
            {
                if (bisIDs[10] == null) return "(No BiS data)";
                if (bisIDs[11] == null) return "(No BiS data)";
                return bisIDs[10].Name + "," + bisIDs[11].Name; 
            } 
            else if (slotNumber == 12 || slotNumber == 13) 
            {
                if (bisIDs[12] == null) return "(No BiS data)";
                if (bisIDs[13] == null) return "(No BiS data)";
                return bisIDs[12].Name + "," + bisIDs[13].Name; 
            } 
            else if(slotNumber > 0 && slotNumber < bisIDs.Count)
            {
                return bisIDs[slotNumber].Name; 
            }
            else
            {
                return "(No BiS data)";
            }
        }

        public static List<PlayerModel> PlayersItemIsBiSFor(IReadOnlyList<PlayerModel> players, ItemModel item)
        {
            var playerList = new List<PlayerModel>();

            if (item.Token != null)
            {
                string? tokenType = TokenClassMap.Keys.FirstOrDefault(k =>
                    item.Token.Contains(k, StringComparison.OrdinalIgnoreCase));

                if (tokenType == null)
                    return playerList;

                var allowedClasses = TokenClassMap[tokenType];

                foreach (var player in players)
                {
                    if (!allowedClasses.Contains(player.PlayerClass, StringComparer.OrdinalIgnoreCase))
                        continue;

                    var bisList = GetBiS($"{player.PlayerClass}_{player.Spec}");
                    if (bisList == null)
                        continue;

                    bool hasBiS = player.Items.Any(i => i.Slot == item.Slot && i.IsBiS == "Current");
                    if (hasBiS)
                        continue;

                    if (bisList.Any(i => i != null && i.Slot == item.Slot && i.IsSetPiece))
                        playerList.Add(player);
                }
            }
            else
            {
                foreach (var player in players)
                {
                    var bisList = GetBiS($"{player.PlayerClass}_{player.Spec}");
                    if (bisList == null)
                        continue;

                    if (!bisList.Any(b => b != null && b.Id == item.Id))
                        continue;

                    if (!player.Items.Any(pi => pi.Id == item.Id))
                        playerList.Add(player);
                }
            }

            return playerList;
        }


        public static readonly Dictionary<string, string[]> TokenClassMap = new(StringComparer.OrdinalIgnoreCase)
        {
            { "Conqueror", new[] { "Paladin", "Priest", "Warlock" } },
            { "Protector", new[] { "Hunter", "Shaman", "Warrior", "Monk" } },
            { "Vanquisher", new[] { "Death Knight", "Rogue", "Mage", "Druid" } },
        };

        public static List<ItemModel>? GetBiS(string key)
        {
            return AllBiS.TryGetValue(key, out var bis) ? bis : null;
        }

        public static int GetSlotToInt(string slot)
        {
            switch (slot)
            {
                case "HEAD": return 0;
                case "NECK": return 1;
                case "SHOULDER": return 2;
                case "BACK": return 3;
                case "CHEST": return 4;
                case "WRIST": return 5;
                case "HANDS": return 6;
                case "WAIST": return 7;
                case "LEGS": return 8;
                case "FEET": return 9;
                case "FINGER_1": return 10;
                case "FINGER_2": return 11;
                case "TRINKET_1": return 12;
                case "TRINKET_2": return 13;
                case "MAIN_HAND": return 14;
                case "OFF_HAND": return 15;
            }
            return -1;
        }

        public static string GetIntToSlot(int num)
        {
            switch (num)
            {
                case 0: return "HEAD";
                case 1: return "NECK";
                case 2: return "SHOULDER";
                case 3: return "BACK";
                case 4: return "CHEST";
                case 5: return "WRIST";
                case 6: return "HANDS";
                case 7: return "WAIST";
                case 8: return "LEGS";
                case 9: return "FEET";
                case 10: return "FINGER_1";
                case 11: return "FINGER_2";
                case 12: return "TRINKET_1";
                case 13: return "TRINKET_2";
                case 14: return "MAIN_HAND";
                case 15: return "OFF_HAND";
                default: return null;
            }
        }
    }

    public class BiSItem
    {
        public int id { get; set; }
        public int[]? gems { get; set; }
        public int? reforging { get; set; }
        public string? upgradeStep { get; set; }
        public int? enchant { get; set; }
        public int? tinker { get; set; }
    }

    public class BiSFile
    {
        public List<BiSItem> items { get; set; } = new();
    }

}
