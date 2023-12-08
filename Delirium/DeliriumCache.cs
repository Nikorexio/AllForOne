using System.Collections.Generic;
using System.Linq;
using DreamPoeBot.Common;
using DreamPoeBot.Loki.Bot.Pathfinding;
using DreamPoeBot.Loki.Common;
using DreamPoeBot.Loki.Game;
using DreamPoeBot.Loki.Game.GameData;
using DreamPoeBot.Loki.Game.Objects;
using log4net;

namespace AllForOne.Delirium
{
	public class DeliriumCache
	{
		private static readonly ILog Log = Logger.GetLoggerInstanceForType();

		public static int ValidateDistance = 75;

		public bool IsValid { get; private set; }

		public int Id { get; }

		public Vector2i Position { get; }

		public Vector2i WalkablePosition { get; }

        public NetworkObject NetworkObject => LokiPoe.ObjectManager.GetObjectByMetadata("Metadata/MiscellaneousObjects/Affliction/AfflictionInitiator");

        //public AflictionInitiator NetworkObject => LokiPoe.ObjectManager.GetObjectById<AflictionInitiator>(Id);

        public bool? Activate { get; set; }

		public DeliriumCache(NetworkObject deliriumInitiator)
		{
			Id = deliriumInitiator.Id;
			Position = deliriumInitiator.Position;
			WalkablePosition = ExilePather.FastWalkablePositionFor(deliriumInitiator);
            IsValid = true;

			Log.InfoFormat("[MonolithCache] {0} {1}", Id, WalkablePosition);
		}

		public void Update(NetworkObject deliriumInitiator)
		{
			// Nothing to do here
		}

		public void Validate()
		{
			if (!IsValid)
				return;
            // If we're in spawning range of the monolith, but it no longer exists or is not a Monolith object, it's no longer valid.
			if (LokiPoe.MyPosition.Distance(Position) <= ValidateDistance)
			{
                var deliriumInitiator = NetworkObject;
                if (deliriumInitiator == null)
				{
					Log.InfoFormat("[DeliriumCache::Validate] The Initiator [{0}] is no longer valid because it does not exist.", Id);
					IsValid = false;
				}
				//else
				//{
				//	//if (!deliriumInitiator.IsTargetable)
				//	//{
				//	//	Log.InfoFormat("[DeliriumCache::Validate] The Initiator [{0}] is no longer valid because it is not targetable.", Id);
				//	//	IsValid = false;
				//	//}
				//}
			}
		}
	}
}