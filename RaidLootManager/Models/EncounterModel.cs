using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace RaidLootManager.Models
{
    public class EncounterModel
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public ObservableCollection<ItemModel> BossDrops {  get; set; }
    }
}
