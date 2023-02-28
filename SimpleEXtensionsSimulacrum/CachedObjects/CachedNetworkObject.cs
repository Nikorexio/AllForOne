using DreamPoeBot.Loki.Game.GameData;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using AllForOne.SimpleEXtensionsSimulacrum.Positions;
using DreamPoeBot.Common;
using DreamPoeBot.Loki.Game.Objects;

namespace AllForOne.SimpleEXtensionsSimulacrum.CachedObjects
{
    public class CachedNetworkObject : CachedObject
    {
        public string Name { get; set; }
        public float Distance { get; set; }
        public string Metadata { get; set; }
        public string AnimatedPropertiesMetadata { get; set; }
        public Vector2i Position { get; set; }

        public CachedNetworkObject(string name, WalkablePosition position, float distance)
        : base(position)
        {
            Name = Object?.Name;
            //Position = position;
        }

        public CachedNetworkObject()
        {

        }

        public new NetworkObject Object => GetObject();
    }
}
