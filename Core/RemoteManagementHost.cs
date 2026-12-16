using System;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Threading;
using System.Threading.Tasks;
using System.Security.Cryptography.X509Certificates;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Server.Kestrel.Core;

namespace ScreenToRTSP.Core
{
    /// <summary>
    /// Optional ASP.NET Core management API. It is deliberately not started by the
    /// WinUI application yet; callers must explicitly enable and start it.
    /// The initial listener is restricted to loopback until secure pairing and TLS
    /// configuration are implemented.
    /// </summary>
    public sealed class RemoteManagementHost : IAsyncDisposable
    {
        private readonly AgentApplicationService _agent;
        private readonly RemoteManagementOptions _options;
        private readonly AgentPairingService _pairingService;
        private readonly X509Certificate2 _certificate;
        private readonly Action _startStreaming;
        private readonly Action _stopStreaming;
        private WebApplication _application;

        public RemoteManagementHost(
            AgentApplicationService agent,
            RemoteManagementOptions options,
            AgentPairingService pairingService,
            X509Certificate2 certificate = null,
            Action startStreaming = null,
            Action stopStreaming = null)
        {
            _agent = agent ?? throw new ArgumentNullException(nameof(agent));
            _options = options ?? throw new ArgumentNullException(nameof(options));
            _pairingService = pairingService ?? throw new ArgumentNullException(nameof(pairingService));
            _certificate = certificate;
            _startStreaming = startStreaming;
            _stopStreaming = stopStreaming;
        }

        public bool IsRunning => _application != null;

