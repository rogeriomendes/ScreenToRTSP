using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace ScreenToRTSP.UI.Pages
{
    public sealed partial class DashboardPage : UserControl
    {
        private bool? _isCompactHeader;
        private bool? _isCompactControls;
        private bool? _isCompactLinks;
        private bool? _isSingleColumn;

        public event RoutedEventHandler RefreshRequested;
        public event RoutedEventHandler OpenLogsRequested;

        public DashboardPage()
        {
            InitializeComponent();
        }

        private void BtnRefresh_Click(object sender, RoutedEventArgs e) => RefreshRequested?.Invoke(this, e);

        private void BtnOpenLogs_Click(object sender, RoutedEventArgs e) => OpenLogsRequested?.Invoke(this, e);

        private void DashboardScroll_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            double width = e.NewSize.Width;
            if (width <= 0) return;

            if (DashboardHeaderGrid != null && BtnDashboardRefresh != null)
            {
                bool compactHeader = width < 460;
                if (_isCompactHeader != compactHeader)
                {
                    _isCompactHeader = compactHeader;
                    ApplyResponsiveTwoColumnLayout(
                        DashboardHeaderGrid,
                        BtnDashboardRefresh,
                        compactHeader,
                        HorizontalAlignment.Left,
                        HorizontalAlignment.Right,
                        8);
                }
            }

            if (DashboardControlsHeaderGrid != null && btnStart != null)
            {
                bool compactControls = width < 540;
                if (_isCompactControls != compactControls)
                {
                    _isCompactControls = compactControls;
                    ApplyResponsiveTwoColumnLayout(
                        DashboardControlsHeaderGrid,
                        btnStart,
                        compactControls,
                        HorizontalAlignment.Stretch,
                        HorizontalAlignment.Right,
                        10);
                }
            }

            if (DashboardPrimaryLinkGrid != null && DashboardSecondaryLinkGrid != null && btnCopyLan != null && btnCopyLocal != null)
            {
                bool compactLinks = width < 560;
                if (_isCompactLinks != compactLinks)
                {
                    _isCompactLinks = compactLinks;
                    ApplyResponsiveTwoColumnLayout(DashboardPrimaryLinkGrid, btnCopyLan, compactLinks, HorizontalAlignment.Left, HorizontalAlignment.Right, 6);
                    ApplyResponsiveTwoColumnLayout(DashboardSecondaryLinkGrid, btnCopyLocal, compactLinks, HorizontalAlignment.Left, HorizontalAlignment.Right, 6);
                }
            }

            bool singleColumn = width < 620;
            if (_isSingleColumn != singleColumn)
            {
                _isSingleColumn = singleColumn;
                ApplyThreeCardGridLayout(DashboardStatusGrid, CardStatusStream, CardStatusFfmpeg, CardStatusMtx, singleColumn);
                ApplyThreeCardGridLayout(DashboardDiagnosticsGrid, DiagFfmpegPanel, DiagMtxPanel, DiagRtspPanel, singleColumn);
            }
        }

        private static void ApplyThreeCardGridLayout(
            Grid grid,
            FrameworkElement first,
            FrameworkElement second,
            FrameworkElement third,
            bool singleColumn)
        {
            if (grid == null || first == null || second == null || third == null) return;
            grid.ColumnDefinitions.Clear();
            grid.RowDefinitions.Clear();
            if (singleColumn)
            {
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                for (int i = 0; i < 3; i++)
                    grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                SetGridPosition(first, 0, 0);
                SetGridPosition(second, 1, 0);
                SetGridPosition(third, 2, 0);
            }
            else
            {
                for (int i = 0; i < 3; i++)
                    grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                SetGridPosition(first, 0, 0);
                SetGridPosition(second, 0, 1);
                SetGridPosition(third, 0, 2);
            }
        }

        private static void ApplyResponsiveTwoColumnLayout(
            Grid grid,
            FrameworkElement secondControl,
            bool compact,
            HorizontalAlignment compactAlignment,
            HorizontalAlignment wideAlignment,
            double compactTopMargin)
        {
            grid.ColumnDefinitions.Clear();
            grid.RowDefinitions.Clear();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            if (compact)
            {
                grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                SetGridPosition(secondControl, 1, 0);
                secondControl.HorizontalAlignment = compactAlignment;
                secondControl.Margin = new Thickness(0, compactTopMargin, 0, 0);
            }
            else
            {
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                SetGridPosition(secondControl, 0, 1);
                secondControl.HorizontalAlignment = wideAlignment;
                secondControl.Margin = new Thickness(0);
            }
        }

        private static void SetGridPosition(FrameworkElement element, int row, int column)
        {
            Grid.SetRow(element, row);
            Grid.SetColumn(element, column);
        }
    }
}
