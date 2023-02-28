using DreamPoeBot.Loki;
using DreamPoeBot.Loki.Bot;
using DreamPoeBot.Loki.Common;
using Newtonsoft.Json;
using System.ComponentModel;

namespace AllForOne.ItemFilterEditor
{
	/// <summary>Settings for the ItemFilterEditor plugin. </summary>
	public class ItemFilterEditorSettings : JsonSettings
	{
		private static ItemFilterEditorSettings _instance;

		/// <summary>The current instance for this class. </summary>
		public static ItemFilterEditorSettings Instance => _instance ?? (_instance = new ItemFilterEditorSettings());

		/// <summary>The default ctor. Will use the settings path "ItemFilterEditor".</summary>
		public ItemFilterEditorSettings()
			: base(GetSettingsFilePath(Configuration.Instance.Name, string.Format("{0}.json", "ItemFilterEditor")))
		{
		}

		/// <summary>
		/// Flag to refresh the item eval after switching looting of a currency on or off.
		/// </summary>
		public bool RefreshItemEvaluator { get; set; }

		private bool _debugPickupLimit;

		[DefaultValue(true)]
		public bool DebugPickupLimit
		{
			get { return _debugPickupLimit; }
			set
			{
				if (value.Equals(_debugPickupLimit))
				{
					return;
				}
				_debugPickupLimit = value;
				NotifyPropertyChanged(() => DebugPickupLimit);
				Save();
			}
		}

		private bool _limitWisdomPickup;

		[DefaultValue(false)]
		public bool LimitWisdomPickup
		{
			get { return _limitWisdomPickup; }
			set
			{
				if (value.Equals(_limitWisdomPickup))
				{
					return;
				}
				_limitWisdomPickup = value;
				NotifyPropertyChanged(() => LimitWisdomPickup);
				Save();
				RefreshItemEvaluator = true;
			}
		}

		private bool _limitPortalPickup;

		[DefaultValue(false)]
		public bool LimitPortalPickup
		{
			get { return _limitPortalPickup; }
			set
			{
				if (value.Equals(_limitPortalPickup))
				{
					return;
				}
				_limitPortalPickup = value;
				NotifyPropertyChanged(() => LimitPortalPickup);
				Save();
				RefreshItemEvaluator = true;
			}
		}

        private bool _limitVaalPickup;

        [DefaultValue(false)]
        public bool LimitVaalPickup
        {
            get { return _limitVaalPickup; }
            set
            {
                if (value.Equals(_limitVaalPickup))
                {
                    return;
                }
                _limitVaalPickup = value;
                NotifyPropertyChanged(() => LimitVaalPickup);
                Save();
                RefreshItemEvaluator = true;
            }
        }

        private bool _limitRegalPickup;

        [DefaultValue(false)]
        public bool LimitRegalPickup
        {
            get { return _limitRegalPickup; }
            set
            {
                if (value.Equals(_limitRegalPickup))
                {
                    return;
                }
                _limitRegalPickup = value;
                NotifyPropertyChanged(() => LimitRegalPickup);
                Save();
                RefreshItemEvaluator = true;
            }
        }

        private bool _limitChromaticPickup;

        [DefaultValue(false)]
        public bool LimitChromaticPickup
        {
            get { return _limitChromaticPickup; }
            set
            {
                if (value.Equals(_limitChromaticPickup))
                {
                    return;
                }
                _limitChromaticPickup = value;
                NotifyPropertyChanged(() => LimitChromaticPickup);
                Save();
                RefreshItemEvaluator = true;
            }
        }

        private bool _limitFusingPickup;

        [DefaultValue(false)]
        public bool LimitFusingPickup
        {
            get { return _limitFusingPickup; }
            set
            {
                if (value.Equals(_limitFusingPickup))
                {
                    return;
                }
                _limitFusingPickup = value;
                NotifyPropertyChanged(() => LimitFusingPickup);
                Save();
                RefreshItemEvaluator = true;
            }
        }

        private bool _limitHorizonPickup;

        [DefaultValue(false)]
        public bool LimitHorizonPickup
        {
            get { return _limitHorizonPickup; }
            set
            {
                if (value.Equals(_limitHorizonPickup))
                {
                    return;
                }
                _limitHorizonPickup = value;
                NotifyPropertyChanged(() => LimitHorizonPickup);
                Save();
                RefreshItemEvaluator = true;
            }
        }

		private int _wisdomPickupLimit;

		[DefaultValue(40)]
		public int WisdomPickupLimit
		{
			get { return _wisdomPickupLimit; }
			set
			{
				if (value.Equals(_wisdomPickupLimit))
				{
					return;
				}
				_wisdomPickupLimit = value;
				NotifyPropertyChanged(() => WisdomPickupLimit);
				Save();
			}
		}

		private int _portalPickupLimit;

		[DefaultValue(40)]
		public int PortalPickupLimit
		{
			get { return _portalPickupLimit; }
			set
			{
				if (value.Equals(_portalPickupLimit))
				{
					return;
				}
				_portalPickupLimit = value;
				NotifyPropertyChanged(() => PortalPickupLimit);
				Save();
			}
		}

        private int _vaalPickupLimit;

        [DefaultValue(30)]
        public int VaalPickupLimit
        {
            get { return _vaalPickupLimit; }
            set
            {
                if (value.Equals(_vaalPickupLimit))
                {
                    return;
                }
                _vaalPickupLimit = value;
                NotifyPropertyChanged(() => VaalPickupLimit);
                Save();
            }
        }

        private int _regalPickupLimit;

        [DefaultValue(10)]
        public int RegalPickupLimit
        {
            get { return _regalPickupLimit; }
            set
            {
                if (value.Equals(_regalPickupLimit))
                {
                    return;
                }
                _regalPickupLimit = value;
                NotifyPropertyChanged(() => RegalPickupLimit);
                Save();
            }
        }

        private int _chromaticPickupLimit;

        [DefaultValue(200)]
        public int ChromaticPickupLimit
        {
            get { return _chromaticPickupLimit; }
            set
            {
                if (value.Equals(_chromaticPickupLimit))
                {
                    return;
                }
                _chromaticPickupLimit = value;
                NotifyPropertyChanged(() => ChromaticPickupLimit);
                Save();
            }
        }

        private int _fusingPickupLimit;

        [DefaultValue(400)]
        public int FusingPickupLimit
        {
            get { return _fusingPickupLimit; }
            set
            {
                if (value.Equals(_fusingPickupLimit))
                {
                    return;
                }
                _fusingPickupLimit = value;
                NotifyPropertyChanged(() => FusingPickupLimit);
                Save();
            }
        }

        private int _horizonPickupLimit;

        [DefaultValue(20)]
        public int HorizonPickupLimit
        {
            get { return _horizonPickupLimit; }
            set
            {
                if (value.Equals(_horizonPickupLimit))
                {
                    return;
                }
                _horizonPickupLimit = value;
                NotifyPropertyChanged(() => HorizonPickupLimit);
                Save();
            }
        }
	}
}