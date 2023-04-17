using System;
using System.Collections.Generic;
using System.ComponentModel;
using DreamPoeBot.Loki;
using DreamPoeBot.Loki.Common;
using Newtonsoft.Json;

namespace AllForOne.GCRoutine
{
    class GCRoutineSettings : JsonSettings
    {
        private static GCRoutineSettings _instance;
        public static GCRoutineSettings Instance => _instance ?? (_instance = new GCRoutineSettings());

        private GCRoutineSettings()
            : base(GetSettingsFilePath(Configuration.Instance.Name, "GCRoutine.json"))
        {
            // You should initialize your collection in here, the component will read the json file and set the old settings
            // and after that execute this lines, so on first execution or adding new settings to future versions, you should always initialize collection to ensure they are not null.
            // Ex:
            // if (MyListOfSecretClass == null)
            // {
            //    MyListOfSecretClass = new ObservableCollection<SecretClass>();
            // }
        }

        private int _singleTargetMeleeSlot;
        private int _singleTargetRangedSlot;
        private int _aoeMeleeSlot;
        private int _aoeRangedSlot;
        private int _fallbackSlot;
        private int _movementSlot;
        private int _totemSlotOne;
        private int _totemSlotTwo;
        private int _combatRange;
        private int _maxMeleeRange;
        private int _maxRangeRange;
        private int _moveSkillRange;
        private bool _skipShrines;
        private int _aoePackSize;
        private bool _alwaysAttackInPlace;
        private int _totemOneDelay;
        private int _totemOneMax;
        private int _totemTwoDelay;
        private int _totemTwoMax;
        /// <summary>
        /// The skill slot to use in melee range.
        /// </summary>
        [DefaultValue(-1)]
        public int SingleTargetMeleeSlot
        {
            get { return _singleTargetMeleeSlot; }
            set
            {
                if (value.Equals(_singleTargetMeleeSlot))
                {
                    return;
                }
                _singleTargetMeleeSlot = value;
                NotifyPropertyChanged(() => SingleTargetMeleeSlot);
            }
        }
        /// <summary>
        /// The skill slot to use outside of melee range.
        /// </summary>
        [DefaultValue(-1)]
        public int SingleTargetRangedSlot
        {
            get { return _singleTargetRangedSlot; }
            set
            {
                if (value.Equals(_singleTargetRangedSlot))
                {
                    return;
                }
                _singleTargetRangedSlot = value;
                NotifyPropertyChanged(() => SingleTargetRangedSlot);
            }
        }

        /// <summary>
        /// The skill slot to use in melee range.
        /// </summary>
        [DefaultValue(-1)]
        public int AoeMeleeSlot
        {
            get { return _aoeMeleeSlot; }
            set
            {
                if (value.Equals(_aoeMeleeSlot))
                {
                    return;
                }
                _aoeMeleeSlot = value;
                NotifyPropertyChanged(() => AoeMeleeSlot);
            }
        }
        /// <summary>
        /// The skill slot to use outside of melee range.
        /// </summary>
        [DefaultValue(-1)]
        public int AoeRangedSlot
        {
            get { return _aoeRangedSlot; }
            set
            {
                if (value.Equals(_aoeRangedSlot))
                {
                    return;
                }
                _aoeRangedSlot = value;
                NotifyPropertyChanged(() => AoeRangedSlot);
            }
        }

        /// <summary>
        /// The skill slot to use as a fallback if the desired skill cannot be cast.
        /// </summary>
        [DefaultValue(-1)]
        public int FallbackSlot
        {
            get { return _fallbackSlot; }
            set
            {
                if (value.Equals(_fallbackSlot))
                {
                    return;
                }
                _fallbackSlot = value;
                NotifyPropertyChanged(() => FallbackSlot);
            }
        }

        /// <summary>
        /// The skill slot to use in melee range.
        /// </summary>
        [DefaultValue(-1)]
        public int MovementSlot
        {
            get { return _movementSlot; }
            set
            {
                if (value.Equals(_movementSlot))
                {
                    return;
                }
                _movementSlot = value;
                NotifyPropertyChanged(() => MovementSlot);
            }
        }

        [DefaultValue(-1)]
        public int TotemSlotOne
        {
            get { return _totemSlotOne; }
            set
            {
                if (value.Equals(_totemSlotOne))
                {
                    return;
                }
                _totemSlotOne = value;
                NotifyPropertyChanged(() => TotemSlotOne);
            }
        }

        [DefaultValue(-1)]
        public int TotemSlotTwo
        {
            get { return _totemSlotTwo; }
            set
            {
                if (value.Equals(_totemSlotTwo))
                {
                    return;
                }
                _totemSlotTwo = value;
                NotifyPropertyChanged(() => TotemSlotTwo);
            }
        }

