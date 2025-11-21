using DotNetEnv;
using OxyPlot;
using RaidLootManager.Data;
using RaidLootManager.Helper;
using RaidLootManager.Models;
using RaidLootManager.Service;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Media3D;
using System.Windows.Threading;

namespace RaidLootManager.ViewModels
{
    public class RaidGearDisplayViewModel : INotifyPropertyChanged
    {
        #region Variables
        StringBuilder attendanceList = new StringBuilder();
        public ObservableCollection<PlayerModel> players = new ObservableCollection<PlayerModel>();
        private readonly Dictionary<string, string> _raiders;
        private readonly List<string> _reports;
        public readonly string _GuildName;
        public readonly double[] _Weights;

        public ObservableCollection<ItemModel> _allItems = new ObservableCollection<ItemModel>();
        public ObservableCollection<ItemModel> AllItems
        {
            get => _allItems;
            set
            {
                _allItems = value;
                OnPropertyChanged(nameof(AllItems));
            }
        }

        private ItemModel? _selectedItem;
        public ItemModel? SelectedItem
        {
            get => _selectedItem;
            set
            {
                if (_selectedItem != value)
                {
                    _selectedItem = value;
                    OnPropertyChanged();
                }
            }
        }
        public ObservableCollection<PlayerModel> _filteredPlayers = new ObservableCollection<PlayerModel>();
        public ObservableCollection<PlayerModel> FilteredPlayers
        {
            get => _filteredPlayers;
            set
            {
                _filteredPlayers = value;
                OnPropertyChanged(nameof(FilteredPlayers));
            }
        }
        public ObservableCollection<PlayerModel>? OtherPlayers => FilteredPlayers == null? null: new ObservableCollection<PlayerModel>(FilteredPlayers.Where(p => !Equals(p, SelectedRaider)));

        private PlayerModel? _selectedRaider;
        public PlayerModel? SelectedRaider
        {
            get => _selectedRaider;
            set
            {
                if (_selectedRaider != value)
                {
                    _selectedRaider = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(OtherPlayers));
                }
            }
        }

        private string _status;
        public string Status
        {
            get => _status;
            set
            {
                if (_status != value)
                {
                    _status = value;
                    OnPropertyChanged(nameof(Status));
                    OnPropertyChanged(nameof(IsLoaded));
                }
            }
        }
        public bool IsLoaded => string.IsNullOrEmpty(Status);
        #endregion

        public RaidGearDisplayViewModel(Dictionary<string, string> raiders, List<string> reports, string guildName, double[] weights)
        {
            _raiders = raiders;
            _reports = reports;
            _GuildName = guildName;
            _Weights = weights;
            FilterAllCommand = new RelayCommand(_ => ShowAll());
            FilterStrengthCommand = new RelayCommand(_ => ShowStrength());
            FilterAgilityCommand = new RelayCommand(_ => ShowAgility());
            FilterIntellectCommand = new RelayCommand(_ => ShowIntellect());
            FilterSpiritCommand = new RelayCommand(_ => ShowSpirit());
            FilterConquerorCommand = new RelayCommand(_ => ShowConqueror());
            FilterVanquisherCommand = new RelayCommand(_ => ShowVanquisher());
            FilterProtectorCommand = new RelayCommand(_ => ShowProtector());
            FilterPlateCommand = new RelayCommand(_ => ShowArmorType("Plate"));
            FilterMailCommand = new RelayCommand(_ => ShowArmorType("Mail"));
            FilterLeatherCommand = new RelayCommand(_ => ShowArmorType("Leather"));
            FilterClothCommand = new RelayCommand(_ => ShowArmorType("Cloth"));
            SubfilterParseCommand = new RelayCommand(_ => ApplySubfilter(Subfilter.Parse));
            SubfilterItemlevelCommand = new RelayCommand(_ => ApplySubfilter(Subfilter.Itemlevel));
            SubfilterNoneCommand = new RelayCommand(_ => ApplySubfilter(Subfilter.None));

            SelectRaiderCommand = new RelayCommand(param => SelectedRaider = (PlayerModel)param);
            SelectItemCommand = new RelayCommand(param => SelectedItem = (ItemModel)param);
            CloseRaiderInfoCommand = new RelayCommand(_ => SelectedRaider = null);
            CloseItemInfoCommand = new RelayCommand(_ => SelectedItem = null);
        }

