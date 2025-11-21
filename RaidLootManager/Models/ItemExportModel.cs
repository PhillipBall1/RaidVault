using System;

namespace RaidLootManager.Models
{
    public class ItemExportModel
    {
        public string MemberName { get; set; }
        public string CharacterName { get; set; }
        public int SortOrder { get; set; }
        public int ItemId { get; set; }
    }
}

