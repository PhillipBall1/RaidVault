using OxyPlot;
using OxyPlot.Axes;
using OxyPlot.Series;
using RaidLootManager.Models;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;

namespace RaidLootManager.Helper
{
    public class BossGroup : INotifyPropertyChanged
    {
        public string Encounter { get; set; }
        public ObservableCollection<FightModel> Fights { get; set; } = new();

        private GraphHelper _graphHelper = new GraphHelper();
        public GraphHelper GraphHelper
        {
            get => _graphHelper;
            set
            {
                if (_graphHelper == value) return;
                _graphHelper = value;
                OnPropertyChanged(nameof(GraphHelper));
                OnPropertyChanged(nameof(PlotModel));
            }
        }

        public PlotModel PlotModel => GraphHelper.PlotModel;

        public void BuildPlotMulti(List<FightModel> mainFights,string playerClass,IEnumerable<(string PlayerName, string PlayerClass, List<FightModel> Fights)> others)
        {
            GraphHelper.BuildPlotMulti(Encounter, mainFights, playerClass, others);
            OnPropertyChanged(nameof(PlotModel));
        }


        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged(string propertyName) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
