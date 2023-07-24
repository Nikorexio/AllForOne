using System;
using System.Threading.Tasks;
using DreamPoeBot.Common;
using DreamPoeBot.Loki.Bot;
using DreamPoeBot.Loki.Game;
using DreamPoeBot.Loki.Game.Objects;
using AllForOne.SimpleEXtensionsShaper;
using AllForOne.SimpleEXtensionsShaper.Global;
using ClassExtensions = AllForOne.SimpleEXtensionsSimulacrum.ClassExtensions;
using ErrorManager = AllForOne.SimpleEXtensions.ErrorManager;
using PlayerAction = AllForOne.SimpleEXtensions.PlayerAction;

namespace AllForOne.Simulacrum
{
    public class FinishMapTask : ITask
    {
        private static int _pulse;
        

        public async Task<bool> Run()
        {
            if (!World.CurrentArea.IsCombatArea)
                return false;

            await Coroutines.FinishCurrentAction();

            var maxPulses = MaxPulses;
            if (_pulse < maxPulses)
            {
                ++_pulse;
                GlobalLog.Info($"[FinishMapTask] Final pulse {_pulse}/{maxPulses}");
                await Wait.SleepSafe(500);
                return true;
            }
            
            GlobalLog.Warn("[FinishMapTask] Now leaving current map.");

            //var trans = CombatAreaCache.Current.AreaTransitions
            //    .Find(t => t.Object.Position == new Vector2i(1993, 1538) && t.Object.Metadata.Contains("oggleable")).Object;

            //if (trans != null)
            //{
            //    if (!await PlayerAction.TakeTransition(trans))
            //    {
            //        ErrorManager.ReportError();
            //        return true;
            //    }
            //}

            await Wait.LatencySleep();

            if (!await PlayerAction.TpToTown())
            {
                ErrorManager.ReportError();
                return true;
            }
            SimulacrumBot.IsOnRun = false;
            Statistics.Instance.OnMapFinish();
            GlobalLog.Info("[MapBot] MapFinished event.");
            Utility.BroadcastMessage(this, SimulacrumBot.Messages.MapFinished);
            //ClearAfterFinishTask.Enabled = true;
            return true;
        }

        private static int MaxPulses
        {
            get
            {
                //if (!KillBossTask.BossKilled)
                //{
                    var areaName = World.CurrentArea.Name;

                    if (areaName == MapNames.JungleValley || areaName == MapNames.Mausoleum)
                        return 10;

                    if (areaName == MapNames.ArachnidNest || areaName == MapNames.Lookout)
                        return 8;
                //}
                return 3;
            }
        }

        public MessageResult Message(Message message)
        {
            if (message.Id == SimulacrumBot.Messages.NewSimulacrumEntered)
            {
                _pulse = 0;
                return MessageResult.Processed;
            }
            return MessageResult.Unprocessed;
        }

        #region Unused interface methods

        public async Task<LogicResult> Logic(Logic logic)
        {
            return LogicResult.Unprovided;
        }

        public void Tick()
        {
        }

        public void Start()
        {
        }

        public void Stop()
        {
        }

        public string Name => "FinishMapTask";
        public string Description => "Task for leaving current map.";
        public string Author => "ExVault";
        public string Version => "1.0";

        #endregion
    }
}