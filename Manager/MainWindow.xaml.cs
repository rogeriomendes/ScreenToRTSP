using System;
using Microsoft.UI.Xaml;

namespace ScreenToRTSP.Manager
{
    public sealed partial class MainWindow : Window
    {
        private AgentApiClient _client;
        private readonly ManagerCredentialStore _credentialStore = new ManagerCredentialStore();

        public MainWindow()
        {
            InitializeComponent();
            Title = "ScreenToRTSP Manager";
        }

        private void CreateClient()
        {
            var address = AgentUrlBox.Text?.Trim();
            if (!Uri.TryCreate(address, UriKind.Absolute, out var uri) ||
                (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
                throw new InvalidOperationException("Informe um endereço HTTP/HTTPS válido do Agent.");

            var fingerprint = FingerprintBox.Text?.Trim();
            if (uri.Scheme == Uri.UriSchemeHttps && string.IsNullOrWhiteSpace(fingerprint))
                throw new InvalidOperationException("Informe a impressão digital SHA-256 exibida pelo Agent para validar o certificado.");

            _client?.Dispose();
            _client = new AgentApiClient(uri, fingerprint);
            if (!string.IsNullOrWhiteSpace(TokenBox.Password))
            {
                _client.SetAccessToken(TokenBox.Password.Trim());
            }
            else if (_credentialStore.TryGet(uri.ToString(), fingerprint, out var savedToken))
            {
                TokenBox.Password = savedToken;
                _client.SetAccessToken(savedToken);
            }
        }

        private async void PairButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                CreateClient();
                var token = await _client.PairAsync(PairingCodeBox.Text?.Trim(), Environment.MachineName);
                TokenBox.Password = token;
                _credentialStore.Save(AgentUrlBox.Text, FingerprintBox.Text, token);
                FeedbackText.Text = "Pareamento concluído. Token protegido com DPAPI neste usuário do Windows.";
                await RefreshStatusAsync();
            }
            catch (Exception ex)
            {
                FeedbackText.Text = ex.Message;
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

        private async System.Threading.Tasks.Task ExecuteCommandAsync(Func<System.Threading.Tasks.Task> command)
        {
            try
            {
                CreateClient();
                if (string.IsNullOrWhiteSpace(TokenBox.Password))
                    throw new InvalidOperationException("Faça o pareamento ou informe um token válido.");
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
            catch (Exception ex) { FeedbackText.Text = ex.Message; }
        }

        private async System.Threading.Tasks.Task RefreshStatusAsync()
        {
            if (_client == null) CreateClient();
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
            foreach (var device in pairedDevices) PairedDevicesList.Items.Add(device);
            FeedbackText.Text = "Conectado ao Agent.";
        }
    }
}
