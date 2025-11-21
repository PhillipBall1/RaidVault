using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace RaidLootManager.Converters
{
    public class ClassPastelBackgroundConverter : IValueConverter
    {
        // factor 0.0 = original color, 1.0 = pure white
        private static Color ToPastel(Color c, double lightenFactor = 0.8)
        {
            byte r = (byte)(c.R + (255 - c.R) * lightenFactor);
            byte g = (byte)(c.G + (255 - c.G) * lightenFactor);
            byte b = (byte)(c.B + (255 - c.B) * lightenFactor);
            return Color.FromRgb(r, g, b);
        }

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            string cls = value as string ?? "";

            Color baseColor = cls switch
            {
                "Hunter" => Color.FromRgb(171, 212, 115),
                "Druid" => Color.FromRgb(240, 125, 11),
                "Mage" => Color.FromRgb(104, 204, 240),
                "Death Knight" => Color.FromRgb(184, 26, 59),
                "Monk" => Color.FromRgb(0, 239, 152),
                "Paladin" => Color.FromRgb(220, 122, 186),
                "Shaman" => Color.FromRgb(36, 89, 239),
                "Priest" => Color.FromRgb(230, 230, 230),
                "Rogue" => Color.FromRgb(189, 183, 91),
                "Warrior" => Color.FromRgb(199, 156, 110),
                "Warlock" => Color.FromRgb(129, 114, 188),
                _ => Color.FromRgb(150, 150, 150)
            };

            return new SolidColorBrush(ToPastel(baseColor));
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }
}
