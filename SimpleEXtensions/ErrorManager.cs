using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Threading.Tasks;
using AllForOne.SimpleEXtensions.Global;
using DreamPoeBot.Loki.Bot;
using DreamPoeBot.Loki.Game;

namespace AllForOne.SimpleEXtensions
{
    public static class ErrorManager
    {
        public const int MaxErrors = 5;
        public static int ErrorCount { get; private set; }

        private static readonly Dictionary<string, int> SpecificErrors = new Dictionary<string, int>();

        static ErrorManager()
        {
            Events.AreaChanged += (sender, args) => Reset();
        }

        public static void Reset()
        {
            GlobalLog.Info("[ErrorManager] Error count has been reset.");
            ErrorCount = 0;
            SpecificErrors.Clear();
        }

        public static int GetErrorCount(string error)
        {
            SpecificErrors.TryGetValue(error, out var count);
            return count;
        }

        public static void ReportError()
        {
            ++ErrorCount;
            GlobalLog.Error($"[ErrorManager] Error count: {ErrorCount}/{MaxErrors}");

            if (ErrorCount >= MaxErrors)
            {
                GlobalLog.Error("[ErrorManager] Error threshold has been reached. Now requesting bot to restart.");

                StuckDetection.HandleStuck();
                ErrorCount = 0;
                throw new Exception("MAX_ERRORS");
            }
        }

        public static void ReportError(string error)
        {
            SpecificErrors.TryGetValue(error, out var count);
            SpecificErrors[error] = ++count;
            GlobalLog.Error($"[ErrorManager] \"{error}\" error count: {count}");
            
            if (error.ContainsIgnorecase("FullTab") && count >= 1 || SpecificErrors["FullTab"] >= 1)
            {
                StuckDetection.FlagExit = true;
                if (LatencyTracker.Current >= 600)
                {
                    var latency = LatencyTracker.Current;
                    var sw = Stopwatch.StartNew();
                    while (latency > 600)
                    {
                        latency = LatencyTracker.Current;
                        if (sw.IsRunning)
                        {
                            if (sw.ElapsedMilliseconds >= 60000)
                            {
                                sw.Stop();
                                break;
                            }
                        }
                        else
                        {
                            sw.Start();
                        }

                        if (latency < 600 && StuckDetection.FlagExit)
                            StuckDetection.FlagExit = false;
                    }
                }
                StuckDetection.HandleStuck();
            }
        }

        public static void ReportCriticalError()
        {
            GlobalLog.Error("[CRITICAL ERROR] Now requesting bot to restart.");

            StuckDetection.HandleStuck();
            throw new Exception("CRITICAL_ERROR");
        }

        public static async Task<bool> RestartBot()
        {
            Reset();
            await Wait.LatencySleep();
            var err = LokiPoe.EscapeState.LogoutToTitleScreen();
            await Wait.LatencySleep();
            if (err == LokiPoe.EscapeState.LogoutError.None)
            {
                if (!await Wait.For(() => LokiPoe.IsInLoginScreen, "log out", 200, 5000))

                    GlobalLog.Debug("[Logout] Player has been successfully logged out.");

                BackgroundWorker bg = new BackgroundWorker();
                bg.DoWork += (sender, args) =>
                {
                    var swt = Stopwatch.StartNew();
                    BotManager.Stop();
                    while (BotManager.IsStopping)
                    {
                    }
                    BotManager.Start();

                };
                bg.RunWorkerAsync();

                return true;
            }
            GlobalLog.Error($"[Logout] Fail to log out. Error: \"{err}\".");
            await Wait.SleepSafe(2000, 3000);
            return false;
        }

    }
}