        /// <summary>
        /// Only attack mobs within this range.
        /// </summary>
        [DefaultValue(70)]
        public int CombatRange
        {
            get { return _combatRange; }
            set
            {
                if (value.Equals(_combatRange))
                {
                    return;
                }
                _combatRange = value;
                NotifyPropertyChanged(() => CombatRange);
            }
        }

        /// <summary>
        /// How close does a mob need to be to trigger the Melee skill.
        /// Do not set too high, as the cursor will overlap the GUI.
        /// </summary>
        [DefaultValue(20)]
        public int MaxMeleeRange
        {
            get { return _maxMeleeRange; }
            set
            {
                if (value.Equals(_maxMeleeRange))
                {
                    return;
                }
                _maxMeleeRange = value;
                NotifyPropertyChanged(() => MaxMeleeRange);
            }
        }

        /// <summary>
        /// How close does a mob need to be to trigger the Ranged skill.
        /// Do not set too high, as the cursor will overlap the GUI.
        /// </summary>
        [DefaultValue(40)]
        public int MaxRangeRange
        {
            get { return _maxRangeRange; }
            set
            {
                if (value.Equals(_maxRangeRange))
                {
                    return;
                }
                _maxRangeRange = value;
                NotifyPropertyChanged(() => MaxRangeRange);
            }
        }

        /// <summary>
        /// How close does a mob need to be to trigger the Ranged skill.
        /// Do not set too high, as the cursor will overlap the GUI.
        /// </summary>
        [DefaultValue(15)]
        public int MoveSkillRange
        {
            get { return _moveSkillRange; }
            set
            {
                if (value.Equals(_moveSkillRange))
                {
                    return;
                }
                _moveSkillRange = value;
                NotifyPropertyChanged(() => MoveSkillRange);
            }
        }

        [DefaultValue(1)]
        public int TotemOneMax
        {
            get { return _totemOneMax; }
            set
            {
                if (value.Equals(_totemOneMax))
                {
                    return;
                }
                _totemOneMax = value;
                NotifyPropertyChanged(() => TotemOneMax);
            }
        }

        [DefaultValue(1)]
        public int TotemTwoMax
        {
            get { return _totemTwoMax; }
            set
            {
                if (value.Equals(_totemTwoMax))
                {
                    return;
                }
                _totemTwoMax = value;
                NotifyPropertyChanged(() => TotemTwoMax);
            }
        }

        [DefaultValue(false)]
        public bool SkipShrines
        {
            get { return _skipShrines; }
            set
            {
                _skipShrines = value;
                NotifyPropertyChanged(() => SkipShrines);
            }
        }

        /// <summary>
        /// Number of mobs near the best target to use AOE skill.
        /// </summary>
        [DefaultValue(3)]
        public int AoePackSize
        {
            get { return _aoePackSize; }
            set
            {
                if (value.Equals(_aoePackSize))
                {
                    return;
                }
                _aoePackSize = value;
                NotifyPropertyChanged(() => AoePackSize);
            }
        }

        /// <summary>
        /// Should the CR always attack in place.
        /// </summary>
        [DefaultValue(false)]
        public bool AlwaysAttackInPlace
        {
            get { return _alwaysAttackInPlace; }
            set
            {
                if (value.Equals(_alwaysAttackInPlace))
                {
                    return;
                }
                _alwaysAttackInPlace = value;
                NotifyPropertyChanged(() => AlwaysAttackInPlace);
            }
        }

        /// <summary>
        /// The delay between casting totems in combat.
        /// </summary>
        [DefaultValue(1500)]
        public int TotemOneDelay
        {
            get { return _totemOneDelay; }
            set
            {
                if (value.Equals(_totemOneDelay))
                {
                    return;
                }
                _totemOneDelay = value;
                NotifyPropertyChanged(() => TotemOneDelay);
            }
        }

        [DefaultValue(1500)]
        public int TotemTwoDelay
        {
            get { return _totemTwoDelay; }
            set
            {
                if (value.Equals(_totemTwoDelay))
                {
                    return;
                }
                _totemTwoDelay = value;
                NotifyPropertyChanged(() => TotemTwoDelay);
            }
        }

        // Settings static types mostly used in the Gui
        [JsonIgnore] private static List<int> _allSkillSlots;

        /// <summary>List of all available skill slots </summary>
        [JsonIgnore]
        public static List<int> AllSkillSlots => _allSkillSlots ?? (_allSkillSlots = new List<int>
        {
            -1,
            1,
            2,
            3,
            4,
            5,
            6,
            7,
            8,
            9,
            10,
            11,
            12,
            13
        });

        // Settings static types mostly used in the Gui
        [JsonIgnore] private static List<int> _totemdelays;

        /// <summary>List of all available skill slots </summary>
        [JsonIgnore]
        public static List<int> TotemDelays => _totemdelays ?? (_totemdelays = new List<int>
        {
            5000,
            6000,
            7000,
            8000,
            9000,
            10000,
            11000,
            12000
        });
    }
}