        public async Task<bool> StartAsync(CancellationToken cancellationToken = default)
        {
            if (!_options.Enabled)
                return false;

            if (_application != null)
                return true;

            _options.Validate();

            var builder = WebApplication.CreateSlimBuilder(new WebApplicationOptions
            {
                Args = Array.Empty<string>(),
                ApplicationName = typeof(RemoteManagementHost).Assembly.FullName
            });

            builder.WebHost.ConfigureKestrel(server =>
            {
                if (_options.ListenOnLan)
                {
                    if (_certificate == null || !_certificate.HasPrivateKey)
                        throw new InvalidOperationException("HTTPS exige um certificado local válido antes de liberar o acesso pela rede.");
                    var privateAddresses = GetPrivateAddresses();
                    if (privateAddresses.Length == 0)
                        throw new InvalidOperationException("Nenhum endereço privado de rede foi encontrado para o gerenciamento remoto.");

                    foreach (var address in privateAddresses)
                    {
                        server.Listen(address, _options.Port, listen =>
                        {
                            listen.Protocols = HttpProtocols.Http1;
                            listen.UseHttps(_certificate);
                        });
                    }
                }
                else
                {
                    server.Listen(IPAddress.Loopback, _options.Port, listen =>
                    {
                        listen.Protocols = HttpProtocols.Http1;
                    });
                }
            });

            var app = builder.Build();

            app.Use(async (context, next) =>
            {
                if (string.Equals(context.Request.Path.Value, "/api/v1/pair", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(context.Request.Path.Value, "/api/v1/pair/challenge", StringComparison.OrdinalIgnoreCase))
                {
                    await next();
                    return;
                }

                if (!TryGetBearerToken(context, out var token) || !_pairingService.IsValid(token))
                {
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    await context.Response.WriteAsJsonAsync(new
                    {
                        error = "unauthorized",
                        message = "Credencial de dispositivo inválida."
                    }, cancellationToken);
                    return;
                }

                await next();
            });

            app.MapPost("/api/v1/pair/challenge", (PairingChallengeRequest request) =>
            {
                if (request == null || _certificate == null)
                    return Results.BadRequest(new { error = "pairing_challenge_unavailable" });

                try
                {
                    var fingerprint = Convert.ToHexString(
                        System.Security.Cryptography.SHA256.HashData(_certificate.RawData));
                    return Results.Ok(_pairingService.CreateChallengeProof(request.ClientNonce, fingerprint));
                }
                catch (ArgumentException ex)
                {
                    return Results.BadRequest(new { error = "invalid_challenge", message = ex.Message });
                }
                catch (InvalidOperationException ex)
                {
                    return Results.Conflict(new { error = "pairing_unavailable", message = ex.Message });
                }
            });

            app.MapPost("/api/v1/pair", (AgentPairingRequest request) =>
            {
                if (request == null)
                    return Results.BadRequest(new { error = "invalid_request" });

                var pairingResult = _pairingService.CompletePairing(request.PairingCode, request.DeviceName);
                if (!pairingResult.IsSuccessful)
                    return Results.Json(new { error = "pairing_failed", message = pairingResult.Message }, statusCode: StatusCodes.Status401Unauthorized);

                return Results.Ok(new
                {
                    accessToken = pairingResult.AccessToken,
                    tokenType = "Bearer",
                    message = pairingResult.Message
                });
            });

            app.MapGet("/api/v1/devices", () => Results.Ok(_pairingService.GetPairedDevices()));
            app.MapDelete("/api/v1/devices/{deviceId}", (string deviceId) =>
                _pairingService.RevokeDevice(deviceId)
                    ? Results.NoContent()
                    : Results.NotFound());

            app.MapPut("/api/v1/device/configuration", (AgentConfigurationDto configuration) =>
            {
                try
                {
                    _agent.UpdateConfiguration(configuration);
                    return Results.Ok(new AgentCommandResultDto
                    {
                        Succeeded = true,
                        Message = "Configuração atualizada.",
                        CompletedAt = DateTimeOffset.UtcNow
                    });
                }
                catch (ArgumentException ex)
                {
                    return Results.BadRequest(new { error = "invalid_configuration", message = ex.Message });
                }
                catch (InvalidOperationException ex)
                {
                    return Results.Conflict(new { error = "configuration_update_unavailable", message = ex.Message });
                }
            });

            app.MapGet("/api/v1/device/status", () => Results.Ok(_agent.GetStatus()));
            app.MapGet("/api/v1/device/configuration", () => Results.Ok(_agent.GetConfiguration()));
            app.MapPost("/api/v1/stream/start", () =>
            {
                try
                {
                    if (_startStreaming != null) _startStreaming();
                    else _agent.StartStreaming();

                    return Results.Ok(new AgentCommandResultDto
                    {
                        Succeeded = true,
                        Message = "Transmissão iniciada ou já estava ativa.",
                        CompletedAt = DateTimeOffset.UtcNow
                    });
                }
                catch (InvalidOperationException ex)
                {
                    return Results.Conflict(new { error = "stream_start_unavailable", message = ex.Message });
                }
                catch (Exception)
                {
                    return Results.Problem(
                        title: "Não foi possível iniciar a transmissão.",
                        statusCode: StatusCodes.Status500InternalServerError);
                }
            });
            app.MapPost("/api/v1/stream/stop", () =>
            {
                try
                {
                    if (_stopStreaming != null) _stopStreaming();
                    else _agent.StopStreaming();

                    return Results.Ok(new AgentCommandResultDto
                    {
                        Succeeded = true,
                        Message = "Solicitação de parada concluída.",
                        CompletedAt = DateTimeOffset.UtcNow
                    });
                }
                catch (InvalidOperationException ex)
                {
                    return Results.Conflict(new { error = "stream_stop_unavailable", message = ex.Message });
                }
                catch (Exception)
                {
                    return Results.Problem(
                        title: "Não foi possível parar a transmissão.",
                        statusCode: StatusCodes.Status500InternalServerError);
                }
            });

            try
            {
                await app.StartAsync(cancellationToken);
                _application = app;
                return true;
            }
            catch
            {
                await app.DisposeAsync();
                throw;
            }
        }

        public async Task StopAsync(CancellationToken cancellationToken = default)
        {
            if (_application == null)
                return;

            var app = _application;
            _application = null;
            await app.StopAsync(cancellationToken);
            await app.DisposeAsync();
        }

        public async ValueTask DisposeAsync()
        {
            await StopAsync();
            _certificate?.Dispose();
        }

        private static IPAddress[] GetPrivateAddresses()
        {
            return NetworkInterface.GetAllNetworkInterfaces()
                .Where(adapter => adapter.OperationalStatus == OperationalStatus.Up &&
                                  adapter.NetworkInterfaceType != NetworkInterfaceType.Loopback &&
                                  adapter.NetworkInterfaceType != NetworkInterfaceType.Tunnel)
                .SelectMany(adapter => adapter.GetIPProperties().UnicastAddresses)
                .Select(address => address.Address)
                .Where(address => address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork
                    ? IsPrivateIpv4(address)
                    : address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetworkV6 && address.IsIPv6UniqueLocal)
                .Distinct()
                .ToArray();
        }

        private static bool IsPrivateIpv4(IPAddress address)
        {
            var bytes = address.GetAddressBytes();
            return bytes[0] == 10 ||
                   (bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31) ||
                   (bytes[0] == 192 && bytes[1] == 168);
        }

        private static bool TryGetBearerToken(HttpContext context, out string token)
        {
            token = null;
            var header = context.Request.Headers.Authorization.ToString();
            const string prefix = "Bearer ";
            if (string.IsNullOrWhiteSpace(header) ||
                !header.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                return false;

            token = header.Substring(prefix.Length).Trim();
            return token.Length > 0;
        }
    }

    public sealed class PairingChallengeRequest
    {
        public string ClientNonce { get; set; }
    }

    public sealed class AgentPairingRequest
    {
        public string PairingCode { get; set; }
        public string DeviceName { get; set; }
    }
}
