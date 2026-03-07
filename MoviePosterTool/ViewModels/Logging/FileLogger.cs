using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace MoviePosterTool.ViewModels.Logging
{
    /// <summary>
    /// 文件日志记录器
    /// </summary>
    public class FileLogger : ILogger
    {
        private readonly string _logDirectory;
        private readonly string _logFileName;
        private readonly LogLevel _minLevel;
        private readonly string _categoryName;
        private readonly object _lock = new object();

        public FileLogger(string logDirectory, string logFileName, LogLevel minLevel, string categoryName)
        {
            _logDirectory = logDirectory;
            _logFileName = logFileName;
            _minLevel = minLevel;
            _categoryName = categoryName;
        }

        public IDisposable BeginScope<TState>(TState state) where TState : notnull
        {
            return NullScope.Instance;
        }

        public bool IsEnabled(LogLevel logLevel)
        {
            return logLevel >= _minLevel;
        }

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception exception, Func<TState, Exception, string> formatter)
        {
            if (!IsEnabled(logLevel))
            {
                return;
            }

            if (formatter == null)
            {
                throw new ArgumentNullException(nameof(formatter));
            }

            var message = formatter(state, exception);
            if (string.IsNullOrEmpty(message) && exception == null)
            {
                return;
            }

            WriteLog(logLevel, message, exception);
        }

        private void WriteLog(LogLevel logLevel, string message, Exception exception)
        {
            try
            {
                var logFile = Path.Combine(_logDirectory, GetLogFileName());
                var logEntry = FormatLogEntry(logLevel, message, exception);

                lock (_lock)
                {
                    File.AppendAllText(logFile, logEntry, Encoding.UTF8);
                }
            }
            catch (Exception)
            {
                // 日志写入失败时不抛出异常，避免影响主程序
            }
        }

        private string GetLogFileName()
        {
            // 按日期生成日志文件名
            return $"{_logFileName}.{DateTime.Now:yyyy-MM-dd}.log";
        }

        private string FormatLogEntry(LogLevel logLevel, string message, Exception exception)
        {
            var timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff");
            var sb = new StringBuilder();
            sb.Append($"[{timestamp}] [{logLevel,-8}] [{_categoryName}] {message}");

            if (exception != null)
            {
                sb.Append($"\nException: {exception.GetType().Name}: {exception.Message}");
                if (!string.IsNullOrEmpty(exception.StackTrace))
                {
                    sb.Append($"\nStackTrace:\n{exception.StackTrace}");
                }
            }

            sb.AppendLine();
            return sb.ToString();
        }

        private class NullScope : IDisposable
        {
            public static NullScope Instance { get; } = new NullScope();
            public void Dispose() { }
        }
    }
}
