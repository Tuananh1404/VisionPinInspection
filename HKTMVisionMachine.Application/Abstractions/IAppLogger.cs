using System;
using HKTMVisionMachine.Domain.Models;

namespace HKTMVisionMachine.Application.Abstractions
{
    /// <summary>Log chung cua ung dung. Moi layer ghi vao day, UI doc tu day.</summary>
    public interface IAppLogger
    {
        event Action<LogEntry> EntryWritten;
        void Write(LogLevel level, string source, string message);
    }

    public static class AppLoggerExtensions
    {
        public static void Info(this IAppLogger logger, string source, string message)
        {
            logger.Write(LogLevel.Info, source, message);
        }

        public static void Warn(this IAppLogger logger, string source, string message)
        {
            logger.Write(LogLevel.Warning, source, message);
        }

        public static void Error(this IAppLogger logger, string source, string message)
        {
            logger.Write(LogLevel.Error, source, message);
        }
    }
}
