using System;

namespace ScreenToRTSP.Core
{
    /// <summary>
    /// Application boundary for local and future remote management operations.
    /// It contains no UI dependencies and does not expose network endpoints.
    /// </summary>
    public sealed class AgentApplicationService
    {
        private readonly Func<StreamConfig> _configurationProvider;
        private readonly Func<AgentStatusDto> _statusProvider;
        private readonly StreamOrchestrator _streamOrchestrator;

        public AgentApplicationService(
            Func<StreamConfig> configurationProvider,
            StreamOrchestrator streamOrchestrator,
            Func<AgentStatusDto> statusProvider)
        {
            _configurationProvider = configurationProvider ?? throw new ArgumentNullException(nameof(configurationProvider));
            _streamOrchestrator = streamOrchestrator ?? throw new ArgumentNullException(nameof(streamOrchestrator));
            _statusProvider = statusProvider ?? throw new ArgumentNullException(nameof(statusProvider));
        }

        public AgentConfigurationDto GetConfiguration()
        {
            return AgentConfigurationDto.FromStreamConfig(_configurationProvider());
        }

        public AgentStatusDto GetStatus()
        {
            return _statusProvider();
        }

        public void StartStreaming()
        {
            var config = _configurationProvider();
            if (config == null) throw new InvalidOperationException("A configuração de transmissão não está disponível.");

            _streamOrchestrator.Start(config);
        }

        public void StopStreaming()
        {
            _streamOrchestrator.Stop();
        }
    }
}
