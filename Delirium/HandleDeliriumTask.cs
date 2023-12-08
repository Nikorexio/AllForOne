using System;
using System.Linq;
using System.Threading.Tasks;
using AllForOne.SimpleEXtensions;
using DreamPoeBot.Loki.Bot;
using DreamPoeBot.Loki.Bot.Pathfinding;
using DreamPoeBot.Loki.Common;
using DreamPoeBot.Loki.Game;
using DreamPoeBot.Loki.Game.GameData;
using log4net;

namespace AllForOne.Delirium
{
	public class HandleDeliriumTask : ITask
	{
		private static readonly ILog Log = Logger.GetLoggerInstanceForType();

        private bool Activated = false;

		private bool _skip;

		// This needs to be static so we have persistent data to use. Alternatively, we could host it elsewhere and pass it to the task, but
		// for this plugin, we'll do the former.
		internal static readonly AreaDataManager<DeliriumData> DeliriumDataManager =
			new AreaDataManager<DeliriumData>(hash => new DeliriumData(hash)) {DebugLogging = true};

		private DeliriumCache _current;
		private int _moveErrors;
		private int _interactErrors;
		private int _interactAttempts;

		/// <summary>The name of this task.</summary>
		public string Name => "HandleDeliriumTask";

		/// <summary>A description of what this task does.</summary>
		public string Description => "This task will handle interacting with Delirium Initiator.";

		/// <summary>The author of this task.</summary>
		public string Author => "B";

		/// <summary>The version of this task.</summary>
		public string Version => "0.1";

		bool ShouldActivate(DeliriumCache monolith)
		{
			// Cache and reuse this for performance reasons.
            if (monolith.Activate != null)
			{
				return monolith.Activate.Value;
			}

            return false;
		}

