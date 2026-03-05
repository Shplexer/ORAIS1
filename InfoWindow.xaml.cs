using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace WpfApp1 {
    /// <summary>
    /// Interaction logic for InfoWindow.xaml
    /// </summary>
    public partial class InfoWindow : Window {
        public InfoWindow(bool showTask) {
            InitializeComponent();
            Debug.Content = showTask;
            if (showTask) {
                Task.Visibility = Visibility.Visible;
                FormalDescription.Visibility = Visibility.Collapsed;
                InfoMain.Width = 700;
                InfoMain.Height = 710;
            }
            else {
                Task.Visibility = Visibility.Collapsed;
                FormalDescription.Visibility = Visibility.Visible;
                InfoMain.Width = 800;
                InfoMain.Height = 325;
            }
        }
    }
}