        public async Task LoadDataAsync()
        {
            if(_raiders.Count <= 0)
            {
                Status = "No raiders provided.";
                return;
            }
            if(_raiders.Count >= 51)
            {
                Status = "Max 50 raiders allowed.";
                return;
            }

            foreach (KeyValuePair<string, string> raider in _raiders)
            {
                Status = $"Setting Player Names...";
                players.Add(new PlayerModel
                {
                    Name = raider.Key,
                    Realm = raider.Value
                });
            }
            Status = $"Loading BiS Items...";
            await BestInSlot.LoadAllBiS();
            await GetAllBossDrops(StaticVariables.ENCOUNTER_IDS);
            await SetPlayerAttendance(_reports);
            if (Status.Contains("Bad gateway")) return;
            await SetPlayersClassSpec(players);
            if (Status.Contains("Character request failed") || Status.Contains("not found on")) return;
            await SetPlayersParseAvg(players);
            await SetPlayerProgression(_raiders, _reports);
            await SetPlayersItems(players);
            await SetItemsPrios();
            ShowAll();
            Status = string.Empty;
        }

        private async Task SetPlayersClassSpec(ObservableCollection<PlayerModel> characters)
        {
            foreach (var character in characters)
            {
                Status = $"Getting {character.Name}'s class/spec";
                string classSpec = await BlizzardAuth.GetCharacterClassAndSpec(character.Realm, character.Name);
                if (classSpec.Contains("not found on"))
                {
                    Status = $"Character request failed on {character.Name}-{character.Realm}, check character name and realm.";
                    return;
                }
                int dash = classSpec.IndexOf('-');
                character.PlayerClass = dash >= 0 ? classSpec[..dash] : classSpec;
                character.Spec = dash >= 0 ? classSpec[(dash + 1)..] : string.Empty;
                character.Attendance = CheckPlayerAttendance(character.Name);
            }
        }

        #region Item Information
        private async Task GetAllBossDrops(List<int> encounters)
        {
            foreach (int id in encounters)
            {
                Status = $"Loading boss drops for encounter ID {id}...";
                var bossDrops = await BlizzardAuth.GetBossDropsModels(id);
                foreach(var item in bossDrops)
                {
                    await BlizzardAuth.SetIconsForItemModels(item);
                }
                AddRange(AllItems, bossDrops);
            }
        }

        private async Task SetItemsPrios()
        {
            var playersByKey = players.ToDictionary(p => p.Name, StringComparer.OrdinalIgnoreCase);
            var itemsToRemove = new List<ItemModel>(); 
            var allItems = AllItems.ToList();

            foreach (var item in AllItems)
            {
                Status = $"Setting priorities for {item.Name}...";

                var newlyEligible = BestInSlot.PlayersItemIsBiSFor(players, item);
                if (newlyEligible == null || newlyEligible.Count == 0)
                {
                    itemsToRemove.Add(item);
                    continue;
                }

                if (item.BiSFor == null)
                    item.BiSFor = new ObservableCollection<BiSPlayer>();

                for (int j = item.BiSFor.Count - 1; j >= 0; j--)
                {
                    var bp = item.BiSFor[j];
                    if (bp?.Player == null || !playersByKey.TryGetValue(bp.Player.Name, out var realPlayer))
                    {
                        item.BiSFor.RemoveAt(j);
                    }
                    else
                    {
                        bp.Player = realPlayer;
                    }
                }

                var eligibleBiSPlayers = new List<BiSPlayer>(newlyEligible.Count);
                foreach (var p in newlyEligible)
                {
                    var bisPlayer = new BiSPlayer
                    {
                        Player = p,
                        item = item
                    };
                    bisPlayer.CalculatePlayerPrioOnItem(allItems, newlyEligible, players);
                    eligibleBiSPlayers.Add(bisPlayer);
                }

                foreach (var newBP in eligibleBiSPlayers)
                {
                    var existing = item.BiSFor.FirstOrDefault(bp => bp.Player.Name.Equals(newBP.Player.Name, StringComparison.OrdinalIgnoreCase));
                    if (existing == null)
                        item.BiSFor.Add(newBP);
                    else
                        existing.PriorityScore = newBP.PriorityScore;
                }

                var sorted = item.BiSFor.OrderByDescending(bp => bp.PriorityScore).ToArray();
                item.BiSFor.Clear();
                foreach (var bp in sorted)
                {
                    bp.Weights = _Weights;
                    item.BiSFor.Add(bp);
                }
            }

            foreach (var item in itemsToRemove)
                AllItems.Remove(item);

            var imageLoadTasks = new List<Task>();
            foreach (var i in AllItems)
            {
                if (!string.IsNullOrEmpty(i.IconPath))
                {
                    imageLoadTasks.Add(Task.Run(async () =>
                    {
                        i.Icon = await ImageHelper.LoadImageAsync(i.IconPath);
                    }));
                }
            }

            await Task.WhenAll(imageLoadTasks);
        }


