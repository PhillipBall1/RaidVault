using RaidLootManager.Views;
using System;
using System.Windows;

namespace RaidLootManager.Service
{
    public static class CrashService
    {
        public static void TakeUserBack(string? message = null)
        {
            Application.Current.Dispatcher.Invoke(() =>
            {
                if (!string.IsNullOrWhiteSpace(message))
                {
                    MessageBox.Show(message,
                                    "RaidLootManager",
                                    MessageBoxButton.OK,
                                    MessageBoxImage.Error);
                }

                if (Application.Current.MainWindow is MainWindow main)
                {
                    main.CurrentView = new UserInputControl();
                }
            });
        }
    }
}
