using System;
using ScreenToRTSP.Core;
using Xunit;

namespace ScreenToRTSP.Tests
{
    public sealed class AgentApplicationServiceTests
    {
        [Fact]
        public void GetConfiguration_ExcludesAuthenticationCredentials()
        {
            var config = CreateConfig();
            config.UseAuth = true;
            config.Username = "operator";
            config.Password = "do-not-export";

            using var orchestrator = new StreamOrchestrator(new FakeRuntime());
            var service = new AgentApplicationService(() => config, orchestrator, () => new AgentStatusDto());

            var result = service.GetConfiguration();

            Assert.True(result.AuthenticationEnabled);
            Assert.DoesNotContain("operator", System.Text.Json.JsonSerializer.Serialize(result));
            Assert.DoesNotContain("do-not-export", System.Text.Json.JsonSerializer.Serialize(result));
        }

        [Fact]
        public void StartStreaming_UsesLatestConfiguration()
        {
            var runtime = new FakeRuntime();
            var config = CreateConfig();
            using var orchestrator = new StreamOrchestrator(runtime);
            var service = new AgentApplicationService(() => config, orchestrator, () => new AgentStatusDto());

            service.StartStreaming();

            Assert.Equal(1, runtime.GenerateCount);
            Assert.Equal(1, runtime.MediaMtxStartCount);
            Assert.Equal(1, runtime.FfmpegStartCount);
        }

        [Fact]
        public void StopStreaming_StopsRuntime()
        {
            var runtime = new FakeRuntime();
            using var orchestrator = new StreamOrchestrator(runtime);
            var service = new AgentApplicationService(() => CreateConfig(), orchestrator, () => new AgentStatusDto());

            service.StopStreaming();

            Assert.Equal(1, runtime.StopCount);
        }

        [Fact]
        public void GetStatus_UsesStatusProvider()
        {
            var expected = new AgentStatusDto { IsTransmitting = true };
            using var orchestrator = new StreamOrchestrator(new FakeRuntime());
            var service = new AgentApplicationService(() => CreateConfig(), orchestrator, () => expected);

            Assert.Same(expected, service.GetStatus());
        }


        [Fact]
        public void UpdateConfiguration_ValidatesAndDelegatesConfiguration()
        {
            AgentConfigurationDto received = null;
            using var orchestrator = new StreamOrchestrator(new FakeRuntime());
            var service = new AgentApplicationService(
                () => CreateConfig(), orchestrator, () => new AgentStatusDto(),
                configuration => received = configuration);
            var configuration = new AgentConfigurationDto
            {
                RtspPort = "8555",
                StreamName = "front_desk",
                FramesPerSecond = "20",
                QualityIndex = 1,
                EncoderIndex = 0,
                MonitorIndex = 0
            };

            service.UpdateConfiguration(configuration);

            Assert.Same(configuration, received);
        }

        [Fact]
        public void UpdateConfiguration_RejectsInvalidPort()
        {
            using var orchestrator = new StreamOrchestrator(new FakeRuntime());
            var service = new AgentApplicationService(
                () => CreateConfig(), orchestrator, () => new AgentStatusDto(), _ => { });
            var configuration = new AgentConfigurationDto
            {
                RtspPort = "70000",
                StreamName = "camera",
                FramesPerSecond = "20"
            };

            Assert.Throws<ArgumentException>(() => service.UpdateConfiguration(configuration));
        }

        private static StreamConfig CreateConfig() => new StreamConfig
        {
            AppDataPath = "C:\\ScreenToRTSP",
            Port = "8554",
            StreamName = "camera1",
            Fps = "20"
        };

        private sealed class FakeRuntime : IStreamRuntime
        {
            public int GenerateCount { get; private set; }
            public int MediaMtxStartCount { get; private set; }
            public int FfmpegStartCount { get; private set; }
            public int StopCount { get; private set; }

            public void GenerateMediaMtxConfig(StreamConfig config) => GenerateCount++;
            public void LaunchMediaMtx(StreamConfig config) => MediaMtxStartCount++;
            public void LaunchFFmpeg(StreamConfig config) => FfmpegStartCount++;
            public void StopProcesses() => StopCount++;
            public void Dispose() { }
        }
    }
}