        private async Task SetPlayersItems(ObservableCollection<PlayerModel> characters)
        {
            foreach (var character in characters)
            {
                Status = $"Getting {character.Name}'s items";
                var items = await GetPlayerItems(character);
                
                double total = 0;
                int bisItemCount = 0;
                int count = 0;
                var kept = new List<ItemModel>();
                foreach (var item in items)
                {
                    if (item.ItemLevel >= 400)
                    {
                        total += item.ItemLevel;
                        item.IsBiS = BestInSlot.IsBiS(character, item);
                        if (item.IsBiS == "Current") bisItemCount++;
                        kept.Add(item);
                        await BlizzardAuth.SetIconsForItemModels(item);
                        count++;
                    }
                    
                }

                var loadTasks = kept.Select(async item =>
                {
                   
                    if (!string.IsNullOrEmpty(item.IconPath))
                    {
                        item.Icon = await ImageHelper.LoadImageAsync(item.IconPath);
                    }
                });
                
                await Task.WhenAll(loadTasks);

                character.Items = kept;
                character.BiSItemCount = bisItemCount;
                if(character.Items.Count > 0)
                {
                    character.GearProficiency = character.Items[0].ArmorType;
                }
                else Debug.WriteLine($"No items found for {character.Name}");
                character.AverageItemLevel = count > 0 ? total / count : 0;
            }
        }
        
        public async Task<List<ItemModel>> GetPlayerItems(PlayerModel character)
        {
            var json = await BlizzardAuth.GetCharacterEquipmentRaw(character.Realm, character.Name);
            using var doc = JsonDocument.Parse(json);

            if (!doc.RootElement.TryGetProperty("equipped_items", out var items))
                return new List<ItemModel>();

            var itemTasks = items.EnumerateArray().Select(async item =>
            {
                var itemObj = item.GetProperty("item");
                var itemSlot = item.GetProperty("slot").GetProperty("type").GetString();
                var itemId = itemObj.GetProperty("id").GetInt32();

                var itemModel = await BlizzardAuth.GetItemInfo(itemId);
                if (itemModel == null)
                {
                    itemModel = new ItemModel();
                    itemModel.Name = "Undefined";
                }
                itemModel.Slot = itemSlot;
                itemModel.ArmorType = item.GetProperty("item_subclass").GetProperty("name").GetString();
                itemModel.IsSetPiece = item.TryGetProperty("set", out _);
                itemModel.FullyUpgraded = item.TryGetProperty("upgrade_id", out var upgradeIdProp) && upgradeIdProp.GetInt32() == 447;

                return itemModel;
            });

            return (await Task.WhenAll(itemTasks)).ToList();
        }

        #endregion

        #region WCL Information Loading

