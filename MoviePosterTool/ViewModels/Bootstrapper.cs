using Microsoft.Extensions.Logging;
using MoviePosterTool.ViewModels.Logging;

namespace MoviePosterTool.ViewModels
{
    /// <summary>
    /// 应用初始化引导类
    /// </summary>
    public static class Bootstrapper
    {
        private static ILoggerFactory? _loggerFactory;

        /// <summary>
        /// 获取全局日志工厂
        /// </summary>
        public static ILoggerFactory LoggerFactory => _loggerFactory ??= CreateLoggerFactory();

        /// <summary>
        /// 初始化应用（在主窗口渲染后调用）
        /// </summary>
        public static void Initialize()
        {
            InitializeLogging();
            InitializeServices();
        }

        /// <summary>
        /// 初始化日志系统
        /// </summary>
        private static void InitializeLogging()
        {
            var logsPath = PathHelper.GetLogsPath();
            _loggerFactory = CreateLoggerFactory();
        }

        /// <summary>
        /// 创建日志工厂
        /// </summary>
        private static ILoggerFactory CreateLoggerFactory()
        {
            var logsPath = PathHelper.GetLogsPath();
            var loggerProvider = new FileLoggerProvider(logsPath, "app", LogLevel.Information);

            return new LoggerFactory(builder =>
            {
                builder.AddProvider(loggerProvider);
                builder.SetMinimumLevel(LogLevel.Information);
            });
        }

        /// <summary>
        /// 初始化服务
        /// </summary>
        private static void InitializeServices()
        {
            // 在此处初始化其他服务
        }
    }
}
