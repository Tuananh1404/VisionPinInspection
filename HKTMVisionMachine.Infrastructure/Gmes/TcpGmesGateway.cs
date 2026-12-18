using System;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using HKTMVisionMachine.Application.Abstractions;
using HKTMVisionMachine.Domain.Enums;

namespace HKTMVisionMachine.Infrastructure.Gmes
{
    /// <summary>
    /// Ket noi TCP toi GMES (HostMes:PortMes). Gui chuoi UTF-8 nguyen ven, nhan du lieu bang mot vong doc nen.
    /// Chua tach khung ban tin vi chua co dac ta giao thuc: moi lan doc duoc bao gom nguyen khoi nhan duoc.
    /// </summary>
    public sealed class TcpGmesGateway : IGmesGateway
    {
        private const string LogSource = "GMES";
        private const int DefaultConnectTimeoutMs = 3000;

        private readonly GmesOptions _options;
        private readonly IAppLogger _logger;
        private readonly object _syncRoot = new object();
        private readonly SemaphoreSlim _sendGate = new SemaphoreSlim(1, 1);

        private TcpClient _client;
        private CancellationTokenSource _readCts;
        private volatile ConnectionStatus _status = ConnectionStatus.Disconnected;

        public TcpGmesGateway(GmesOptions options, IAppLogger logger)
        {
            _options = options;
            _logger = logger;
        }

        public event Action<string> MessageReceived;
        public event Action<ConnectionStatus> StatusChanged;

        public ConnectionStatus Status
        {
            get { return _status; }
        }

        public string Endpoint
        {
            get { return (_options.HostMes ?? "?") + ":" + _options.PortMes; }
        }

        public async Task<bool> ConnectAsync()
        {
            Close();

            if (string.IsNullOrWhiteSpace(_options.HostMes) || _options.PortMes <= 0)
            {
                SetStatus(ConnectionStatus.Error);
                _logger.Error(LogSource, "HostMes / PortMes is not configured");
                return false;
            }

            SetStatus(ConnectionStatus.Connecting);
            var client = new TcpClient();
            try
            {
                int ms = _options.ConnectTimeoutMilliseconds > 0 ? _options.ConnectTimeoutMilliseconds : DefaultConnectTimeoutMs;
                Task connect = client.ConnectAsync(_options.HostMes, _options.PortMes);
                if (await Task.WhenAny(connect, Task.Delay(ms)) != connect)
                {
                    client.Close();
                    var observed = connect.ContinueWith(t => { var ignored = t.Exception; }, TaskContinuationOptions.OnlyOnFaulted);
                    throw new TimeoutException("connect timeout after " + ms + " ms");
                }

                await connect;
            }
            catch (Exception ex)
            {
                client.Close();
                SetStatus(ConnectionStatus.Error);
                _logger.Error(LogSource, "TCP connection to " + Endpoint + " failed: " + ex.Message);
                return false;
            }

            client.NoDelay = true;
            var cts = new CancellationTokenSource();
            lock (_syncRoot)
            {
                _client = client;
                _readCts = cts;
            }

            SetStatus(ConnectionStatus.Connected);
            var reader = Task.Run(() => ReadLoopAsync(client, cts.Token));
            return true;
        }

        public void Disconnect()
        {
            Close();
            SetStatus(ConnectionStatus.Disconnected);
        }

        public async Task<bool> SendAsync(string message)
        {
            TcpClient client;
            lock (_syncRoot)
            {
                client = _client;
            }

            if (client == null || !client.Connected)
            {
                return false;
            }

            byte[] data = Encoding.UTF8.GetBytes(message ?? string.Empty);
            await _sendGate.WaitAsync();
            try
            {
                await client.GetStream().WriteAsync(data, 0, data.Length);
                return true;
            }
            catch (Exception ex)
            {
                _logger.Error(LogSource, "Send failed: " + ex.Message);
                Close();
                SetStatus(ConnectionStatus.Error);
                return false;
            }
            finally
            {
                _sendGate.Release();
            }
        }

        private async Task ReadLoopAsync(TcpClient client, CancellationToken token)
        {
            var buffer = new byte[8192];
            try
            {
                NetworkStream stream = client.GetStream();
                while (!token.IsCancellationRequested)
                {
                    int read = await stream.ReadAsync(buffer, 0, buffer.Length, token);
                    if (read <= 0)
                    {
                        break; // GMES dong ket noi
                    }

                    var handler = MessageReceived;
                    if (handler != null)
                    {
                        handler(Encoding.UTF8.GetString(buffer, 0, read));
                    }
                }
            }
            catch (Exception ex)
            {
                if (token.IsCancellationRequested)
                {
                    return; // Disconnect() chu dong dong socket
                }

                _logger.Warn(LogSource, "Read stopped: " + ex.Message);
            }

            if (token.IsCancellationRequested)
            {
                return;
            }

            bool wasCurrent;
            lock (_syncRoot)
            {
                wasCurrent = ReferenceEquals(_client, client);
            }

            if (wasCurrent)
            {
                Close();
                _logger.Warn(LogSource, "GMES closed the connection");
                SetStatus(ConnectionStatus.Disconnected);
            }
        }

        private void Close()
        {
            lock (_syncRoot)
            {
                if (_readCts != null)
                {
                    _readCts.Cancel();
                    _readCts = null;
                }

                if (_client != null)
                {
                    _client.Close();
                    _client = null;
                }
            }
        }

        private void SetStatus(ConnectionStatus status)
        {
            if (_status == status)
            {
                return;
            }

            _status = status;
            var handler = StatusChanged;
            if (handler != null)
            {
                handler(status);
            }
        }
    }
}
