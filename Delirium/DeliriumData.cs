using System.Collections.Generic;
using System.Linq;
using AllForOne.SimpleEXtensions;
using DreamPoeBot.Loki.Bot;
using DreamPoeBot.Loki.Game;
using DreamPoeBot.Loki.Game.Objects;

namespace AllForOne.Delirium
{
	public class DeliriumData : AreaData
	{
		private readonly Dictionary<int, DeliriumCache> _initiators = new Dictionary<int, DeliriumCache>();

		public DeliriumData(uint hash)
			: base(hash)
		{
		}

		public override void Start(bool isActive)
		{
			// Reset the cached settings check, in case the user updated settings.
			// We run this whether or not we're in the area the data exists.
			foreach (var kvp in _initiators)
			{
				kvp.Value.Activate = null;
			}

			// If we're not in the current area, don't do anything else for now.
			if (!isActive)
				return;

			// TODO: Any Start logic
		}

		public override void Tick(bool isActive)
		{
			// If we're not in the current area, don't do anything for now.
			if (!isActive)
				return;

			// Update currently seen monoliths, but not the mini ones.
			var initiator = LokiPoe.ObjectManager.GetObjectByMetadata("Metadata/MiscellaneousObjects/Affliction/AfflictionInitiator");
            DeliriumCache cache;
            if (initiator != null)
            {
                if (!_initiators.TryGetValue(initiator.Id, out cache))
                {
                    cache = new DeliriumCache(initiator);
                    _initiators.Add(initiator.Id, cache);
                }

                cache.Update(initiator);
                // Validate all cached monoliths.
                foreach (var kvp in _initiators)
                {
                    kvp.Value.Validate();
                }
            }
            //         foreach (var kvp in _initiators)
			//         {
			//             GlobalLog.Error(kvp.Value.Activate);
			//         }
		}

		public override void Stop(bool isActive)
		{
			// If we're not in the current area, don't do anything for now.
			if (!isActive)
				return;

			// TODO: Any Stop logic
		}

		/// <summary>
		/// Returns a list of currently cached monoliths.
		/// </summary>
		public IEnumerable<DeliriumCache> Delirium => _initiators.Select(kvp => kvp.Value).ToList();
	}
}