        private async Task SetPlayersParseAvg(ObservableCollection<PlayerModel> characters)
        {
            var tasks = characters.Select(async character =>
            {
                Status = $"Getting {character.Name}'s parse average";

                double best = 0;
                if (character.Spec is "Restoration" or "Holy" or "Discipline" or "Mistweaver")
                    best = await WCLAuth.GetClassicHealingParseAverage(character.Name, character.Realm);
                else
                    best = await WCLAuth.GetClassicDPSParseAverage(character.Name, character.Realm);

                character.BestParse = (int)best;
            });

            await Task.WhenAll(tasks);
        }

        public async Task SetPlayerAttendance(List<string> reports)
        {
            Status = $"Getting player attendance...";
            var tasks = reports.Select(async (report, idx) =>
            {
                var players = await WCLAuth.GetPlayerAttendanceAsync(report);

                if (players.Count > 0 && players[0] != "Bad Gateway")
                {
                    return string.Join(", ", players) + " LISTCHANGED ";
                }
                else
                {
                    return null;
                }
            });

            var results = await Task.WhenAll(tasks);

            foreach (var line in results.Where(r => r != null))
            {
                attendanceList.AppendLine(line);
            }
        }

        public async Task SetPlayerProgression(Dictionary<string, string> raiderList, List<string> reports)
        {
            if (_reports.Count() <= 0) return;
            int k = 0;
            var reportTasks = reports.Select(async (reportId, index) =>
            {
                Status = $"Fetching report {index + 1}/{reports.Count}...";
                var reportNode = await WCLAuth.FetchReport(reportId);
                return (reportId, reportNode);
            });

            var reportResults = await Task.WhenAll(reportTasks);
            var reportNodes = reportResults
                .Where(r => r.reportNode != null)
                .ToDictionary(r => r.reportId, r => r.reportNode!);

            var fightTablesByReport = new Dictionary<string, List<(JsonNode Tables, JsonNode Metadata)>>();

            foreach (var report in reportNodes)
            {
                Status = $"Fetching fights for report {report.Key}...";
                var killedFights = WCLAuth.GetKilledFights(report.Value);

                var fightTasks = killedFights.Select(async fight =>
                {
                    int fightId = (int)fight["id"];
                    string bossName = fight["name"].GetValue<string>();
                    if (StaticVariables.IGNORE_FIGHTS.Contains(bossName)) return (Tables: (JsonNode?)null, Metadata: fight);
                    string encounterName = fight["gameZone"]?["name"]?.GetValue<string>();
                    bool acceptable = StaticVariables.ACCEPTABLE_ENCOUNTERS.Any(name => 
                                      string.Equals(encounterName, name, StringComparison.OrdinalIgnoreCase));
                    if (!acceptable) return (Tables: (JsonNode?)null, Metadata: fight);

                    var tables = await WCLAuth.FetchFightTables(report.Key, fightId);
                    return (tables, fight);
                });

                var allResults = await Task.WhenAll(fightTasks);
                fightTablesByReport[report.Key] = allResults
                    .Where(r => r.Item1 != null)
                    .ToList();
            }

            foreach (string character in raiderList.Keys)
            {
                Status = $"{k + 1}/{raiderList.Count} {character} log information...";
                foreach (var reportNode in reportNodes)
                {
                    var logModel = new LogModel
                    {
                        Title = (string)reportNode.Value["title"],
                        Date = DateTimeOffset.FromUnixTimeMilliseconds((long)reportNode.Value["startTime"]).DateTime
                    };

                    if (fightTablesByReport.TryGetValue(reportNode.Key, out var fights))
                    {
                        foreach (var (tables, metadata) in fights)
                        {
                            var fightModel = GetFightFromLog(tables, reportNode.Key, character, metadata);
                            long timestampMs = (long)reportNode.Value["startTime"];
                            if (StaticVariables.IGNORE_FIGHTS.Contains(fightModel.Encounter)) continue;
                            fightModel.FightDate = DateTimeOffset.FromUnixTimeMilliseconds(timestampMs).DateTime;
                            logModel.Fights.Add(fightModel);
                        }
                    }

                    var p = players.FirstOrDefault(x => x.Name.Equals(character, StringComparison.OrdinalIgnoreCase));
                    p.Logs.Add(logModel);
                }
                k++;
            }

            var playerLookup = players.ToDictionary(p => p.Name);

            foreach (var character in raiderList.Keys)
            {
                if (!playerLookup.TryGetValue(character, out var player))
                    continue;

                double total = 0;
                int validFights = 0;

                foreach (var log in player.Logs)
                {
                    foreach (var fight in log.Fights)
                    {
                        bool didntFight = fight.DPS == 0 && fight.HPS == 0;
                        if (fight.Deaths > 0 || didntFight) continue;
                        total += Math.Max(fight.DPS, fight.HPS);
                        validFights++;
                    }
                }

                player.OverallFightData = Math.Round(total);
                player.AverageFightData = validFights > 0 ? Math.Round(total / validFights) : 0;
            }

        }

