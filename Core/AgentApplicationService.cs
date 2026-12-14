using System;

namespace ScreenToRTSP.Core
{
    public sealed class AgentApplicationService
    {
        private readonly Func<StreamConfig> _configurationProvider;
        private readonly Func<AgentStatusDto> _statusProvider;
        private readonly StreamOrchestrator _streamOrchestrator;
        private readonly Action<AgentConfigurationDto> _configurationUpdater;

        public AgentApplicationService(
            Func<StreamConfig> configurationProvider,
            StreamOrchestrator streamOrchestrator,
            Func<AgentStatusDto> statusProvider,
            Action<AgentConfigurationDto> configurationUpdater = null)
        {
            _configurationProvider = configurationProvider ?? throw new ArgumentNullException(nameof(configurationProvider));
            _streamOrchestrator = streamOrchestrator ?? throw new ArgumentNullException(nameof(streamOrchestrator));
            _statusProvider = statusProvider ?? throw new ArgumentNullException(nameof(statusProvider));
            _configurationUpdater = configurationUpdater;
        }

        public AgentConfigurationDto GetConfiguration() =>
            AgentConfigurationDto.FromStreamConfig(_configurationProvider());

        public void UpdateConfiguration(AgentConfigurationDto configuration)
        {
            if (configuration == null) throw new ArgumentNullException(nameof(configuration));
            if (_configurationUpdater == null)
                throw new InvalidOperationException("A atualização remota de configuração não está habilitada.");
            if (!int.TryParse(configuration.RtspPort, out var port) || port < 1 || port > 65535)
                throw new ArgumentException("A porta RTSP deve estar entre 1 e 65535.", nameof(configuration));
            if (string.IsNullOrWhiteSpace(configuration.StreamName) || configuration.StreamName.Length > 64 ||
                configuration.StreamName.Contains('/') || configuration.StreamName.Contains((char)92) ||
                configuration.StreamName.Contains(' '))
                throw new ArgumentException("O nome do stream é inválido.", nameof(configuration));
            if (!int.TryParse(configuration.FramesPerSecond, out var fps) || fps < 1 || fps > 60)
                throw new ArgumentException("O FPS deve estar entre 1 e 60.", nameof(configuration));
            if (configuration.QualityIndex < 0 || configuration.EncoderIndex < 0 || configuration.MonitorIndex < 0)
                throw new ArgumentException("Os índices de configuração não podem ser negativos.", nameof(configuration));

            _configurationUpdater(configuration);
        }

        public AgentStatusDto GetStatus() => _statusProvider();

        public void StartStreaming()
        {
            var config = _configurationProvider();
            if (config == null) throw new InvalidOperationException("A configuração de transmissão não está disponível.");
            _streamOrchestrator.Start(config);
        }

        public void StopStreaming() => _streamOrchestrator.Stop();
    }
}
