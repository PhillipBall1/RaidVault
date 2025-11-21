using System;
using System.Globalization;
using System.Windows.Data;

namespace RaidLootManager.Converters
{
    public class DPSHPSConverter : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            if (values.Length < 2) return null;

            double dps = values[0] as double? ?? 0;
            double hps = values[1] as double? ?? 0;

            return dps >= hps ? $"DPS: {dps:N0}" : $"HPS: {hps:N0}";
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