        public FightModel GetFightFromLog(JsonNode fightTables, string reportId, string characterName, JsonNode fightMetadata)
        {
            long? start = fightMetadata["startTime"]?.GetValue<long>();
            long? end = fightMetadata["endTime"]?.GetValue<long>();
            double encounterSeconds = 0;
            if (start.HasValue && end.HasValue)
            {
                encounterSeconds = (end.Value - start.Value) / 1000.0;
            }
            else
            {
                encounterSeconds = 1;
            }
            PlayerModel? playerModel = players.FirstOrDefault(p => p.Name == characterName);
            var damageEntries = fightTables?["damage"]?["data"]?["entries"]?.AsArray();
            var damageTakenEntries = fightTables?["damagetaken"]?["data"]?["entries"]?.AsArray();
            var healingEntries = fightTables?["healing"]?["data"]?["entries"]?.AsArray();
            var deathEntries = fightTables?["deaths"]?["data"]?["entries"]?.AsArray() ?? [];

            JsonNode? playerDamageNode = damageEntries?
                .FirstOrDefault(e => string.Equals((string?)e?["name"], characterName, StringComparison.OrdinalIgnoreCase));

            JsonNode? playerHealingNode = healingEntries?
                .FirstOrDefault(e => string.Equals((string?)e?["name"], characterName, StringComparison.OrdinalIgnoreCase));

            double dps = 0;
            if (playerDamageNode != null)
            {
                double totalDamage = playerDamageNode["total"]?.GetValue<double>() ?? 0;
                dps = totalDamage / encounterSeconds;
            }

            double hps = 0;
            if (playerHealingNode != null)
            {
                double totalHealing = playerHealingNode["total"]?.GetValue<double>() ?? 0;
                hps = totalHealing / encounterSeconds;
            }

            var playerDeaths = deathEntries
                .Where(e => string.Equals((string?)e?["name"], characterName, StringComparison.OrdinalIgnoreCase))
                .ToList();

            int playerDeathCount = playerDeaths.Count;
            var fightModel = new FightModel
            {
                ReportID = reportId,
                Encounter = (string)fightMetadata["name"],
                FightDate = new DateTime(),
                DPS = dps,
                HPS = hps,
                Deaths = playerDeathCount,
                Percentile = 0,
                Role = dps > hps ? "DPS" : "Healer"
            };

            return fightModel;
        }

        #endregion

        #region Info Helpers
        public static void AddRange<T>(ObservableCollection<T> collection, IEnumerable<T> items)
        {
            foreach (var item in items) collection.Add(item);
        }

        public int CheckPlayerAttendance(string characterName)
        {
            List<string> reports = attendanceList.ToString()
                                   .Split(" LISTCHANGED ", StringSplitOptions.RemoveEmptyEntries)
                                   .Select(r => r.Trim()) 
                                   .Where(r => !string.IsNullOrWhiteSpace(r)) 
                                   .ToList();

            int attended = 0;
            int max = 0;
            bool startedCounting = false;
            string target = characterName.Trim().ToLower();

            foreach (string report in reports)
            {
                string[] players = report.Split(", ");
                bool inThisReport = players.Any(p => p.Trim().ToLower() == target);

                if (inThisReport)
                {
                    startedCounting = true;
                    attended++;
                    max++;
                }
                else if (startedCounting)
                {
                    max++;
                }
            }

            if (max == 0) return 0;

            return (int)((float)attended / max * 100);
        }

