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


        private void ApplyAgentConfiguration(AgentConfigurationDto configuration)
        {
            InvokeSafe(() =>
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
            _agentPairingService = new AgentPairingService(
                Path.Combine(AppDataPath, "remote-devices.dat"));
            _remoteManagementHost = new RemoteManagementHost(
                agentApplicationService,
                new RemoteManagementOptions { Enabled = false, Port = 8890 },
                _agentPairingService);

            chkRemoteManagement.Toggled += async (sender, args) =>
            {
                if (isLoading) return;

                chkRemoteManagement.IsEnabled = false;
                try
                {
                    if (chkRemoteManagement.IsOn)
                    {
                        var started = await _remoteManagementHost.StartAsync();
                        txtRemoteManagementStatus.Text = started
                            ? "API ativa somente nesta máquina: http://127.0.0.1:8890"
                            : "A API não foi iniciada.";
                        btnGeneratePairingCode.IsEnabled = started;
                    }
                    else
                    {
                        await _remoteManagementHost.StopAsync();
                        txtRemoteManagementStatus.Text = "Desativado.";
                        txtPairingCode.Text = "--------";
                        btnGeneratePairingCode.IsEnabled = false;
                    }
                }
                catch (Exception ex)
                {
                    chkRemoteManagement.IsOn = false;
                    txtRemoteManagementStatus.Text = "Falha ao iniciar a API: " + ex.Message;
                    btnGeneratePairingCode.IsEnabled = false;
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

        private async Task StopRemoteManagementAsync()
        {
            if (_remoteManagementHost != null)
                await _remoteManagementHost.StopAsync();
        }
    }
}
