using RaidLootManager.Data;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RaidLootManager.Models
{
    public class BiSPlayer : INotifyPropertyChanged
    {
        public PlayerModel Player { get; set; }
        public ItemModel item { get; set; }
        private double _priorityScore;
        public double PriorityScore
        {
            get => _priorityScore;
            set
            {
                if (_priorityScore != value)
                {
                    _priorityScore = value;
                    OnPropertyChanged(nameof(PriorityScore));
                }
            }
        }

        #region Score Components

        public double[] Weights = new double[6] { 0.20, 0.20, 0.15, 0.15, 0.15, 0.15 };

        private double _performanceScore;
        public double PerformanceScore
        {
            get => _performanceScore;
            set
            {
                if (_performanceScore != value)
                {
                    _performanceScore = value;
                    OnPropertyChanged(nameof(PerformanceScore));
                }
            }
        }
        private double _parseScore;
        public double ParseScore
        {
            get => _parseScore;
            set
            {
                if (_parseScore != value)
                {
                    _parseScore = value;
                    OnPropertyChanged(nameof(ParseScore));
                }
            }
        }
        private double _attendanceScore;
        public double AttendanceScore
        {
            get => _attendanceScore;
            set
            {
                if (_attendanceScore != value)
                {
                    _attendanceScore = value;
                    OnPropertyChanged(nameof(AttendanceScore));
                }
            }
        }
        private double _itemLevelScore;
        public double ItemLevelScore
        {
            get => _itemLevelScore;
            set
            {
                if (_itemLevelScore != value)
                {
                    _itemLevelScore = value;
                    OnPropertyChanged(nameof(ItemLevelScore));
                }
            }
        }
        private double _distributionScore;
        public double DistributionScore
        {
            get => _distributionScore;
            set
            {
                if (_distributionScore != value)
                {
                    _distributionScore = value;
                    OnPropertyChanged(nameof(DistributionScore));
                }
            }
        }

        private double _bisCountScore;
        public double BiSCountScore
        {
            get => _bisCountScore;
            set
            {
                if (_bisCountScore != value)
                {
                    _bisCountScore = value;
                    OnPropertyChanged(nameof(BiSCountScore));
                }
            }
        }
        private bool _maxParseForTrinkWeap;
        public bool MaxParseForTrinketWeapon
        {
            get => _maxParseForTrinkWeap;
            set
            {
                if (_maxParseForTrinkWeap != value)
                {
                    _maxParseForTrinkWeap = value;
                    OnPropertyChanged(nameof(MaxParseForTrinketWeapon));
                }
            }
        }


        #endregion

        public void CalculatePlayerPrioOnItem(List<ItemModel> allItems, List<PlayerModel> players, ObservableCollection<PlayerModel> allPlayers)
        {
            MaxParseForTrinketWeapon = true;
            bool tank = StaticVariables.TANK_CLASS_SPEC.Contains($"{Player.PlayerClass}_{Player.Spec}");
            bool healer = StaticVariables.HEALER_CLASS_SPEC.Contains($"{Player.PlayerClass}_{Player.Spec}");
            double bisLoadScore = ComputeBiSLoadScore(Player, allItems);
            double performanceScoreAverage = ComputePerformance(players);
            double itemLevelScore = ComputeItemUpgradeScore(Player, item);
            double playerBCS = 1 - ((double)Player.BiSItemCount / Player.Items.Count);

            double parseRatio = Player.BestParse / 100.0;
            double attendanceRatio = Player.Attendance / 100.0;
            double bisLineRatio = (bisLoadScore != 0 ? bisLoadScore : 0.5);

            PerformanceScore = Math.Round(performanceScoreAverage * Weights[0], 3);
            ParseScore = Math.Round(parseRatio * Weights[1], 3);
            AttendanceScore = Math.Round(attendanceRatio * Weights[2], 3);
            ItemLevelScore = Math.Round(itemLevelScore * Weights[3], 3);
            DistributionScore = Math.Round(bisLineRatio * Weights[4], 3);
            BiSCountScore = Math.Round(playerBCS * Weights[5], 3);
            double roleScore = (healer || tank ? 0.2 : 0);
            bool correctSlot = item.Slot == "MAIN_HAND" || item.Slot.Contains("TRINKET");

            double priorityScore = 0;

            if (MaxParseForTrinketWeapon && correctSlot)
            {
                priorityScore = parseRatio - roleScore;
            }
            else
            {
                priorityScore = PerformanceScore +
                                ParseScore +
                                AttendanceScore +
                                ItemLevelScore +
                                DistributionScore +
                                BiSCountScore -
                                roleScore;
            }


            PriorityScore = Math.Round(priorityScore, 3);
        }

        private double ComputeItemUpgradeScore(PlayerModel player, ItemModel currItem)
        {
            int highestItemLevel = StaticVariables.CURRENT_HIGHEST_ITEMLEVEL;
            int lowestItemLevel = StaticVariables.CURRENT_LOWEST_ITEMLEVEL;

            string normalizedSlot = NormalizeSlot(currItem.Slot);
            var playerItemLevel = double.MaxValue;
            foreach (var item in player.Items)
            {
                if (item.Slot.Contains(normalizedSlot) && item.IsBiS != "Current")
                {
                    if (item.ItemLevel < playerItemLevel) playerItemLevel = item.ItemLevel;
                }
            }

            double numerator = currItem.ItemLevel - playerItemLevel;
            double denominator = highestItemLevel - lowestItemLevel;

            if (denominator <= 0) return 0;

            double normalized = Math.Clamp(numerator / denominator, 0, 1);
            return normalized;
        }

        private string NormalizeSlot(string slot)
        {
            if (slot.StartsWith("TRINKET")) return "TRINKET";
            if (slot.StartsWith("FINGER")) return "FINGER";
            return slot;
        }

        private double ComputeBiSLoadScore(PlayerModel player, IEnumerable<ItemModel> items)
        {
            double maxLoad = items.Count(i => i.BiSFor.Any(bp => bp.Player == player));
            if (maxLoad == 0)
                return 0;

            double totalScore = items.Sum(item =>
            {
                var index = item.BiSFor
                    .Select((bp, idx) => new { bp, idx })
                    .FirstOrDefault(x => x.bp.Player == player)?.idx;

                if (!index.HasValue)
                    return 0;

                double weight = 1.0 / (index.Value + 1);
                return weight;
            });

            return 1 - (totalScore / maxLoad);
        }


        private double ComputePerformance(List<PlayerModel> players)
        {
            double highestFightData = 0;
            foreach (var player in players)
            {
                if (player.AverageFightData > highestFightData) highestFightData = player.AverageFightData;
            }

            return Player.AverageFightData / highestFightData;
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged(string propertyName)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
