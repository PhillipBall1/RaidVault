using GongSolutions.Wpf.DragDrop;
using RaidLootManager.Data;
using RaidLootManager.Helper;
using RaidLootManager.Models;
using RaidLootManager.ViewModels;
using System.Collections;
using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace RaidLootManager.Views
{
    public partial class RaidGearDisplayControl : UserControl
    {
        public RaidGearDisplayViewModel ViewModel { get; }

        public RaidGearDisplayControl(Dictionary<string,string> raiders, List<string> reports, string guildName, double[] weights)
        {
            InitializeComponent();
            PlayerDisplayGrid.Visibility = Visibility.Collapsed;
            ItemDisplayGrid.Visibility = Visibility.Collapsed;
            ViewModel = new RaidGearDisplayViewModel(raiders, reports, guildName, weights);
            DataContext = ViewModel;
            Loaded += async (_, __) => await ViewModel.LoadDataAsync();
        }

        private void RecalculateUntilStable()
        {
            const int maxIterations = 1000;
            const double threshold = 0.002;

            var allItems = ViewModel.AllItems.ToList();
            var allPlayers = ViewModel.players;

            int iterationCount = 0;

            for (int iteration = 0; iteration < maxIterations; iteration++)
            {
                bool changed = false;
                iterationCount = iteration + 1;

                foreach (var item in allItems)
                {
                    var newlyEligible = BestInSlot.PlayersItemIsBiSFor(allPlayers, item);
                    if (item.BiSFor == null || item.BiSFor.Count == 0)
                        continue;

                    int count = item.BiSFor.Count;
                    double[] before = new double[count];
                    for (int i = 0; i < count; i++)
                        before[i] = item.BiSFor[i].PriorityScore;

                    foreach (var bisPlayer in item.BiSFor)
                    {
                        bisPlayer.CalculatePlayerPrioOnItem(allItems, newlyEligible, allPlayers);
                    }

                    double[] after = new double[count];
                    for (int i = 0; i < count; i++)
                        after[i] = item.BiSFor[i].PriorityScore;

                    item.SortBiSFor();

                    for (int i = 0; i < count; i++)
                    {
                        if (Math.Abs(before[i] - after[i]) > threshold)
                        {
                            changed = true;
                            break;
                        }
                    }
                }

                if (!changed)
                    break;
            }
        }


        private void SortBiSListsByPriority()
        {
            foreach (var item in ViewModel.AllItems)
            {
                var view = CollectionViewSource.GetDefaultView(item.BiSFor);
                if (view == null) continue;

                view.SortDescriptions.Clear();
                view.SortDescriptions.Add(new SortDescription(nameof(BiSPlayer.PriorityScore), ListSortDirection.Descending));
                view.Refresh();
            }
        }

        public void RefreshPrios_Click(object sender, RoutedEventArgs e)
        {
            Overlay.Visibility = Visibility.Visible;
            RecalculateUntilStable();
            SortBiSListsByPriority();
            CollectionViewSource.GetDefaultView(ViewModel.AllItems)?.Refresh();
            Overlay.Visibility = Visibility.Collapsed;
        }

        public void ExportBiSPlayerCSV_Click(object sender, RoutedEventArgs e)
        {
            List<ItemExportModel> exportList = new List<ItemExportModel>();
            foreach (var item in ViewModel.AllItems)
            {
                for (int i = 0; i < item.BiSFor.Count; i++)
                {
                    var bisPlayer = item.BiSFor[i];
                    ItemExportModel itemExport = new ItemExportModel
                    {
                        MemberName = bisPlayer.Player.Name,
                        CharacterName = bisPlayer.Player.Name,
                        SortOrder = i + 1,
                        ItemId = item.Id,
                    };
                    exportList.Add(itemExport);
                }
            }
            var sorted = exportList.OrderBy(e => e.CharacterName).ThenBy(e => e.SortOrder).ToList();
            string exportString = GargulHelper.BuildGargulExportString(exportList);
            var exportWindow = new ExportWindow(exportString);
            exportWindow.Owner = Application.Current.MainWindow;
            exportWindow.ShowDialog();
        }

        public void LoadUserControl_Click(object sender, RoutedEventArgs e)
        {
            if (Window.GetWindow(this) is MainWindow mainWindow)
            {
                mainWindow.CurrentView = new UserInputControl();

                mainWindow.DataContext = null;
                mainWindow.DataContext = mainWindow;
            }
        }

        private void ShowItems_Click(object sender, RoutedEventArgs e)
        {
            LandingPanel.Visibility = Visibility.Collapsed;

            ItemDisplayGrid.Visibility = Visibility.Visible;
        }

        private void ShowPlayers_Click(object sender, RoutedEventArgs e)
        {
            LandingPanel.Visibility = Visibility.Collapsed;

            PlayerDisplayGrid.Visibility = Visibility.Visible;
        }

        private void ShowLanding_Click(object sender, RoutedEventArgs e)
        {
            LandingPanel.Visibility = Visibility.Visible;

            PlayerDisplayGrid.Visibility = Visibility.Collapsed;
            ItemDisplayGrid.Visibility = Visibility.Collapsed;
        }
    }
}