		/// <summary>
		/// Coroutine logic to execute.
		/// </summary>
		/// <returns>true if logic was executed to handle this type and false otherwise.</returns>
		public async Task<bool> Run()
		{
			// NOTE: This task's Run function is triggered from "hook_post_combat" Logic, as it's added via a secondary TaskManager!

			// If this task needs to be disabled due to errors, support doing so.
			if (_skip)
			{
				return false;
			}

			// Don't do anything in these cases.
			if (LokiPoe.Me.IsDead || LokiPoe.Me.IsInHideout || LokiPoe.Me.IsInTown || LokiPoe.Me.IsInMapRoom || Activated)
				return false;

			// If we're currently disabled, skip logic.
			if (!DeliriumSettings.Instance.Enabled)
				return false;

			var myPos = LokiPoe.MyPosition;

			var active = DeliriumDataManager.Active;
            // Make sure the monolith is still valid and not blacklisted if it's set.
			// We don't re-eval current against settings, because of the performance overhead.
			if (_current != null)
			{
				if (!_current.IsValid)
				{
					_current = null;
				}
			}

			// Find the next best monolith.
			if (_current == null)
			{
				_current =
					active.Delirium.Where(m => m.IsValid)
						.OrderBy(m => m.Position.Distance(myPos))
						.FirstOrDefault();
                foreach (var variab in active.Delirium)
                {
                    Log.Error($"{variab.Position},{variab.IsValid},{ShouldActivate(variab)}");
                }
                _moveErrors = 0;
				_interactErrors = 0;
				_interactAttempts = 0;
			}
            
			// Nothing to do if there's no monolith.
			if (_current == null)
			{
				return false;
			}
            Log.Error("Are here -1?");
			// If we can't move to the monolith, blacklist it.
			if (_moveErrors > 5)
			{
				Blacklist.Add(_current.Id, TimeSpan.FromHours(1),
					string.Format("[HandleDeliriumTask::Logic] Unable to move to the Mirror."));
				_current = null;
				return true;
			}
            Log.Error("Are here 0?");
			// If we are too far away to interact, move towards the object.
			if (myPos.Distance(_current.WalkablePosition) > 30)
			{
				// Make sure nothing is in the way.
				await Coroutines.CloseBlockingWindows();

				// Try to move towards the location.
				if (!PlayerMoverManager.MoveTowards(_current.WalkablePosition))
				{
					Log.ErrorFormat("[HandleDeliriumTask::Logic] PlayerMoverManager.MoveTowards({0}) failed for Miror [{1}].",
						_current.WalkablePosition, _current.Id);
					_moveErrors++;
					return true;
				}

				_moveErrors = 0;

				return true;
			}
			Log.Error("Are here 1?");
			// Make sure we're not doing anything before we interact.
			await Coroutines.FinishCurrentAction();

			// If the user wants to manually open, or just find them without opening, this task just blocks everything else after it,
			// rather than stopping the bot, to avoid deaths.
			if (!DeliriumSettings.Instance.Open)
			{
				return true;
			}

			// We always want to make sure we never just sit around trying to interact, if the interact has no results.
			if (_interactAttempts > 10)
			{
				Blacklist.Add(_current.Id, TimeSpan.FromHours(1),
					string.Format("[HandleDeliriumTask::Logic] Unexpected Delirium interaction result."));
				_current = null;
				return true;
			}

			// If we can't interact with the monolith, blacklist it.
			if (_interactErrors > 5)
			{
				Blacklist.Add(_current.Id, TimeSpan.FromHours(1),
					string.Format("[HandleDeliriumTask::Logic] Unable to interact with the Delirium."));
				_current = null;
				return true;
			}

			// Now process the object, but make sure it exists.
			var monolith = _current.NetworkObject;
			if (monolith == null)
			{
				Log.ErrorFormat("[HandleDeliriumTask::Logic] The NetworkObject does not exist for the Delirium [{0}] yet.",
					_current.Id);
				_interactErrors++;
				return true;
			}
            Log.Error("Are here 2?");
            while (!LokiPoe.InGameState.DeliriumUi.IsDeliriumActive)
            {
                ++_interactAttempts;
                if (ExilePather.IsWalkable(
                        LokiPoe.Me.Position.GetPointAtDistanceAfterEnd(_current.WalkablePosition, 5)))
                {
                    if (!PlayerMoverManager.MoveTowards(
                            LokiPoe.Me.Position.GetPointAtDistanceAfterEnd(_current.WalkablePosition, 5)))
                    {
                        Log.ErrorFormat(
                            "[HandleDeliriumTask::Logic] Coroutines.InteractWith failed for the Delirium [{0}].",
                            monolith.Id);
                        _interactErrors++;
                        return true;
                    }
                }

                // Attempt to interact with it, we don't want to sleep afterwards because monsters spawn!
                if (!PlayerMoverManager.MoveTowards(
                        LokiPoe.Me.Position.GetPointAtDistanceAfterEnd(_current.WalkablePosition, 1)))
                {
                    Log.ErrorFormat(
                        "[HandleDeliriumTask::Logic] Coroutines.InteractWith failed for the Delirium [{0}].",
                        monolith.Id);
                    _interactErrors++;
                    return true;
                }

                Log.Error("Are here 3?");
            }

            Activated = true;

            _interactErrors = 0;

			return true;
		}
		
		/// <summary>The bot Start event.</summary>
		public void Start()
		{
			_skip = false;
			_current = null; // Force clear, in case settings changed.

            DeliriumDataManager.Start(); // Will check IsInGame as needed
		}

		/// <summary>The bot Tick event.</summary>
		public void Tick()
		{
            DeliriumDataManager.Tick(); // Will check IsInGame as needed
		}

		/// <summary>The bot Stop event.</summary>
		public void Stop()
		{
			DeliriumDataManager.Stop(); // Will check IsInGame as needed
		}

		#region Implementation of IMessageHandler

		/// <summary>
		/// Implements logic to handle a message passed through the system.
		/// </summary>
		/// <param name="message">The message to be processed.</param>
		/// <returns>A tuple of a MessageResult and object.</returns>
		public MessageResult Message(Message message)
		{
			if (message != null && message.Id == "MB_new_map_entered_event")
				Activated = false;
			return MessageResult.Unprocessed;
		}

		#endregion

		#region Implementation of ILogicProvider

		/// <summary>
		/// Implements the ability to handle a logic passed through the system.
		/// </summary>
		/// <param name="logic">The logic to be processed.</param>
		/// <returns>A LogicResult that describes the result..</returns>
		public async Task<LogicResult> Logic(Logic logic)
		{
			return LogicResult.Unprovided;
		}

		#endregion
	}
}