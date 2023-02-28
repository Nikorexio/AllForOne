using System;
using System.Threading.Tasks;
using DreamPoeBot.Common;
using DreamPoeBot.Loki.Bot;
using DreamPoeBot.Loki.Game;
using DreamPoeBot.Loki.Game.Objects;
using AllForOne.SimpleEXtensionsShaper;
using AllForOne.SimpleEXtensionsShaper.Global;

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

            var portal = LokiPoe.ObjectManager.Objects.Closest<Portal>();

            if (!await Wait.For(() =>
                    {
                        var p = portal.Fresh();
                        return p.IsTargetable && p.LeadsTo(a => a.Name.Contains("Hideout"));
                    },
                    "Is there portal to hideout??", 500, 5000))

            {
                ErrorManager.ReportError();
                return true;
            }

            if (portal == null)
            {
                GlobalLog.Error("[FinishMapTask] Unknown error. Fail to find any portal.");
                ErrorManager.ReportError();
                return true;
            }

            if (!await PlayerAction.TakePortal(portal))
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