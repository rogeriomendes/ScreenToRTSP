using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using ScreenToRTSP.Core;

namespace ScreenToRTSP
{
    public sealed partial class Main
    {
        private AgentPairingService _agentPairingService;
        private RemoteManagementHost _remoteManagementHost;
        private AgentCertificateStore _agentCertificateStore;
        private AgentMdnsAdvertiser _agentMdnsAdvertiser;

        // ASP.NET Core serves requests on thread-pool threads, while WinUI controls
        // are dispatcher-affine. Keep the operation synchronous for the Agent service,
        // but execute every control read/write on the owning UI thread.
        private T InvokeOnUiThread<T>(Func<T> action)
        {
            if (action == null) throw new ArgumentNullException(nameof(action));
            if (DispatcherQueue.HasThreadAccess)
                return action();

            var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
            if (!DispatcherQueue.TryEnqueue(() =>
            {
                try
                {
                    completion.TrySetResult(action());
                }
                catch (Exception ex)
                {
                    completion.TrySetException(ex);
                }
            }))
            {
                throw new InvalidOperationException("Não foi possível executar a operação na thread da interface.");
            }

            return completion.Task.GetAwaiter().GetResult();
        }

        private void InvokeOnUiThread(Action action)
        {
            if (action == null) throw new ArgumentNullException(nameof(action));
            InvokeOnUiThread(() =>
            {
                action();
                return true;
            });
        }

        private void ApplyAgentConfiguration(AgentConfigurationDto configuration)
        {
            InvokeOnUiThread(() =>
            {
                if (configuration.QualityIndex >= cmbQuality.Items.Count ||
                    configuration.EncoderIndex >= cmbEncoder.Items.Count ||
                    configuration.MonitorIndex >= cmbMonitor.Items.Count ||
                    cmbFps.Items.IndexOf(configuration.FramesPerSecond) < 0)
                    throw new ArgumentException("A configuração contém opções incompatíveis com esta versão do Agent.");

                txtPort.Text = configuration.RtspPort;
                txtStreamName.Text = configuration.StreamName;
                chkAuth.IsOn = configuration.AuthenticationEnabled;
                chkDualStream.IsOn = configuration.DualStreamEnabled;
                cmbQuality.SelectedIndex = configuration.QualityIndex;
                cmbFps.SelectedItem = configuration.FramesPerSecond;
                cmbEncoder.SelectedIndex = configuration.EncoderIndex;
                chkMouseCursor.IsOn = configuration.ShowCursor;
                cmbMonitor.SelectedIndex = configuration.MonitorIndex;
                TriggerAutoSave();
            });
        }

        private void InitializeRemoteManagement()
        {
            _agentPairingService = new AgentPairingService(Path.Combine(AppDataPath, "remote-devices.dat"));
            _agentCertificateStore = new AgentCertificateStore(Path.Combine(AppDataPath, "remote-management.pfx.dpapi"));
            chkRemoteManagementLan.IsEnabled = true;

            chkRemoteManagement.Toggled += async (sender, args) =>
            {
                if (isLoading) return;
                chkRemoteManagement.IsEnabled = false;
                try
                {
                    if (chkRemoteManagement.IsOn)
                    {
                        if (_remoteManagementHost != null)
                            await _remoteManagementHost.DisposeAsync();

                        System.Security.Cryptography.X509Certificates.X509Certificate2 certificate = null;
                        if (chkRemoteManagementLan.IsOn)
                            certificate = _agentCertificateStore.GetOrCreate();

                        _remoteManagementHost = new RemoteManagementHost(
                            agentApplicationService,
                            new RemoteManagementOptions
                            {
                                Enabled = true,
                                Port = 8890,
                                ListenOnLan = chkRemoteManagementLan.IsOn
                            },
                            _agentPairingService,
                            certificate,
                            StartRemoteStreaming,
                            StopRemoteStreaming);

                        var started = await _remoteManagementHost.StartAsync();
                        txtRemoteManagementStatus.Text = started
                            ? (chkRemoteManagementLan.IsOn
                                ? $"API HTTPS ativa na rede local, porta 8890. Computador: {Environment.MachineName}"
                                : "API ativa somente nesta máquina: http://127.0.0.1:8890")
                            : "A API não foi iniciada.";
                        txtCertificateFingerprint.Text = certificate == null
                            ? ""
                            : "SHA-256 do certificado (confira no Manager): " +
                              Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(certificate.RawData));
                        chkRemoteManagementLan.IsEnabled = false;
                        if (started && chkRemoteManagementLan.IsOn)
                        {
                            _agentMdnsAdvertiser?.Dispose();
                            _agentMdnsAdvertiser = new AgentMdnsAdvertiser(8890);
                        }
                        btnGeneratePairingCode.IsEnabled = started;
                    }
                    else
                    {
                        if (_remoteManagementHost != null)
                            await _remoteManagementHost.StopAsync();
                        txtRemoteManagementStatus.Text = "Desativado.";
                        txtPairingCode.Text = "--------";
                        txtCertificateFingerprint.Text = "";
                        _agentMdnsAdvertiser?.Dispose();
                        _agentMdnsAdvertiser = null;
                        btnGeneratePairingCode.IsEnabled = false;
                        chkRemoteManagementLan.IsEnabled = true;
                    }
                }
                catch (Exception ex)
                {
                    chkRemoteManagement.IsOn = false;
                    _agentMdnsAdvertiser?.Dispose();
                    _agentMdnsAdvertiser = null;
                    txtRemoteManagementStatus.Text = "Falha ao iniciar a API: " + ex.Message;
                    btnGeneratePairingCode.IsEnabled = false;
                    chkRemoteManagementLan.IsEnabled = true;
                }
                finally
                {
                    chkRemoteManagement.IsEnabled = true;
                }
            };

            btnGeneratePairingCode.Click += (sender, args) =>
            {
                if (_remoteManagementHost?.IsRunning != true) return;
                var code = _agentPairingService.BeginPairing();
                txtPairingCode.Text = code;
                CopyToClipboard(code);
                txtRemoteManagementStatus.Text = "Código gerado e copiado. Expira em 5 minutos.";
            };
        }

        // Remote commands must use the same WinUI lifecycle as local controls so
        // isTransmitting, watchdog, dashboard and RTSP links stay synchronized.
        private void StartRemoteStreaming()
        {
            InvokeOnUiThread(() =>
            {
                if (isTransmitting) return;
                StartStreamingCore();
            });
        }

        private void StopRemoteStreaming()
        {
            InvokeOnUiThread(() =>
            {
                if (!isTransmitting) return;
                BtnStop_Click(null, null);
            });
        }

        private async Task StopRemoteManagementAsync()
        {
            _agentMdnsAdvertiser?.Dispose();
            _agentMdnsAdvertiser = null;
            if (_remoteManagementHost != null)
                await _remoteManagementHost.StopAsync();
        }
    }
}
