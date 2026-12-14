using System;

namespace ScreenToRTSP.Core
{
    public sealed class RemoteManagementOptions
    {
        public bool Enabled { get; set; } = false;
        public int Port { get; set; } = 8890;
        public bool ListenOnLan { get; set; } = false;

        public void Validate()
        {
            if (Port < 1 || Port > 65535)
                throw new ArgumentOutOfRangeException(nameof(Port), "A porta deve estar entre 1 e 65535.");
        }
    }

    public interface IAgentTokenValidator
    {
        bool IsValid(string token);
    }
}
