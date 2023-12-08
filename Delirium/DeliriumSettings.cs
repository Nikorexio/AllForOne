using System.Collections.ObjectModel;
using System.ComponentModel;
using DreamPoeBot.Loki;
using DreamPoeBot.Loki.Common;

namespace AllForOne.Delirium
{
	public class StringWrapper
	{
		public string Value { get; set; }
	}

	/// <summary>Settings for the Dev tab. </summary>
	public class DeliriumSettings : JsonSettings
	{
		private static DeliriumSettings _instance;

		/// <summary>The current instance for this class. </summary>
		public static DeliriumSettings Instance => _instance ?? (_instance = new DeliriumSettings());

		/// <summary>The default ctor. Will use the settings path "Monoliths".</summary>
		public DeliriumSettings()
			: base(GetSettingsFilePath(Configuration.Instance.Name, string.Format("{0}.json", "Delirium")))
		{
        }

		private bool _enabled;
		private bool _open;

        /// <summary>Should Monolith logic run? If false, Monoliths will be skipped over.</summary>
		[DefaultValue(true)]
		public bool Enabled
		{
			get { return _enabled; }
			set
			{
				if (value.Equals(_enabled))
				{
					return;
				}
				_enabled = value;
				NotifyPropertyChanged(() => Enabled);
				Save();
			}
		}

		/// <summary>Should Monoliths be interacted with? If false, the bot will stand near them instead.</summary>
		[DefaultValue(true)]
		public bool Open
		{
			get { return _open; }
			set
			{
				if (value.Equals(_open))
				{
					return;
				}
				_open = value;
				NotifyPropertyChanged(() => Open);
				Save();
			}
		}
    }
}