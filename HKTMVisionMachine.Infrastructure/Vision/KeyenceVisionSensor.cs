using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using HKTMVisionMachine.Application.Abstractions;
using HKTMVisionMachine.Domain.Models;
using HKTMVisionMachine.Domain.Enums;
using HKTMVisionMachine.Domain.Inspection;

namespace HKTMVisionMachine.Infrastructure.Vision
{
    /// <summary>
    /// Cam bien Keyence IV qua TCP (mac dinh cong 8500). Lenh trigger: "T2\r\n", doi program: "PW, &lt;so&gt;\r\n".
    /// Moi lenh di qua _gate (SemaphoreSlim, bat dong bo): dang doi program thi trigger phai cho, va nguoc lai.
    /// </summary>
    public sealed class KeyenceVisionSensor : IVisionSensor
    {
        private const string LogSource = "VISION";
        private const int DefaultConnectTimeoutMs = 3000;
        private const int DefaultCommandTimeoutMs = 6000;
        private const int DefaultImageWaitMs = 2000;
        private static readonly string[] ImageExtensions = { ".bmp", ".jpg", ".jpeg", ".png" };

        private readonly KeyenceOptions _options;
        private readonly IAppLogger _logger;
        private readonly KeyenceResponseParser _parser = new KeyenceResponseParser();
        private readonly object _syncRoot = new object();

        // Moi lenh (ket noi, trigger, doi program) chay lan luot: ket noi lai khong duoc dong socket
        // khi mot lenh khac dang cho phan hoi.
        private readonly SemaphoreSlim _gate = new SemaphoreSlim(1, 1);
        private TcpClient _tcpClient;
        private volatile ConnectionStatus _status = ConnectionStatus.Disconnected;

        // File anh moi do FTP ghi vao ImageFolder, kem thoi diem PC thay file (khong dung gio cua file).
        private readonly object _imageSync = new object();
        private readonly List<KeyValuePair<string, DateTime>> _newImages = new List<KeyValuePair<string, DateTime>>();
        private FileSystemWatcher _imageWatcher;
        private string _watchedFolder;

        public KeyenceVisionSensor(KeyenceOptions options, IAppLogger logger)
        {
            _options = options;
            _logger = logger;
        }

        public ConnectionStatus Status
        {
            get { return _status; }
            private set { _status = value; }
        }

        public async Task<bool> ConnectAsync()
        {
            await _gate.WaitAsync();
            try
            {
                return await ConnectCoreAsync();
            }
            finally
            {
                _gate.Release();
            }
        }

        /// <summary>Chi goi khi dang giu _gate.</summary>
        private async Task<bool> ConnectCoreAsync()
        {
            CloseClient();

            if (_options == null || string.IsNullOrWhiteSpace(_options.CameraIpAddress))
            {
                Status = ConnectionStatus.Error;
                _logger.Error(LogSource, "Camera IP address is not configured");
                return false;
            }

            Status = ConnectionStatus.Connecting;
            Log("Connecting to Keyence at " + _options.CameraIpAddress + ":" + _options.CameraPort);
            var client = new TcpClient();
            try
            {
                await ConnectWithTimeoutAsync(client);
            }
            catch (Exception ex)
            {
                client.Close();
                Status = ConnectionStatus.Error;
                _logger.Error(LogSource, "TCP connection failed: " + ex.Message);
                return false;
            }

            client.NoDelay = true;
            EnableKeepAlive(client);
            lock (_syncRoot)
            {
                _tcpClient = client;
            }

            Status = ConnectionStatus.Connected;
            Log("TCP connection established");
            EnsureImageWatcher();
            return true;
        }

        /// <summary>
        /// Bat TCP keep-alive (2 s, thu lai moi 1 s): rut cap / tat nguon camera se lam socket loi sau vai giay,
        /// CheckConnection phat hien duoc thay vi van bao Connected.
        /// </summary>
        private void EnableKeepAlive(TcpClient client)
        {
            try
            {
                var values = new byte[12];
                BitConverter.GetBytes(1u).CopyTo(values, 0);
                BitConverter.GetBytes(2000u).CopyTo(values, 4);
                BitConverter.GetBytes(1000u).CopyTo(values, 8);
                client.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.KeepAlive, true);
                client.Client.IOControl(IOControlCode.KeepAliveValues, values, null);
            }
            catch (Exception ex)
            {
                _logger.Warn(LogSource, "Could not enable TCP keep-alive: " + ex.Message);
            }
        }

