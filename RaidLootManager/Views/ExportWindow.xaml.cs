using System.Windows;

namespace RaidLootManager.Views
{
    public partial class ExportWindow : Window
    {
        public ExportWindow(string exportText)
        {
            InitializeComponent();
            ExportTextBox.Text = exportText;
        }

        private void CopyButton_Click(object sender, RoutedEventArgs e)
        {
            Clipboard.SetText(ExportTextBox.Text);
        }
    }
}
