using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using AllForOne.SimpleEXtensions;
using DreamPoeBot.Common;
using DreamPoeBot.Loki.Game;
using JetBrains.Annotations;

namespace AllForOne.ChaosExaltRecipe
{
    public class Statistics : INotifyPropertyChanged
    {
        private static Statistics _instance;
        public static Statistics Instance => _instance ?? (_instance = new Statistics());


        private int _exaltedShards;
        private int _exaltedOrbs;
        private int _chaosOrbs;
        private readonly Interval _tickInterval = new Interval(500);

        #region Properties

        #endregion

        public int ExaltedShards
        {
            get => _exaltedShards;
            set
            {
                if (value == _exaltedShards) return;
                _exaltedShards = value;
                OnPropertyChanged();
            }
        }

        public int ExaltedOrbs
        {
            get => _exaltedOrbs;
            set
            {
                if (value == _exaltedOrbs) return;
                _exaltedOrbs = value;
                OnPropertyChanged();
            }
        }

        public int ChaosOrbs
        {
            get => _chaosOrbs;
            set
            {
                if (value == _chaosOrbs) return;
                _chaosOrbs = value;
                OnPropertyChanged();
            }
        }

        public void OnChaosSetSell()
        {
            ChaosOrbs += 2;
        }

        public void OnShaperSetSell()
        {
            ExaltedShards += 4;
            if (ExaltedShards == 20)
            {
                ++ExaltedOrbs;
                ExaltedShards = 0;
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        [NotifyPropertyChangedInvocator]
        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