        public static string PlayerToJson(PlayerModel player)
        {
            if (player == null) return "";

            var options = new JsonSerializerOptions
            {
                WriteIndented = true,
                ReferenceHandler = ReferenceHandler.IgnoreCycles,
                DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
            };

            var debugData = new
            {
                player.Id,
                player.Name,
                player.Realm,
                player.PlayerClass,
                player.Spec,
                player.Attendance,
                player.AverageItemLevel,
                player.BestParse,
                player.GearProficiency,
                player.FightCount,
                player.OverallFightData,
                player.AverageFightData,
                player.BiSItemCount,
                Items = player.Items.Select(i => new
                {
                    i.Id,
                    i.Name,
                    i.ItemLevel,
                    i.Slot,
                    i.ArmorType,
                    i.MainStat,
                    i.Source,
                    i.IsSetPiece,
                    i.FullyUpgraded,
                    i.IsBiS,
                    i.Token,
                    i.IconPath
                }).ToList()
            };

            return JsonSerializer.Serialize(debugData, options);
        }

        #endregion

        #region Filters

        public enum Subfilter
        {
            Parse,
            Itemlevel,
            None
        }

        public Subfilter subfilter = Subfilter.None;
        private Action? _lastMainFilter = null;
        public ICommand FilterAllCommand { get; }
        public ICommand FilterStrengthCommand { get; }
        public ICommand FilterAgilityCommand { get; }
        public ICommand FilterIntellectCommand { get; }
        public ICommand FilterSpiritCommand { get; }
        public ICommand FilterConquerorCommand { get; }
        public ICommand FilterVanquisherCommand { get; }
        public ICommand FilterProtectorCommand { get; }
        public ICommand SelectRaiderCommand { get; }
        public ICommand SelectItemCommand { get; }
        public ICommand CloseRaiderInfoCommand { get; }
        public ICommand CloseItemInfoCommand { get; }
        public ICommand FilterPlateCommand { get; }
        public ICommand FilterMailCommand { get; }
        public ICommand FilterLeatherCommand { get; }
        public ICommand FilterClothCommand { get; }
        public ICommand SubfilterParseCommand { get; }
        public ICommand SubfilterItemlevelCommand { get; }
        public ICommand SubfilterNoneCommand { get; }
        public string ArmorType { get; set; }

        private void ShowAll()
        {
            _lastMainFilter = ShowAll;
            var playerList = players.OrderBy(p => p.PlayerClass).ThenBy(p => GetRoleRank(p.Spec));
            
            HandleFilters(playerList);
        }
        private void ShowStrength()
        {
            _lastMainFilter = ShowStrength;
            ShowGroup("Strength");
        }
        private void ShowAgility()
        {
            _lastMainFilter = ShowAgility;
            ShowGroup("Agility");
        }
        private void ShowIntellect()
        {
            _lastMainFilter = ShowIntellect;
            ShowGroup("Intellect");
        }
        private void ShowSpirit()
        {
            _lastMainFilter = ShowSpirit;
            ShowGroup("Spirit");
        }
        private void ShowConqueror()
        {
            _lastMainFilter = ShowConqueror;
            ShowGroup("Conqueror");
        }
        private void ShowVanquisher()
        {
            _lastMainFilter = ShowVanquisher;
            ShowGroup("Vanquisher");
        }
        private void ShowProtector()
        {
            _lastMainFilter = ShowProtector;
            ShowGroup("Protector");
        }

        private void ShowGroup(string key)
        {
            var (classes, specs) = Groups[key];
            ShowFiltered(classes, specs);
        }

        private void ShowArmorType(string armor)
        {
            var playerList = players
                    .Where(p => string.Equals(p.GearProficiency, armor, StringComparison.OrdinalIgnoreCase))
                    .OrderBy(p => p.PlayerClass)
                    .ThenBy(p => GetRoleRank(p.Spec));

            HandleFilters(playerList);
        }

