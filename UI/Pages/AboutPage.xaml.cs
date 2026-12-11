using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace ScreenToRTSP.UI.Pages
{
    public sealed partial class AboutPage : UserControl
    {
        public event RoutedEventHandler RepoLinkRequested;

        public AboutPage()
        {
            InitializeComponent();
        }

        private void LnkRepo_Click(object sender, RoutedEventArgs e) => RepoLinkRequested?.Invoke(this, e);
    }
}
