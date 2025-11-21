using RaidLootManager.ViewModels;
using RaidLootManager.Views;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace RaidLootManager
{
    public partial class MainWindow : Window
    {
        public object CurrentView { get; set; }

        public MainWindow()
        {
            InitializeComponent();
            CurrentView = new UserInputControl();
            DataContext = this;
        }

        private void Minimize_Click(object sender, RoutedEventArgs e)
        {
            // Minimizes the current window
            this.WindowState = WindowState.Minimized;
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            // Closes the application
            this.Close();
        }
        private void Header_MouseDown(object sender, MouseButtonEventArgs e)
        {
            // Allow window dragging when left mouse button is held
            if (e.ChangedButton == MouseButton.Left)
                DragMove();
        }
    }
}

