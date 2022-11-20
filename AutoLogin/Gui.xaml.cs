using System.Windows;
using System.Windows.Controls;
using DreamPoeBot.Loki.Bot;
using DreamPoeBot.Loki.Game;

namespace AllForOne.AutoLogin
{
    public partial class Gui : UserControl
    {
        public Gui()
        {
            InitializeComponent();
        }

        private void SetCharNameButton_Click(object sender, RoutedEventArgs e)
        {
            if (LokiPoe.IsInGame)
            {
                var charName = LokiPoe.Me.Name;
                Settings.Instance.Character = string.IsNullOrEmpty(charName) ? "error" : charName;
            }
            else
            {
                MessageBox.Show("You must be in the game.");
            }
        }
    }
}