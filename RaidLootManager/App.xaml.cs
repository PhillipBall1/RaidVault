using DotNetEnv;
using RaidLootManager.Views;
using System;
using System.Configuration;
using System.Data;
using System.Globalization;
using System.Windows;
using RaidLootManager.Helper;
using RaidLootManager.Service;

namespace RaidLootManager
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            BlizzardAuth.ItemCache = ItemCacheHelper.LoadCache();
            BlizzardAuth.EncounterCache = EncounterCacheHelper.LoadCache();
            WCLAuth.LoadCacheFromDisk();
        }
        protected override void OnExit(ExitEventArgs e)
        {
            ItemCacheHelper.SaveCache(BlizzardAuth.ItemCache);
            EncounterCacheHelper.SaveCache(BlizzardAuth.EncounterCache);
            WCLAuth.SaveCacheToDisk();
            base.OnExit(e);
        }

    }

}