        /// <summary>
        /// Kiem tra socket con song khong (camera dong ket noi, mat mang). Mat ket noi thi Status = Error.
        /// Bo qua khi dang co lenh chay de khong chen vao giua trigger.
        /// </summary>
        public bool CheckConnection()
        {
            if (Status != ConnectionStatus.Connected)
            {
                return false;
            }

            if (!_gate.Wait(0))
            {
                return true;
            }

            try
            {
                TcpClient client;
                lock (_syncRoot)
                {
                    client = _tcpClient;
                }

                bool alive = false;
                try
                {
                    Socket socket = client != null ? client.Client : null;
                    alive = socket != null
                        && socket.Connected
                        && !(socket.Poll(0, SelectMode.SelectRead) && socket.Available == 0);
                }
                catch (Exception)
                {
                    alive = false;
                }

                if (!alive)
                {
                    CloseClient();
                    Status = ConnectionStatus.Error;
                    _logger.Error(LogSource, "Keyence connection lost");
                }

                return alive;
            }
            finally
            {
                _gate.Release();
            }
        }

        /// <summary>
        /// TcpClient.ConnectAsync khong co timeout: neu camera khong tra loi, Windows co the cho ~20 s,
        /// lam nut Trigger bi khoa. Gioi han bang ConnectTimeoutMilliseconds (mac dinh 3000 ms).
        /// </summary>
        private async Task ConnectWithTimeoutAsync(TcpClient client)
        {
            int ms = _options.ConnectTimeoutMilliseconds > 0 ? _options.ConnectTimeoutMilliseconds : DefaultConnectTimeoutMs;
            Task connect = client.ConnectAsync(_options.CameraIpAddress, _options.CameraPort);
            if (await Task.WhenAny(connect, Task.Delay(ms)) != connect)
            {
                client.Close();
                // quan sat loi cua task ket noi bi bo de khong thanh unobserved exception
                var observed = connect.ContinueWith(t => { var ignored = t.Exception; }, TaskContinuationOptions.OnlyOnFaulted);
                throw new TimeoutException("Keyence connect timeout after " + ms + " ms.");
            }

            await connect;
        }

        public void Disconnect()
        {
            if (CloseClient())
            {
                Log("TCP connection closed");
            }

            Status = ConnectionStatus.Disconnected;
        }

        /// <summary>Dong socket neu dang mo. Tra ve true neu co socket bi dong.</summary>
        private bool CloseClient()
        {
            lock (_syncRoot)
            {
                if (_tcpClient == null)
                {
                    return false;
                }

                _tcpClient.Close();
                _tcpClient = null;
                return true;
            }
        }

        public async Task<InspectionOutcome> InspectAsync(CancellationToken cancellationToken)
        {
            if (Status != ConnectionStatus.Connected)
            {
                return InspectionOutcome.Failure("Keyence camera is not connected");
            }

            // moc thoi gian ngay truoc khi gui T2: chi nhan file anh xuat hien sau moc nay = anh cua lan chup nay
            EnsureImageWatcher();
            DateTime triggerStartedAt = DateTime.Now;
            ForgetImagesBefore(triggerStartedAt);

            string response;
            try
            {
                Log("Sending trigger command: T2");
                response = await SendAndReceiveAsync("T2\r\n", cancellationToken);
                Log("Trigger response received: " + response);
            }
            catch (OperationCanceledException)
            {
                return InspectionOutcome.Failure("Keyence trigger cancelled");
            }
            catch (Exception ex)
            {
                _logger.Error(LogSource, "Trigger communication failed: " + ex.Message);
                return InspectionOutcome.Failure("Keyence trigger failed: " + ex.Message);
            }

            if (IsErrorResponse(response))
            {
                _logger.Error(LogSource, "Sensor rejected trigger: " + response);
                return InspectionOutcome.Failure("Keyence trigger error: " + response, response);
            }

            InspectionResult result;
            string error;
            if (!_parser.TryParse(response, DateTime.Now, out result, out error))
            {
                _logger.Error(LogSource, "Result parsing failed: " + error);
                return InspectionOutcome.Failure(error, response);
            }

            Log("Parsed " + result.Tools.Count + " tool result(s); overall " + (result.IsOk ? "OK" : "NG"));
            foreach (var tool in result.Tools)
            {
                Log("Tool " + tool.ToolNumber + ": " + (tool.IsOk ? "OK" : "NG") + ", value=" + tool.Value);
            }

            ImageFrame image = await WaitForImageAsync(triggerStartedAt);

            return InspectionOutcome.Success(
                result,
                result.IsOk ? "All tools OK" : "One or more tools NG",
                response,
                image);
        }

