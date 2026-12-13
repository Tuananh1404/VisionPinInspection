using System;

namespace HVisionMachine.Application.Models
{
    public enum LogLevel
    {
        Info,
        Warning,
        Error
    }

    public sealed class LogEntry
    {
        public LogEntry(DateTime time, LogLevel level, string source, string message)
        {
            Time = time;
            Level = level;
            Source = source;
            Message = message;
        }

        public DateTime Time { get; }
        public LogLevel Level { get; }
        public string Source { get; }
        public string Message { get; }

        public override string ToString()
        {
            return "[" + Time.ToString("HH:mm:ss.fff") + "] [" + Source + "] " + Message;
        }
    }
}
