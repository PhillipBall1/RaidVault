using OxyPlot;
using OxyPlot.Axes;
using OxyPlot.Legends;
using OxyPlot.Series;
using RaidLootManager.Models;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows.Media;

namespace RaidLootManager.Helper
{
    public class GraphHelper
    {
        public PlotModel PlotModel { get; private set; } = new PlotModel();

        public void BuildPlotMulti(string title, List<FightModel> mainFights, string mainClass, IEnumerable<(string PlayerName, string PlayerClass, List<FightModel> Fights)> others)
        {
            PlotModel.Series.Clear();
            PlotModel.Axes.Clear();
            PlotModel.Title = title;
            PlotModel.Background = OxyColor.Parse("#222222");
            PlotModel.PlotAreaBorderColor = OxyColors.Transparent;
            PlotModel.IsLegendVisible = true;
            PlotModel.Legends.Add(new Legend
            {
                LegendPosition = LegendPosition.TopLeft,
                LegendOrientation = LegendOrientation.Horizontal,
                LegendTextColor = OxyColors.White,
                LegendBackground = OxyColor.Parse("#444444"),
                LegendFontSize = 14,
                LegendFontWeight = FontWeights.Bold
            });

            PlotModel.Axes.Add(new DateTimeAxis
            {
                Position = AxisPosition.Bottom,
                StringFormat = "MM/dd",
                MajorGridlineStyle = LineStyle.Dash,
                MajorGridlineColor = OxyColor.FromRgb(200, 200, 200),
                MinorGridlineStyle = LineStyle.None,
                IsZoomEnabled = false,
                IsPanEnabled = false
            });
            PlotModel.Axes.Add(new LinearAxis
            {
                Position = AxisPosition.Left,
                MajorGridlineStyle = LineStyle.Dash,
                MajorGridlineColor = OxyColor.FromRgb(200, 200, 200),
                MinorGridlineStyle = LineStyle.None,
                StringFormat = "N0",
                IsZoomEnabled = false,
                IsPanEnabled = false
            });

            AddSeries(mainFights, "Player", mainClass, true);
            var colorChange = new Dictionary<string, double>
            {
                [mainClass] = 0.0
            };
            foreach (var other in others)
            {
                colorChange[other.PlayerClass] =
                    colorChange.TryGetValue(other.PlayerClass, out var current)
                        ? current + 0.2
                        : 0.2;

                AddSeries(other.Fights,
                          other.PlayerName,
                          other.PlayerClass,
                          false,
                          colorChange[other.PlayerClass]);
            }

            PlotModel.InvalidatePlot(true);
        }

        private void AddSeries(List<FightModel> fights, string title, string cls,bool thick, double colorChange = 0.0)
        {
            var baseColor = ClassColorHelper.GetPastelColor(cls);
            var finalColor = Math.Abs(colorChange) > double.Epsilon
                ? ClassColorHelper.GetPastelColor(cls, colorChange)
                : baseColor;

            var line = new LineSeries
            {
                Title = title,
                MarkerType = MarkerType.Circle,
                MarkerSize = 6,
                StrokeThickness = thick ? 4 : 4,
                Color = finalColor,
                MarkerStroke = finalColor
            };

            var deaths = new ScatterSeries
            {
                MarkerType = MarkerType.Cross,
                MarkerSize = 8,
                MarkerStroke = OxyColors.Black,
                MarkerFill = OxyColors.Black
            };

            foreach (var f in fights.OrderBy(f => f.FightDate))
            {
                double val = Math.Max(f.DPS, f.HPS);
                line.Points.Add(new DataPoint(DateTimeAxis.ToDouble(f.FightDate), val));
                if (f.Deaths > 0)
                    deaths.Points.Add(new ScatterPoint(DateTimeAxis.ToDouble(f.FightDate), val));
            }

            PlotModel.Series.Add(line);
            PlotModel.Series.Add(deaths);
        }


