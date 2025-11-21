using RaidLootManager.Data;
using RaidLootManager.Helper;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using System.Windows.Media;

namespace RaidLootManager.Models
{
    public class ItemModel
    {
        public int Id { get; set; }
        public string? Name { get; set; }
        public int ItemLevel { get; set; }
        public string? IconPath { get; set; }

        [JsonIgnore]
        public ImageSource? Icon { get; set; }
        public string? Slot { get; set; }
        public bool IsSetPiece { get; set; }
        public string IsBiS { get; set; }
        public string? ArmorType { get; set; }
        public bool FullyUpgraded { get; set; }
        public string? MainStat { get; set; }
        public ObservableCollection<BiSPlayer> BiSFor { get; set; } = new();
        public string? Token { get; set; }
        public string? Source { get; set; }

        public void SortBiSFor()
        {
            if (BiSFor == null || BiSFor.Count == 0)
                return;

            var sorted = BiSFor.OrderByDescending(b => b.PriorityScore).ToList();

            BiSFor.Clear();
            foreach (var bisPlayer in sorted)
                BiSFor.Add(bisPlayer);
        }
    }
}