        /// <summary>Anh moi nhat trong ImageFolder (Keyence IV khong tra anh qua cong 8500).</summary>
        public Task<ImageFrame> GrabImageAsync()
        {
            return Task.Run(() =>
            {
                FileInfo file = FindNewestImage(DateTime.MinValue);
                if (file == null)
                {
                    _logger.Warn(LogSource, "No image file found in ImageFolder '" + (_options.ImageFolder ?? "") + "'");
                    return null;
                }

                return ReadImage(file);
            });
        }

        /// <summary>
        /// Theo doi ImageFolder bang FileSystemWatcher: biet ngay khi FTP tao file moi,
        /// khong phai quet ca thu muc (thu muc anh cu co the rat nhieu file).
        /// </summary>
        private void EnsureImageWatcher()
        {
            string folder = _options.ImageFolder;
            if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder))
            {
                return;
            }

            lock (_imageSync)
            {
                if (_imageWatcher != null && string.Equals(_watchedFolder, folder, StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }

                if (_imageWatcher != null)
                {
                    _imageWatcher.Dispose();
                    _imageWatcher = null;
                }

                try
                {
                    var watcher = new FileSystemWatcher(folder)
                    {
                        IncludeSubdirectories = true,
                        NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.Size,
                        InternalBufferSize = 64 * 1024
                    };
                    watcher.Created += (s, e) => RememberImage(e.FullPath);
                    watcher.Changed += (s, e) => RememberImage(e.FullPath);
                    watcher.Renamed += (s, e) => RememberImage(e.FullPath); // FTP hay ghi file tam roi doi ten
                    watcher.EnableRaisingEvents = true;
                    _imageWatcher = watcher;
                    _watchedFolder = folder;
                    Log("Watching image folder: " + folder);
                }
                catch (Exception ex)
                {
                    _logger.Warn(LogSource, "Cannot watch image folder '" + folder + "': " + ex.Message);
                }
            }
        }

        private void RememberImage(string path)
        {
            if (!IsImageFile(path))
            {
                return;
            }

            lock (_imageSync)
            {
                _newImages.RemoveAll(x => string.Equals(x.Key, path, StringComparison.OrdinalIgnoreCase));
                _newImages.Add(new KeyValuePair<string, DateTime>(path, DateTime.Now));
                if (_newImages.Count > 50)
                {
                    _newImages.RemoveAt(0);
                }
            }
        }

        private void ForgetImagesBefore(DateTime time)
        {
            lock (_imageSync)
            {
                _newImages.RemoveAll(x => x.Value < time);
            }
        }

        private static bool IsImageFile(string path)
        {
            string ext = Path.GetExtension(path ?? string.Empty).ToLowerInvariant();
            return ImageExtensions.Contains(ext);
        }

        /// <summary>
        /// Cho file anh cua lan chup nay: file xuat hien trong ImageFolder sau khi gui T2.
        /// Chi doc khi kich thuoc file khong doi giua 2 lan kiem tra (FTP da ghi xong).
        /// Khong co anh thi van tra ket qua OK/NG, chi ghi canh bao.
        /// </summary>
        private async Task<ImageFrame> WaitForImageAsync(DateTime notBefore)
        {
            if (string.IsNullOrWhiteSpace(_options.ImageFolder))
            {
                return null;
            }

            if (!Directory.Exists(_options.ImageFolder))
            {
                _logger.Warn(LogSource, "ImageFolder does not exist: " + _options.ImageFolder);
                return null;
            }

            bool watching;
            lock (_imageSync)
            {
                watching = _imageWatcher != null;
            }

            int ms = _options.ImageWaitMilliseconds > 0 ? _options.ImageWaitMilliseconds : DefaultImageWaitMs;
            DateTime deadline = DateTime.Now.AddMilliseconds(ms);
            string lastPath = null;
            long lastSize = -1;

            while (DateTime.Now < deadline)
            {
                string path = watching ? NewestImageSince(notBefore) : await Task.Run(() => ScanNewestImage(notBefore));
                if (path != null)
                {
                    long size = GetFileSize(path);
                    if (size > 0 && path == lastPath && size == lastSize)
                    {
                        ImageFrame frame = await Task.Run(() => ReadImage(new FileInfo(path)));
                        if (frame != null)
                        {
                            Log("Image loaded: " + path);
                            return frame;
                        }
                    }

                    lastPath = path;
                    lastSize = size;
                }

                await Task.Delay(50);
            }

            _logger.Warn(LogSource, "No new image in '" + _options.ImageFolder + "' within " + ms + " ms (check FTP image output on the sensor)");
            return null;
        }

        private string NewestImageSince(DateTime notBefore)
        {
            lock (_imageSync)
            {
                for (int i = _newImages.Count - 1; i >= 0; i--)
                {
                    if (_newImages[i].Value >= notBefore)
                    {
                        return _newImages[i].Key;
                    }
                }
            }

            return null;
        }

        private static long GetFileSize(string path)
        {
            try
            {
                var info = new FileInfo(path);
                return info.Exists ? info.Length : -1;
            }
            catch (Exception)
            {
                return -1;
            }
        }

        /// <summary>Du phong khi khong tao duoc FileSystemWatcher: quet thu muc tim file moi nhat.</summary>
        private string ScanNewestImage(DateTime notBefore)
        {
            FileInfo file = FindNewestImage(notBefore);
            return file != null ? file.FullName : null;
        }

        /// <summary>File anh moi nhat (ca thu muc con, Keyence FTP hay tao thu muc theo ngay).</summary>
        private FileInfo FindNewestImage(DateTime notBefore)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(_options.ImageFolder) || !Directory.Exists(_options.ImageFolder))
                {
                    return null;
                }

                return new DirectoryInfo(_options.ImageFolder)
                    .EnumerateFiles("*", SearchOption.AllDirectories)
                    .Where(f => IsImageFile(f.Name) && f.LastWriteTime >= notBefore)
                    .OrderByDescending(f => f.LastWriteTime)
                    .FirstOrDefault();
            }
            catch (Exception ex)
            {
                _logger.Warn(LogSource, "Image folder scan failed: " + ex.Message);
                return null;
            }
        }

        /// <summary>Doc file; tra null neu FTP con dang ghi (file bi khoa) de lan sau doc lai.</summary>
        private static ImageFrame ReadImage(FileInfo file)
        {
            try
            {
                using (var stream = new FileStream(file.FullName, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    if (stream.Length == 0)
                    {
                        return null;
                    }

                    var bytes = new byte[stream.Length];
                    int offset = 0;
                    while (offset < bytes.Length)
                    {
                        int read = stream.Read(bytes, offset, bytes.Length - offset);
                        if (read <= 0)
                        {
                            break;
                        }

                        offset += read;
                    }

                    return offset == bytes.Length ? ImageFrame.FromEncoded(bytes) : null;
                }
            }
            catch (IOException)
            {
                return null;
            }
            catch (UnauthorizedAccessException)
            {
                return null;
            }
        }

        /// <summary>
        /// Doi program cua cam bien: gui "PW, &lt;so program&gt;\r\n" (giu dung lenh cua code cu dang chay tren may).
        /// Cam bien tra "PW" khi thanh cong, "ER,PW,nn" khi loi (vd. dang o che do Setting).
        /// </summary>
        public async Task<bool> ChangeModelAsync(string model)
        {
            string program = (model ?? string.Empty).Trim();
            int number;
            if (!int.TryParse(program, out number) || number < 0)
            {
                _logger.Error(LogSource, "Invalid program number '" + program + "' (must be a number >= 0)");
                return false;
            }

            if (Status != ConnectionStatus.Connected && !await ConnectAsync())
            {
                _logger.Error(LogSource, "Change program cancelled: camera is not connected");
                return false;
            }

            try
            {
                Log("Sending change program command: PW, " + number);
                string response = await SendAndReceiveAsync("PW, " + number + "\r\n", CancellationToken.None);
                Log("Change program response: " + response);

                if (IsErrorResponse(response))
                {
                    _logger.Error(LogSource, "Sensor rejected program change: " + response);
                    return false;
                }

                if (response.IndexOf("PW", StringComparison.OrdinalIgnoreCase) < 0)
                {
                    _logger.Error(LogSource, "Unexpected change program response: " + response);
                    return false;
                }

                Log("Program changed to " + number);
                return true;
            }
            catch (Exception ex)
            {
                _logger.Error(LogSource, "Change program failed: " + ex.Message);
                return false;
            }
        }

        /// <summary>Keyence tra "ER,&lt;lenh&gt;,&lt;ma loi&gt;" khi khong thuc hien duoc lenh.</summary>
        private static bool IsErrorResponse(string response)
        {
            return response != null && response.StartsWith("ER", StringComparison.OrdinalIgnoreCase);
        }

        private async Task<string> SendAndReceiveAsync(string command, CancellationToken token)
        {
            await _gate.WaitAsync(token);
            try
            {
                TcpClient client;
                lock (_syncRoot)
                {
                    client = _tcpClient;
                }

                if (client == null)
                {
                    throw new InvalidOperationException("Keyence camera is not connected.");
                }

                NetworkStream stream = client.GetStream();
                var buffer = new byte[4096];

                // Bo du lieu cu con trong buffer (phan hoi tre cua lenh truoc) de khong doc nham ket qua.
                while (client.Available > 0)
                {
                    int stale = stream.Read(buffer, 0, Math.Min(buffer.Length, client.Available));
                    if (stale <= 0)
                    {
                        break;
                    }

                    Log("Discarded stale data: " + Encoding.ASCII.GetString(buffer, 0, stale).Trim());
                }

                byte[] request = Encoding.ASCII.GetBytes(command);
                await stream.WriteAsync(request, 0, request.Length, token);

                int ms = _options.TriggerTimeoutMilliseconds > 0 ? _options.TriggerTimeoutMilliseconds : DefaultCommandTimeoutMs;
                Task timeout = Task.Delay(ms, token);
                var response = new StringBuilder();

                while (true)
                {
                    Task<int> read = stream.ReadAsync(buffer, 0, buffer.Length);
                    Task finished = await Task.WhenAny(read, timeout);
                    token.ThrowIfCancellationRequested();
                    if (finished != read)
                    {
                        throw new TimeoutException("Keyence response timeout after " + ms + " ms.");
                    }

                    int count = await read;
                    if (count == 0)
                    {
                        throw new IOException("Keyence camera closed the connection.");
                    }

                    response.Append(Encoding.ASCII.GetString(buffer, 0, count));
                    // nhan ca '\r' lan '\n' lam ky tu ket thuc
                    if (response.ToString().IndexOfAny(new[] { '\r', '\n' }) >= 0)
                    {
                        return response.ToString().Trim();
                    }
                }
            }
            catch
            {
                Disconnect(); // bo ket noi loi, tranh doc nham phan hoi cu
                throw;
            }
            finally
            {
                _gate.Release();
            }
        }

        private void Log(string message)
        {
            _logger.Info(LogSource, message);
        }
    }
}
