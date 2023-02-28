using DreamPoeBot.Loki.Bot;

namespace AllForOne.SkillPlayerMoverGC.Helpers
{
    public class RoutineHelpers
    {
        private IRoutine LoadedCR;

        public RoutineHelpers()
        {
            LoadedCR = RoutineManager.Current;
        }
        public int GetMaxMeleeRange()
        {
            var msg = new Message("GetMaxMeleeRange");
            LoadedCR.Message(msg);
            var value = msg.GetOutput<int>();
            if (value == null)
            {
                return 20;
            }
            
            return (int)value;
        }
        public int GetMaxRangedRange()
        {
            var msg = new Message("GetMaxRangeRange");
            LoadedCR.Message(msg);
            var value = msg.GetOutput<int>();
            if (value == null)
            {
                return 45;
            }
            
            return (int)value;
        }
        public int GetAoeRangedSlot()
        {
            var msg = new Message("GetAoeRangedSlot");
            LoadedCR.Message(msg);
            var value = msg.GetOutput<int>();
            if (value == null)
            {
                return -1;
            }
            
            return (int)value;
        }
        public int GetSingleTargetMeleeSlot()
        {
            var msg = new Message("GetSingleTargetMeleeSlot");
            LoadedCR.Message(msg);
            var value = msg.GetOutput<int>();
            if (value == null)
            {
                return -1;
            }
            
            return (int)value;
        }
        public int GetSingleTargetRangedSlot()
        {
            var msg = new Message("GetSingleTargetRangedSlot");
            LoadedCR.Message(msg);
            var value = msg.GetOutput<int>();
            if (value == null)
            {
                return -1;
            }
            
            return (int)value;
        }

    }
}
