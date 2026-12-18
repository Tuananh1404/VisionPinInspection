using System;
using System.IO;
using HKTMVisionMachine.Application.Abstractions;
using HKTMVisionMachine.Domain.Models;
using HKTMVisionMachine.Infrastructure.Configuration;

namespace HKTMVisionMachine.Infrastructure.Logging
{
    /// <summary>
    /// Ghi log ra file theo ngay trong System:LogPath (vd C:\VisionMachine\Logs\2026-12-11.log)
    /// va phat su kien de UI hien thi. Loi ghi file khong lam dung may.
    /// </summary>
    public sealed class FileAppLogger : IAppLogger
    {
        private readonly object _fileLock = new object();
        private readonly StationInfoOptions _station;

        public FileAppLogger(StationInfoOptions station)
        {
            _station = station;
        }

        public event Action<LogEntry> EntryWritten;

        public void Write(LogLevel level, string source, string message)
        {
            var entry = new LogEntry(DateTime.Now, level, source ?? "APP", message ?? string.Empty);
            AppendToFile(entry);

            var handler = EntryWritten;
            if (handler != null)
            {
                handler(entry);
            }
        }

        private void AppendToFile(LogEntry entry)
        {
            string folder = _station == null ? null : _station.LogPath;
            if (string.IsNullOrWhiteSpace(folder))
            {
                return;
            }

            try
            {
                lock (_fileLock)
                {
                    Directory.CreateDirectory(folder);
                    string path = Path.Combine(folder, entry.Time.ToString("yyyy-MM-dd") + ".log");
                    File.AppendAllText(
                        path,
                        entry.Time.ToString("yyyy-MM-dd HH:mm:ss.fff") + " " + entry.Level.ToString().ToUpperInvariant()
                            + " [" + entry.Source + "] " + entry.Message + Environment.NewLine);
                }
            }
            catch (IOException)
            {
            }
            catch (UnauthorizedAccessException)
            {
            }
        }
    }
}
