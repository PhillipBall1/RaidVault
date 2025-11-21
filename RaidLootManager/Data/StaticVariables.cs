using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RaidLootManager.Data
{
    public static class StaticVariables
    {
        public static int CURRENT_TIER_ITEMLEVEL = 509;
        public static int CURRENT_HIGHEST_ITEMLEVEL = 516;
        public static int CURRENT_LOWEST_ITEMLEVEL = 483;

        public static double MAX_DPS_FIGHT = 500000;
        public static string TIER_HELM_NAME = "Helm";
        public static string TIER_SHOULDER_NAME = "Shoulders";
        public static string TIER_CHEST_NAME = "Chest";
        public static string TIER_LEGS_NAME = "Leggings";
        public static string TIER_GLOVES_NAME = "Gauntlets";

        public static List<string> IGNORE_FIGHTS = new List<string> 
        {
            "Garalon",
            "Amber-Shaper Un'sok",
            "Wind Lord Mel'jarak",
            "Sha of Fear",
            "Will of the Emperor"
        };

        public static List<string> ACCEPTABLE_ENCOUNTERS = new List<string>
        {
            "Heart of Fear",
            "Terrace of Endless Spring",
            "Throne of Thunder",
            "Mogu'shan Vaults",
            "Siege of Orgrimmar"
        };

        public static List<int> ENCOUNTER_IDS = new List<int>
        {
            677, 679, 682, 687, 689, 726, //MSV
            744, 737, 713, 741, 743, 745, //HoF
            683, 742, 729, 709,           //ToES
        };

        public static List<string> TANK_CLASS_SPEC = new List<string>
        {
            "Death Knight_Blood",
            "Monk_Brewmaster",
            "Warrior_Protection",
            "Paladin_Protection",
            "Druid_Guardian",
        };

        public static List<string> HEALER_CLASS_SPEC = new List<string>
        {
            "Paladin_Holy",
            "Priest_Holy",
            "Priest_Discipline",
            "Shaman_Restoration",
            "Druid_Restoration",
            "Monk_Mistweaver",
        };
    }
}
