using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace RaidLootManager.Converters
{
    public class ClassColorConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            string cls = value as string ?? "";
            return cls switch
            {
                "Hunter" => new SolidColorBrush(Color.FromRgb(171, 212, 115)),
                "Druid" => new SolidColorBrush(Color.FromRgb(240, 125, 11)),
                "Mage" => new SolidColorBrush(Color.FromRgb(104, 204, 240)),
                "Death Knight" => new SolidColorBrush(Color.FromRgb(184, 26, 59)),
                "Monk" => new SolidColorBrush(Color.FromRgb(0, 239, 152)),
                "Paladin" => new SolidColorBrush(Color.FromRgb(220, 122, 186)),
                "Shaman" => new SolidColorBrush(Color.FromRgb(36, 89, 239)),
                "Priest" => new SolidColorBrush(Color.FromRgb(235, 235, 235)),
                "Rogue" => new SolidColorBrush(Color.FromRgb(189, 183, 91)),
                "Warrior" => new SolidColorBrush(Color.FromRgb(199, 156, 110)),
                "Warlock" => new SolidColorBrush(Color.FromRgb(129, 114, 188)),
                _ => new SolidColorBrush(Color.FromRgb(150, 150, 150))
            };
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }
}
