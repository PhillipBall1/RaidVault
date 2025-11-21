using OxyPlot;
using RaidLootManager.Helper;
using RaidLootManager.Models;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace RaidLootManager.Views
{
    public partial class RaidLogsControl : UserControl
    {
        public RaidLogsControl()
        {
            InitializeComponent();
            Loaded += (s, e) => AttachPlayerHandlers(PlayersSource);
        }

        #region Dependency Properties
        public IEnumerable<PlayerModel> PlayersSource
        {
            get => (IEnumerable<PlayerModel>)GetValue(PlayersSourceProperty);
            set => SetValue(PlayersSourceProperty, value);
        }

        public static readonly DependencyProperty PlayersSourceProperty =
            DependencyProperty.Register(
                nameof(PlayersSource),
                typeof(IEnumerable<PlayerModel>),
                typeof(RaidLogsControl),
                new PropertyMetadata(null, OnPlayersSourceChanged));

        private static void OnPlayersSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var control = (RaidLogsControl)d;
            control.DetachPlayerHandlers(e.OldValue as IEnumerable<PlayerModel>);
            control.AttachPlayerHandlers(e.NewValue as IEnumerable<PlayerModel>);
        }

        public PlayerModel Player
        {
            get => (PlayerModel)GetValue(PlayerProperty);
            set => SetValue(PlayerProperty, value);
        }
        public static readonly DependencyProperty PlayerProperty =
            DependencyProperty.Register(nameof(Player), typeof(PlayerModel),
                typeof(RaidLogsControl),
                new PropertyMetadata(null, OnPlayerChanged));

        private static void OnPlayerChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((RaidLogsControl)d).BuildBossGroups();
        }

        public BossGroup SelectedBoss
        {
            get => (BossGroup)GetValue(SelectedBossProperty);
            set => SetValue(SelectedBossProperty, value);
        }
        public static readonly DependencyProperty SelectedBossProperty =
            DependencyProperty.Register(nameof(SelectedBoss), typeof(BossGroup),
                typeof(RaidLogsControl),
                new PropertyMetadata(null, OnSelectedBossChanged));

        private static void OnSelectedBossChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((RaidLogsControl)d).UpdatePlot();
        }
        #endregion

        // === subscription helpers ===
        private void AttachPlayerHandlers(IEnumerable<PlayerModel> players)
        {
            if (players == null) return;

            if (players is INotifyCollectionChanged coll)
                coll.CollectionChanged += Players_CollectionChanged;

            foreach (var p in players.OfType<INotifyPropertyChanged>())
                p.PropertyChanged += Player_PropertyChanged;
        }

        private void DetachPlayerHandlers(IEnumerable<PlayerModel> players)
        {
            if (players == null) return;

            if (players is INotifyCollectionChanged coll)
                coll.CollectionChanged -= Players_CollectionChanged;

            foreach (var p in players.OfType<INotifyPropertyChanged>())
                p.PropertyChanged -= Player_PropertyChanged;
        }

        private void Players_CollectionChanged(object sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.NewItems != null)
                foreach (PlayerModel p in e.NewItems.OfType<INotifyPropertyChanged>())
                    p.PropertyChanged += Player_PropertyChanged;

            if (e.OldItems != null)
                foreach (PlayerModel p in e.OldItems.OfType<INotifyPropertyChanged>())
                    p.PropertyChanged -= Player_PropertyChanged;
        }

        private void Player_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(PlayerModel.IsSelected))
                UpdatePlot();
        }

        // === existing logic ===
        private void BuildBossGroups()
        {
            if (Player == null) return;

            var groups = Player.Logs
                .SelectMany(l => l.Fights)
                .GroupBy(f => f.Encounter)
                .Select(g => new BossGroup
                {
                    Encounter = g.Key,
                    Fights = new ObservableCollection<FightModel>(g.OrderBy(f => f.FightDate))
                });

            Player.BossGroups = new ObservableCollection<BossGroup>(groups);
            SelectedBoss = Player.BossGroups.FirstOrDefault();
        }

        private void UpdatePlot()
        {
            if (SelectedBoss == null || Player == null || PlayersSource == null) return;

            var boss = SelectedBoss;
            var mainFights = boss.Fights.ToList();

            var others = PlayersSource
                .Where(p => p.IsSelected && p != Player)
                .Select(p =>
                {
                    if (p.BossGroups == null)
                    {
                        var groups = p.Logs
                            .SelectMany(l => l.Fights)
                            .GroupBy(f => f.Encounter)
                            .Select(g => new BossGroup
                            {
                                Encounter = g.Key,
                                Fights = new ObservableCollection<FightModel>(g.OrderBy(f => f.FightDate))
                            });
                        p.BossGroups = new ObservableCollection<BossGroup>(groups);
                    }

                    var grp = p.BossGroups.FirstOrDefault(b => b.Encounter == boss.Encounter);
                    return grp == null ? default : (p.Name, p.PlayerClass, grp.Fights.ToList());
                })
                .Where(x => x != default)
                .ToList();

            boss.BuildPlotMulti(mainFights, Player.PlayerClass, others);
        }
    }
}
