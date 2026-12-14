using System;

namespace ScreenToRTSP.Core
{
    /// <summary>
    /// Remote management is opt-in. The first host iteration is loopback-only;
    /// LAN binding must wait for TLS, pairing approval and protected credential storage.
    /// </summary>
    public sealed class RemoteManagementOptions
    {
        public bool Enabled { get; set; } = false;
        public int Port { get; set; } = 8890;

        public void Validate()
        {
            if (Port < 1 || Port > 65535)
                throw new ArgumentOutOfRangeException(nameof(Port), "A porta deve estar entre 1 e 65535.");
        }
    }

    /// <summary>
    /// Authentication boundary. Implementations must validate a provisioned device token
    /// without storing or comparing the clear-text token directly.
    /// </summary>
    public interface IAgentTokenValidator
    {
        bool IsValid(string token);
    }
}
