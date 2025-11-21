using RaidLootManager.Helper;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RaidLootManager.Models
{
    public class PlayerModel : INotifyPropertyChanged
    {
        public int Id { get; set; }
        public string? Name { get; set; }
        public string? Realm { get; set; }
        public string? PlayerClass { get; set; }
        public string? Spec { get; set; }
        public float Attendance { get; set; }
        public double AverageItemLevel { get; set; }
        public double BestParse { get; set; }
        public string? GearProficiency { get; set; }
        public int FightCount { get; set; }
        public double OverallFightData { get; set; }
        public double AverageFightData { get; set; }

        [JsonIgnore]
        public List<ItemModel> Items { get; set; } = new List<ItemModel>();
        public int BiSItemCount { get; set; }
        [JsonIgnore]
        public List<LogModel> Logs { get; set; } = new List<LogModel>();
        [JsonIgnore]
        public ObservableCollection<BossGroup>? BossGroups { get; set; }

        public event PropertyChangedEventHandler? PropertyChanged;

        private bool _isSelected;
        public bool IsSelected
        {
            get => _isSelected;
            set
            {
                if (_isSelected != value)
                {
                    _isSelected = value;
                    OnPropertyChanged(nameof(IsSelected));
                }
            }
        }

        private void OnPropertyChanged([CallerMemberName] string name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    public class LogModel
    {
        public string? Title { get; set; }
        public DateTime Date { get; set; }
        public List<FightModel> Fights { get; set; } = new();
    }

    public class FightModel
    {
        public string? ReportID { get; set; }
        public string? Encounter { get; set; }
        public DateTime FightDate { get; set; }
        public double DPS { get; set; }
        public double HPS { get; set; }
        public int Deaths { get; set; }
        public double Percentile { get; set; }
        public string? Role { get; set; }
    }
}
