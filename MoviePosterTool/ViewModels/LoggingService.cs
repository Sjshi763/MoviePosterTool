using System;
using Microsoft.Extensions.Logging;
using MoviePosterTool.ViewModels.Logging;

namespace MoviePosterTool.ViewModels
{
    /// <summary>
    /// 日志服务（单例模式）
    /// </summary>
    public sealed class LoggingService
    {
        private static readonly Lazy<LoggingService> _instance = new(() => new LoggingService());
        private readonly ILoggerFactory _loggerFactory;

        /// <summary>
        /// 获取单例实例
        /// </summary>
        public static LoggingService Instance => _instance.Value;

        /// <summary>
        /// 获取日志工厂
        /// </summary>
        public ILoggerFactory LoggerFactory => _loggerFactory;

        /// <summary>
        /// 私有构造函数
        /// </summary>
        private LoggingService()
        {
            var logsPath = PathHelper.GetLogsPath();
            var loggerProvider = new FileLoggerProvider(logsPath, "app", LogLevel.Information);
            _loggerFactory = new LoggerFactory();
            _loggerFactory.AddProvider(loggerProvider);
        }

        /// <summary>
        /// 创建日志记录器
        /// </summary>
        public ILogger<T> CreateLogger<T>()
        {
            return _loggerFactory.CreateLogger<T>();
        }

        /// <summary>
        /// 创建日志记录器
        /// </summary>
        public ILogger CreateLogger(string categoryName)
        {
            return _loggerFactory.CreateLogger(categoryName);
        }
    }
}
