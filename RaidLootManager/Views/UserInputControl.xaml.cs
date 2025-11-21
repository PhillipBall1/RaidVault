using DotNetEnv;
using Microsoft.VisualBasic.FileIO;
using RaidLootManager.Data;
using RaidLootManager.Service;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace RaidLootManager.Views
{
    public partial class UserInputControl : UserControl
    {
        public bool TokensLoaded = false;
        public UserInputControl()
        {
            InitializeComponent();
            SetTokens();
            LoadSavedProperties();
        }

        private async void SetTokens()
        {
            Env.Load(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..\\..\\..\\.env"));
            string? blizzClientID = Environment.GetEnvironmentVariable("BLIZZ_CLIENT_ID");
            string? blizzClientSecret = Environment.GetEnvironmentVariable("BLIZZ_CLIENT_SECRET");
            string? wclClientID = Environment.GetEnvironmentVariable("WCL_CLIENT_ID");
            string? wclClientSecret = Environment.GetEnvironmentVariable("WCL_CLIENT_SECRET");

            if (blizzClientID == null || blizzClientSecret == null || wclClientID == null || wclClientSecret == null)
            {
                return;
            }
            await BlizzardAuth.SetAccessToken(blizzClientID, blizzClientSecret);
            await WCLAuth.SetAccessToken(wclClientID, wclClientSecret);

            TokensLoaded = true;
        }

        private async void LoadRaidGearButton_Click(object sender, RoutedEventArgs e)
        {
            if (!TokensLoaded) return;
            if (Window.GetWindow(this) is not MainWindow mainWindow) return;
           
            var wclReportTag = WCLReportTag.Text.Trim();
            var rankSet = GuildRanksTextBox.Text
                .Split(new[] { ',', ' ' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(r => int.TryParse(r, out var n) ? n : (int?)null)
                .Where(n => n.HasValue)
                .Select(n => n!.Value)
                .ToList();

            string realm = GuildNameTextBox.Text.Trim().Split('-')[1];
            string guild = GuildNameTextBox.Text.Trim().Split('-')[0];
            guild = guild.Replace(" ", "-");
            Dictionary<string, string> raiders = await BlizzardAuth.GetGuildRosterAsync(guild, realm, rankSet);
            DateTime startRange = DateTime.UtcNow.AddDays(-60);
            DateTime endRange = DateTime.UtcNow;
            var wclReports = new List<string>();
            if(WCLGuildID.Text != "")
            {
                wclReports = await WCLAuth.GetGuildReportsByDaysAsync(int.Parse(WCLGuildID.Text), startRange, endRange, wclReportTag);
            }
            
            double[] weights =
            {
                double.Parse(PerformanceWeightText.Text) / 100.0,
                double.Parse(ParseWeightText.Text) / 100.0,
                double.Parse(AttendanceWeightText.Text) / 100.0,
                double.Parse(ItemLevelWeightText.Text) / 100.0,
                double.Parse(DistributionWeightText.Text) / 100.0,
                double.Parse(BiSCountWeight.Text) / 100.0,
            };

            if (weights.Sum() != 1)
            {
                MessageBox.Show("Weights must add up to 100 " + weights.Sum());
                return;
            }
            SaveToProperties();
            mainWindow.CurrentView = new RaidGearDisplayControl(raiders, wclReports, guild, weights);
            mainWindow.DataContext = null;
            mainWindow.DataContext = mainWindow;
        }


        #region Load/Save
        private void LoadSavedProperties()
        {
            GuildNameTextBox.Text = Properties.Settings.Default.GuildName ?? string.Empty;
            GuildRanksTextBox.Text = Properties.Settings.Default.GuildRanks ?? string.Empty;
            WCLGuildID.Text = Properties.Settings.Default.Reports ?? string.Empty;

            PerformanceWeightText.Text = Properties.Settings.Default.PerformanceWeight.ToString();
            ParseWeightText.Text = Properties.Settings.Default.ParseWeight.ToString();
            AttendanceWeightText.Text = Properties.Settings.Default.AttendanceWeight.ToString();
            ItemLevelWeightText.Text = Properties.Settings.Default.ItemLevelWeight.ToString();
            DistributionWeightText.Text = Properties.Settings.Default.BisLineWeight.ToString();
            BiSCountWeight.Text = Properties.Settings.Default.BiSCountWeight.ToString();

            WCLReportTag.Text = Properties.Settings.Default.GuildTag;
        }

        private void SaveToProperties()
        {
            Properties.Settings.Default.GuildName = GuildNameTextBox.Text.Trim();
            Properties.Settings.Default.GuildRanks = GuildRanksTextBox.Text.Trim();
            Properties.Settings.Default.Reports = WCLGuildID.Text.Trim();

            Properties.Settings.Default.PerformanceWeight = int.Parse(PerformanceWeightText.Text);
            Properties.Settings.Default.ParseWeight = int.Parse(ParseWeightText.Text);
            Properties.Settings.Default.AttendanceWeight = int.Parse(AttendanceWeightText.Text);
            Properties.Settings.Default.ItemLevelWeight = int.Parse(ItemLevelWeightText.Text);
            Properties.Settings.Default.BisLineWeight = int.Parse(DistributionWeightText.Text);
            Properties.Settings.Default.BiSCountWeight = int.Parse(BiSCountWeight.Text);

            Properties.Settings.Default.GuildTag = WCLReportTag.Text.Trim();

            Properties.Settings.Default.Save();
        }
        #endregion
    }
}
