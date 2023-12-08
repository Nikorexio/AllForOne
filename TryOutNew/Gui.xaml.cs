using System;
using System.ComponentModel;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using AllForOne.SimpleEXtensions;

namespace AllForOne.TryOutNew
{
    public partial class Gui : UserControl
    {
        private readonly ToolTip _toolTip = new ToolTip();
        private readonly ICollectionView _mapCollectionView;
        private readonly ICollectionView _affixCollectionView;
        public Gui()
        {
            InitializeComponent();
            _mapCollectionView = CollectionViewSource.GetDefaultView(MapSettings.Instance.MapList);
            _affixCollectionView = CollectionViewSource.GetDefaultView(AffixSettings.Instance.AffixList);
        }

        private bool MapFilter(object obj)
        {
            var text = MapSearchTextBox.Text;
            var map = (MapData) obj;
            var words = map.Name.Split(' ');
            foreach (var word in words)
            {
                if (word.StartsWith(text, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        private bool AffixFilter(object obj)
        {
            var text = AffixSearchTextBox.Text;
            var affix = (AffixData) obj;
            return affix.Name.StartsWith(text, StringComparison.OrdinalIgnoreCase) ||
                   affix.Description.ContainsIgnorecase(text);
        }

        private void MapSearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (string.IsNullOrEmpty(MapSearchTextBox.Text))
            {
                _mapCollectionView.Filter = null;
            }
            _mapCollectionView.Filter = MapFilter;
        }

        private void AffixSearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (string.IsNullOrEmpty(AffixSearchTextBox.Text))
            {
                _affixCollectionView.Filter = null;
            }
            _affixCollectionView.Filter = AffixFilter;
        }

        private void CurrencyTabTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (Settings.Instance.GeneralStashingRules.Find(x => x.Name == Settings.StashingCategory.Currency) != null)
                Settings.Instance.GeneralStashingRules.Remove(
                    Settings.Instance.GeneralStashingRules.Find(x => x.Name == Settings.StashingCategory.Currency));
            Settings.Instance.GeneralStashingRules.Add(new Settings.StashingRule(Settings.StashingCategory.Currency, CurrencyTabTextBox.Text));
        }
        private void RareTabTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (Settings.Instance.GeneralStashingRules.Find(x => x.Name == Settings.StashingCategory.Rare) != null)
                Settings.Instance.GeneralStashingRules.Remove(
                    Settings.Instance.GeneralStashingRules.Find(x => x.Name == Settings.StashingCategory.Currency));
            Settings.Instance.GeneralStashingRules.Add(new Settings.StashingRule(Settings.StashingCategory.Rare, RareTabTextBox.Text));
        }
        private void UniqueTabTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (Settings.Instance.GeneralStashingRules.Find(x => x.Name == Settings.StashingCategory.Unique) != null)
                Settings.Instance.GeneralStashingRules.Remove(
                    Settings.Instance.GeneralStashingRules.Find(x => x.Name == Settings.StashingCategory.Unique));
            Settings.Instance.GeneralStashingRules.Add(new Settings.StashingRule(Settings.StashingCategory.Unique, UniqueTabTextBox.Text));
        }
        private void GemTabTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (Settings.Instance.GeneralStashingRules.Find(x => x.Name == Settings.StashingCategory.Unique) != null)
                Settings.Instance.GeneralStashingRules.Remove(
                    Settings.Instance.GeneralStashingRules.Find(x => x.Name == Settings.StashingCategory.Unique));
            Settings.Instance.GeneralStashingRules.Add(new Settings.StashingRule(Settings.StashingCategory.Unique, GemTabTextBox.Text));
        }
        private void FlasksTabTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (Settings.Instance.GeneralStashingRules.Find(x => x.Name == Settings.StashingCategory.Unique) != null)
                Settings.Instance.GeneralStashingRules.Remove(
                    Settings.Instance.GeneralStashingRules.Find(x => x.Name == Settings.StashingCategory.Unique));
            Settings.Instance.GeneralStashingRules.Add(new Settings.StashingRule(Settings.StashingCategory.Unique, FlaskTabTextBox.Text));
        }
        private void CardTabTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (Settings.Instance.GeneralStashingRules.Find(x => x.Name == Settings.StashingCategory.Unique) != null)
                Settings.Instance.GeneralStashingRules.Remove(
                    Settings.Instance.GeneralStashingRules.Find(x => x.Name == Settings.StashingCategory.Unique));
            Settings.Instance.GeneralStashingRules.Add(new Settings.StashingRule(Settings.StashingCategory.Unique, CardTabTextBox.Text));
        }
        private void EssenseTabTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (Settings.Instance.GeneralStashingRules.Find(x => x.Name == Settings.StashingCategory.Unique) != null)
                Settings.Instance.GeneralStashingRules.Remove(
                    Settings.Instance.GeneralStashingRules.Find(x => x.Name == Settings.StashingCategory.Unique));
            Settings.Instance.GeneralStashingRules.Add(new Settings.StashingRule(Settings.StashingCategory.Unique, EssenseTabTextBox.Text));
        }
        private void JewelTabTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (Settings.Instance.GeneralStashingRules.Find(x => x.Name == Settings.StashingCategory.Unique) != null)
                Settings.Instance.GeneralStashingRules.Remove(
                    Settings.Instance.GeneralStashingRules.Find(x => x.Name == Settings.StashingCategory.Unique));
            Settings.Instance.GeneralStashingRules.Add(new Settings.StashingRule(Settings.StashingCategory.Unique, JewelTabTextBox.Text));
        }
        private void MapTabTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (Settings.Instance.GeneralStashingRules.Find(x => x.Name == Settings.StashingCategory.Unique) != null)
                Settings.Instance.GeneralStashingRules.Remove(
                    Settings.Instance.GeneralStashingRules.Find(x => x.Name == Settings.StashingCategory.Unique));
            Settings.Instance.GeneralStashingRules.Add(new Settings.StashingRule(Settings.StashingCategory.Unique, MapTabTextBox.Text));
        }
        private void FragmentTabTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (Settings.Instance.GeneralStashingRules.Find(x => x.Name == Settings.StashingCategory.Unique) != null)
                Settings.Instance.GeneralStashingRules.Remove(
                    Settings.Instance.GeneralStashingRules.Find(x => x.Name == Settings.StashingCategory.Unique));
            Settings.Instance.GeneralStashingRules.Add(new Settings.StashingRule(Settings.StashingCategory.Unique, FragmentTabTextBox.Text));
        }
        private void LeagueTabTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (Settings.Instance.GeneralStashingRules.Find(x => x.Name == Settings.StashingCategory.Unique) != null)
                Settings.Instance.GeneralStashingRules.Remove(
                    Settings.Instance.GeneralStashingRules.Find(x => x.Name == Settings.StashingCategory.Unique));
            Settings.Instance.GeneralStashingRules.Add(new Settings.StashingRule(Settings.StashingCategory.Unique, LeagueTabTextBox.Text));
        }
        private void OtherTabTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (Settings.Instance.GeneralStashingRules.Find(x => x.Name == Settings.StashingCategory.Unique) != null)
                Settings.Instance.GeneralStashingRules.Remove(
                    Settings.Instance.GeneralStashingRules.Find(x => x.Name == Settings.StashingCategory.Unique));
            Settings.Instance.GeneralStashingRules.Add(new Settings.StashingRule(Settings.StashingCategory.Unique, OtherTabTextBox.Text));
        }

        private async void MapGrid_BeginningEdit(object sender, DataGridBeginningEditEventArgs e)
        {
            var header = e.Column.Header as string;
            if (header == null || header != "E%")
                return;

            var type = ((MapData) e.Row.DataContext).Type;
            if (type == MapType.Regular || type == MapType.Bossroom)
                return;

            e.Cancel = true;
            await ShowTooltip("Only for Regular and Bossroom maps");
        }

        private async void OnIbCheckBoxClicked(object sender, RoutedEventArgs e)
        {
            var mapData = (MapData) ((CheckBox) sender).DataContext;

            if (mapData.Type == MapType.Bossroom)
                return;

            await ShowTooltip("Only for Bossroom maps");
        }

        private async void OnFtCheckBoxClicked(object sender, RoutedEventArgs e)
        {
            var mapData = (MapData) ((CheckBox) sender).DataContext;
            var type = mapData.Type;

            if (type == MapType.Multilevel || type == MapType.Complex)
                return;

            await ShowTooltip("Only for Multilevel and Complex maps");
        }

        private async Task ShowTooltip(string msg)
        {
            if (_toolTip.IsOpen)
                return;

            _toolTip.Content = msg;
            _toolTip.IsOpen = true;
            await Task.Delay(2000);
            _toolTip.IsOpen = false;
        }

        // Last selected row no longer stays focused forever 
        private void DataGridUnselectAll(object sender, SelectionChangedEventArgs e)
        {
            ((DataGrid) sender).UnselectAll();
        }

        public class EnumToBoolConverter : IValueConverter
        {
            public static readonly EnumToBoolConverter Instance = new EnumToBoolConverter();

            public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
            {
                return value.Equals(parameter);
            }

            public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            {
                return value.Equals(true) ? parameter : Binding.DoNothing;
            }
        }

        private void CheckBox_Checked(object sender, RoutedEventArgs e)
        {

        }
    }
}