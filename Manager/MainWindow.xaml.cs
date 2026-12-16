using System;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;

namespace ScreenToRTSP.Manager
{
    public sealed partial class MainWindow : Window
    {
        private AgentApiClient _client;
        private readonly ManagerCredentialStore _credentialStore = new ManagerCredentialStore();
        private readonly AgentDiscoveryService _discoveryService = new AgentDiscoveryService();
        private string _activeAgentUrl;

        public MainWindow()
        {
            InitializeComponent();
            Title = "ScreenToRTSP Manager";
        }

        private string GetSelectedAgentUrl()
        {
            if (AgentsList.SelectedItem is DiscoveredAgent selected)
                return selected.Url;

            var manualAddress = AgentUrlBox.Text?.Trim();
            if (!string.IsNullOrWhiteSpace(manualAddress))
                return manualAddress;

            throw new InvalidOperationException("Selecione um Agent encontrado na rede ou informe um endereço manualmente.");
        }

        private Uri GetSelectedAgentUri()
        {
            var address = GetSelectedAgentUrl();
            if (!Uri.TryCreate(address, UriKind.Absolute, out var uri) ||
                uri.Scheme != Uri.UriSchemeHttps)
                throw new InvalidOperationException("Informe um endereço HTTPS válido do Agent.");
            return uri;
        }

        private void CreateClient()
        {
            var uri = GetSelectedAgentUri();
            if (_activeAgentUrl != null &&
                string.Equals(_activeAgentUrl, uri.ToString().TrimEnd('/'), StringComparison.OrdinalIgnoreCase) &&
                _client != null)
                return;

            if (!_credentialStore.TryGet(uri.ToString().TrimEnd('/'), out var fingerprint, out var savedToken))
                throw new InvalidOperationException("Este Agent ainda não está pareado. Informe o código exibido no Agent.");

            _client?.Dispose();
            _client = new AgentApiClient(uri, fingerprint);
            _client.SetAccessToken(savedToken);
            _activeAgentUrl = uri.ToString().TrimEnd('/');
        }

        private async void DiscoverButton_Click(object sender, RoutedEventArgs e)
        {
            DiscoverButton.IsEnabled = false;
            DiscoveryStatusText.Text = "Procurando Agents na rede local...";
            try
            {
                var agents = await _discoveryService.DiscoverAsync(TimeSpan.FromSeconds(5));
                AgentsList.ItemsSource = agents;
                if (agents.Length > 0)
                {
                    AgentsList.SelectedIndex = 0;
                    DiscoveryStatusText.Text = $"{agents.Length} Agent(s) encontrado(s). Selecione um dispositivo para parear ou conectar.";
                }
                else
                {
                    DiscoveryStatusText.Text = "Nenhum Agent encontrado. Confirme se o gerenciamento remoto está ativo no Agent e se os computadores estão na mesma rede.";
                }
            }
            catch (Exception ex)
            {
                DiscoveryStatusText.Text = "Falha na descoberta: " + ex.Message;
            }
            finally
            {
                DiscoverButton.IsEnabled = true;
            }
        }

        private async void PairButton_Click(object sender, RoutedEventArgs e)
        {
            AgentPairingOutcome outcome = null;
            try
            {
                var uri = GetSelectedAgentUri();
                PairButton.IsEnabled = false;
                outcome = await AgentApiClient.PairWithCodeAsync(
                    uri,
                    PairingCodeBox.Text?.Trim(),
                    Environment.MachineName);

                _client?.Dispose();
                _client = outcome.Client;
                _activeAgentUrl = uri.ToString().TrimEnd('/');
                _credentialStore.Save(_activeAgentUrl, outcome.CertificateFingerprint, outcome.AccessToken);
                PairingCodeBox.Text = string.Empty;
                FeedbackText.Text = "Pareamento concluído. Este computador foi autorizado e a identidade do Agent foi salva com segurança.";
                await RefreshStatusAsync();
            }
            catch (Exception ex)
            {
                outcome?.Client?.Dispose();
                FeedbackText.Text = ex.Message;
            }
            finally
            {
                PairButton.IsEnabled = true;
            }
        }

        private async void RefreshButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                CreateClient();
                await RefreshStatusAsync();
            }
            catch (Exception ex)
            {
                FeedbackText.Text = ex.Message;
            }
        }

        private async void StartButton_Click(object sender, RoutedEventArgs e) =>
            await ExecuteCommandAsync(() => _client.StartAsync());

        private async void StopButton_Click(object sender, RoutedEventArgs e) =>
            await ExecuteCommandAsync(() => _client.StopAsync());

        private async Task ExecuteCommandAsync(Func<Task> command)
        {
            try
            {
                CreateClient();
                await command();
                await RefreshStatusAsync();
            }
            catch (Exception ex)
            {
                FeedbackText.Text = ex.Message;
            }
        }

        private async void RevokeDeviceButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                CreateClient();
                if (PairedDevicesList.SelectedItem is not AgentPairedDevice selected)
                    throw new InvalidOperationException("Selecione um Manager pareado para revogar.");
                await _client.RevokeDeviceAsync(selected.DeviceId);
                await RefreshStatusAsync();
                FeedbackText.Text = "Credencial do Manager revogada.";
            }
            catch (Exception ex)
            {
                FeedbackText.Text = ex.Message;
            }
        }

        private async Task RefreshStatusAsync()
        {
            if (_client == null)
                CreateClient();

            var status = await _client.GetStatusAsync();
            StatusText.Text =
                $"Transmissão: {(status.IsTransmitting ? "Ativa" : "Parada")}\n" +
                $"FFmpeg: {(status.FfmpegRunning ? "Executando" : "Parado")}\n" +
                $"MediaMTX: {(status.MediaMtxRunning ? "Executando" : "Parado")}\n" +
                $"Stream: {status.StreamName}\n" +
                $"Porta RTSP: {status.RtspPort}\n" +
                $"Captura: {status.CaptureBackend}\n" +
                $"Atualizado: {status.ReportedAt:yyyy-MM-dd HH:mm:ss} UTC";

            var pairedDevices = await _client.GetPairedDevicesAsync();
            PairedDevicesList.Items.Clear();
            foreach (var device in pairedDevices)
                PairedDevicesList.Items.Add(device);

            FeedbackText.Text = "Conectado ao Agent.";
        }
    }
}