        public void BuildPlot(string title, List<FightModel> mainFights, string playerClass, List<FightModel>? compareFights = null, string compareClass = null)
        {
            // Clear previous content
            PlotModel.Series.Clear();
            PlotModel.Axes.Clear();

            // General styling
            PlotModel.Title = title;
            PlotModel.Background = OxyColor.FromRgb(242, 242, 242);
            PlotModel.PlotAreaBorderColor = OxyColors.Transparent;
            PlotModel.IsLegendVisible = true;
            PlotModel.Legends.Add(new Legend
            {
                LegendPosition = LegendPosition.TopLeft,
                LegendOrientation = LegendOrientation.Horizontal,
                LegendTitleColor = OxyColors.Black,
                LegendTextColor = OxyColors.Black,
                LegendBackground = OxyColor.FromRgb(230, 230, 230),
                LegendFontSize = 14,
                LegendFontWeight = FontWeights.Bold,
                LegendSymbolLength = 20
            });


            // Axes
            PlotModel.Axes.Add(new DateTimeAxis
            {
                Position = AxisPosition.Bottom,
                StringFormat = "MM/dd",
                MajorGridlineStyle = LineStyle.Solid,
                MajorGridlineColor = OxyColor.FromRgb(220, 220, 220),
                MinorGridlineStyle = LineStyle.Dot,
                MinorGridlineColor = OxyColor.FromRgb(230, 230, 230),
                AxislineColor = OxyColors.Transparent,
                AxislineThickness = 0,
                MajorTickSize = 6,
                MinorTickSize = 3,
                IsZoomEnabled = false,
                IsPanEnabled = false
            });

            PlotModel.Axes.Add(new LinearAxis
            {
                Position = AxisPosition.Left,
                MajorGridlineStyle = LineStyle.Solid,
                MajorGridlineColor = OxyColor.FromRgb(220, 220, 220),
                MinorGridlineStyle = LineStyle.Dot,
                MinorGridlineColor = OxyColor.FromRgb(230, 230, 230),
                AxislineColor = OxyColors.Transparent,
                AxislineThickness = 0,
                StringFormat = "N0",
                MajorTickSize = 6,
                MinorTickSize = 3,
                IsZoomEnabled = false,
                IsPanEnabled = false
            });

            // Main player series
            var mainSeries = new LineSeries
            {
                Title = "Player",
                MarkerType = MarkerType.Circle,
                MarkerSize = 6,
                Color = ClassColorHelper.GetPastelColor(playerClass),
                StrokeThickness = 3,
                MarkerStroke = ClassColorHelper.GetPastelColor(playerClass)
            };

            var deathMarkers = new ScatterSeries
            {
                MarkerType = MarkerType.Cross,
                MarkerSize = 8,
                MarkerStroke = OxyColors.Black,
                MarkerFill = OxyColors.Black
            };

            foreach (var fight in mainFights.OrderBy(f => f.FightDate))
            {
                double value = Math.Max(fight.DPS, fight.HPS);
                mainSeries.Points.Add(new DataPoint(DateTimeAxis.ToDouble(fight.FightDate), value));

                if (fight.Deaths > 0)
                    deathMarkers.Points.Add(new ScatterPoint(DateTimeAxis.ToDouble(fight.FightDate), value));
            }

            PlotModel.Series.Add(mainSeries);
            PlotModel.Series.Add(deathMarkers);

            // Compare player series
            if (compareFights != null && compareFights.Count > 0)
            {
                var compareSeries = new LineSeries
                {
                    Title = "Compare",
                    MarkerType = MarkerType.Circle,
                    MarkerSize = 6,
                    StrokeThickness = 3,
                    MarkerStroke = (compareClass == playerClass
                        ? ClassColorHelper.GetPastelColorLighter(compareClass)
                        : ClassColorHelper.GetPastelColor(compareClass)),
                    Color = compareClass == playerClass
                        ? ClassColorHelper.GetPastelColorLighter(compareClass)
                        : ClassColorHelper.GetPastelColor(compareClass)
                };

                var deathMarkersCompare = new ScatterSeries
                {
                    MarkerType = MarkerType.Cross,
                    MarkerSize = 8,
                    MarkerStroke = OxyColors.Black,
                    MarkerFill = OxyColors.Black
                };

                foreach (var fight in compareFights.OrderBy(f => f.FightDate))
                {
                    double value = Math.Max(fight.DPS, fight.HPS);

                    compareSeries.Points.Add(new DataPoint(DateTimeAxis.ToDouble(fight.FightDate), value));

                    if (fight.Deaths > 0)
                        deathMarkersCompare.Points.Add(new ScatterPoint(DateTimeAxis.ToDouble(fight.FightDate), value));
                }

                PlotModel.Series.Add(compareSeries);
                PlotModel.Series.Add(deathMarkersCompare);
            }

            PlotModel.InvalidatePlot(true);
        }
        public static class ClassColorHelper
        {
            public static OxyColor GetPastelColor(string cls, double factor = 0.01)
            {
                Color baseColor = cls switch
                {
                    "Hunter" => Color.FromRgb(171, 212, 115),
                    "Druid" => Color.FromRgb(240, 125, 11),
                    "Mage" => Color.FromRgb(104, 204, 240),
                    "Death Knight" => Color.FromRgb(184, 26, 59),
                    "Monk" => Color.FromRgb(0, 239, 152),
                    "Paladin" => Color.FromRgb(220, 122, 186),
                    "Shaman" => Color.FromRgb(36, 89, 239),
                    "Priest" => Color.FromRgb(220, 220, 220),
                    "Rogue" => Color.FromRgb(189, 183, 91),
                    "Warrior" => Color.FromRgb(199, 156, 110),
                    "Warlock" => Color.FromRgb(129, 114, 188),
                    "Death" => Color.FromRgb(0, 255, 255),
                    _ => Color.FromRgb(150, 150, 150)
                };

                byte r = (byte)(baseColor.R + (255 - baseColor.R) * factor);
                byte g = (byte)(baseColor.G + (255 - baseColor.G) * factor);
                byte b = (byte)(baseColor.B + (255 - baseColor.B) * factor);

                return OxyColor.FromRgb(r, g, b);
            }
            public static OxyColor GetPastelColorLighter(string cls)
            {
                Color baseColor = cls switch
                {
                    "Hunter" => Color.FromRgb(171, 212, 115),
                    "Druid" => Color.FromRgb(240, 125, 11),
                    "Mage" => Color.FromRgb(104, 204, 240),
                    "Death Knight" => Color.FromRgb(184, 26, 59),
                    "Monk" => Color.FromRgb(0, 239, 152),
                    "Paladin" => Color.FromRgb(220, 122, 186),
                    "Shaman" => Color.FromRgb(36, 89, 239),
                    "Priest" => Color.FromRgb(190, 190, 190),
                    "Rogue" => Color.FromRgb(189, 183, 91),
                    "Warrior" => Color.FromRgb(199, 156, 110),
                    "Warlock" => Color.FromRgb(129, 114, 188),
                    _ => Color.FromRgb(150, 150, 150)
                };

                // lighten factor to pastel
                double factor = 0.5;
                byte r = (byte)(baseColor.R + (255 - baseColor.R) * factor);
                byte g = (byte)(baseColor.G + (255 - baseColor.G) * factor);
                byte b = (byte)(baseColor.B + (255 - baseColor.B) * factor);

                return OxyColor.FromRgb(r, g, b);
            }
        }
    }
}
