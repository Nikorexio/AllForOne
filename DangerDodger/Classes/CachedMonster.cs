using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using DreamPoeBot.Common;
using DreamPoeBot.Loki.Game.GameData;

namespace DangerDodger.Classes
{
    class CachedMonster : CachedNetworkObject
    {
        public Rarity Rarity { get; set; }
        public string MonsterTypeMetadata { get; set; }
        public string currentSkillName { get; set; }
        public Vector2i currentSkillDestination { get; set; }
        public bool hasAuraMonsterCannotDie { get; set; }
        public bool hasSkillSuicideExplosion { get; set; }
    }
}