        private void ShowFiltered(IEnumerable<string> allowedClasses,IEnumerable<string> allowedSpecs = null)
        {
            var playerList = players
                    .Where(p =>
                        (allowedClasses?.Contains(p.PlayerClass) ?? false) ||
                        (allowedSpecs?.Contains(p.Spec) ?? false))
                    .OrderBy(p => p.PlayerClass)
                    .ThenBy(p => GetRoleRank(p.Spec));
            HandleFilters(playerList);
        }

        private void HandleFilters(IEnumerable<PlayerModel> filtered)
        {
            if (subfilter == Subfilter.None) ReplaceFiltered(filtered);
            else
            {
                var subFiltered = subfilter == Subfilter.Parse ?
                    filtered.OrderByDescending(p => p.BestParse) :
                    filtered.OrderByDescending(p => p.AverageItemLevel);
                ReplaceFiltered(subFiltered);
            }
        }

        private void ReplaceFiltered(IEnumerable<PlayerModel> filtered)
        {
            FilteredPlayers.Clear();
            foreach (var p in filtered) FilteredPlayers.Add(p);
            foreach (var character in FilteredPlayers)
            {
                foreach (var item in character.Items)
                {
                    item.IsBiS = BestInSlot.IsBiS(character, item);

                    var handler = PropertyChanged;
                    if (handler != null)
                        handler(item, new PropertyChangedEventArgs(nameof(ItemModel.IsBiS)));
                }
            }
        }

        private void ApplySubfilter(Subfilter newValue)
        {
            subfilter = newValue;
            _lastMainFilter?.Invoke(); 
        }

        private int GetRoleRank(string spec)
        {
            switch (spec)
            {
                case "Protection":
                case "Blood":
                case "Guardian":
                case "Brewmaster":
                    return 0;

                default:
                case "Arcane":
                case "Frost":
                case "Fire":
                case "Unholy":
                case "Balance":
                case "Feral":
                case "Survival":
                case "Marksmanship":
                case "Beast Master":
                case "Retribution":
                case "Shadow":
                case "Assassination":
                case "Combat":
                case "Subtlety":
                case "Elemental":
                case "Enhancement":
                case "Destruction":
                case "Affliction":
                case "Demonology":
                case "Arms":
                case "Fury":
                case "Windwalker":
                    return 1;

                case "Holy":
                case "Restoration":
                case "Mistweaver":
                case "Discipline":
                    return 2;
            }
        }

        private static readonly Dictionary<string, (string[] classes, string[] specs)> Groups = new(StringComparer.OrdinalIgnoreCase)
        {
            ["Strength"] = (new[] { "Warrior", "Death Knight" }, new[] { "Retribution", "Protection" }),

            ["Agility"] = (new[] { "Rogue", "Hunter" }, new[] { "Feral", "Brewmaster", "Enhancement", "Windwalker" }),

            ["Intellect"] = (new[] { "Mage", "Warlock" }, new[] { "Shadow", "Balance", "Elemental" }),

            ["Spirit"] = (new[] { "Priest" }, new[] { "Restoration", "Elemental", "Mistweaver", "Holy" }),

            ["Conqueror"] = (new[] { "Paladin", "Priest", "Warlock" }, null),
            ["Vanquisher"] = (new[] { "Mage", "Death Knight", "Rogue", "Druid" }, null),
            ["Protector"] = (new[] { "Hunter", "Monk", "Shaman", "Warrior" }, null)
        };

        public class RelayCommand : ICommand
        {
            private readonly Action<object?> _execute;
            private readonly Func<object?, bool>? _canExecute;
            public RelayCommand(Action<object?> execute, Func<object?, bool>? canExecute = null)
            {
                _execute = execute; _canExecute = canExecute;
            }
            public bool CanExecute(object? parameter) => _canExecute?.Invoke(parameter) ?? true;
            public void Execute(object? parameter) => _execute(parameter);
            public event EventHandler? CanExecuteChanged;
        }
        #endregion

        public event PropertyChangedEventHandler PropertyChanged;
        private void OnPropertyChanged([CallerMemberName] string name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
