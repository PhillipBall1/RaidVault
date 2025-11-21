using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace RaidLootManager.Converters
{
    public class ParseToColorConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is double parse)
            {
                if (parse <= 24) return Brushes.Gray;
                if (parse <= 49) return Brushes.Green;
                if (parse <= 74) return Brushes.Blue;
                if (parse <= 94) return Brushes.Purple;
                if (parse <= 98) return Brushes.Orange;
                if (parse == 99) return Brushes.Pink;
                if (parse == 100) return Brushes.Yellow;
            }
            return Brushes.Black; // fallback
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

}
