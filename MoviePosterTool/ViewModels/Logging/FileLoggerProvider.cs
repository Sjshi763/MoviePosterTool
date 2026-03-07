using System;
using System.IO;
using Microsoft.Extensions.Logging;

namespace MoviePosterTool.ViewModels.Logging
{
    /// <summary>
    /// 文件日志提供者
    /// </summary>
    public class FileLoggerProvider : ILoggerProvider
    {
        private readonly string _logDirectory;
        private readonly string _logFileName;
        private readonly LogLevel _minLevel;

        public FileLoggerProvider(string logDirectory, string logFileName = "app.log", LogLevel minLevel = LogLevel.Information)
        {
            _logDirectory = logDirectory;
            _logFileName = logFileName;
            _minLevel = minLevel;
            Directory.CreateDirectory(_logDirectory);
        }

        public ILogger CreateLogger(string categoryName)
        {
            return new FileLogger(_logDirectory, _logFileName, _minLevel, categoryName);
        }

        public void Dispose()
        {
            // 清理资源
        }
    }
}
