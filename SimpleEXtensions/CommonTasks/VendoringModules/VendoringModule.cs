using System.Threading.Tasks;
using AllForOne.SimpleEXtensions.CachedObjects;

namespace AllForOne.SimpleEXtensions.CommonTasks.VendoringModules
{
    internal abstract class VendoringModule : ErrorReporter
    {
        public static readonly Settings Settings = Settings.Instance;

        public abstract Task Execute();
        public abstract void OnStashing(CachedItem item);
        public abstract void ResetData();

        public abstract bool Enabled { get; }
        public abstract bool ShouldExecute { get; }

        protected VendoringModule()
        {
            ErrorLimitMessage = "Too many errors. Now disabling this vendoring module until combat area change.";
            OnErrorLimitReached = ResetData;
        }
    }
}