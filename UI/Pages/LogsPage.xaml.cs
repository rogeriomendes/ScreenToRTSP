using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace ScreenToRTSP.UI.Pages
{
    public sealed partial class LogsPage : UserControl
    {
        public event RoutedEventHandler ClearLogsRequested;

        public LogsPage()
        {
            InitializeComponent();
        }

        private void BtnClear_Click(object sender, RoutedEventArgs e) => ClearLogsRequested?.Invoke(this, e);
    }
}
