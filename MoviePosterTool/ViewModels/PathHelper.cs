using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;

namespace MoviePosterTool.ViewModels
{
    /// <summary>
    /// 跨平台路径处理帮助类
    /// </summary>
    public static class PathHelper
    {
        private const string AppName = "MoviePosterTool";

        /// <summary>
        /// 获取应用基础目录（可执行文件所在目录）
        /// </summary>
        public static string GetBaseDirectory()
        {
            var entryAssembly = Assembly.GetEntryAssembly();
            if (entryAssembly != null)
            {
                var basePath = Path.GetDirectoryName(entryAssembly.Location);
                if (!string.IsNullOrEmpty(basePath))
                {
                    return basePath;
                }
            }
            return AppContext.BaseDirectory;
        }

        /// <summary>
        /// 检查是否在 Windows MSI 默认安装位置
        /// </summary>
        private static bool IsMsiInstalledOnWindows()
        {
            if (!RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                return false;
            }

            var localAppDataPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                AppName);

            var baseDir = GetBaseDirectory();

            // 检查基础目录是否在 MSI 默认安装路径下
            return baseDir.StartsWith(localAppDataPath, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// 获取应用数据目录（跨平台）
        /// </summary>
        public static string GetAppDataPath()
        {
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                // 如果不是 MSI 安装的默认位置，使用相对路径
                if (!IsMsiInstalledOnWindows())
                {
                    return Path.Combine(GetBaseDirectory(), AppName);
                }
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    AppName);
            }
            else if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
            {
                var homeDir = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                return Path.Combine(homeDir, "Library", "Application Support", AppName);
            }
            else if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
            {
                var xdgData = Environment.GetEnvironmentVariable("XDG_DATA_HOME");
                if (string.IsNullOrEmpty(xdgData))
                {
                    xdgData = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local", "share");
                }
                return Path.Combine(xdgData, AppName);
            }
            else
            {
                return AppName;
            }
        }

        /// <summary>
        /// 获取日志目录（跨平台）
        /// </summary>
        public static string GetLogsPath()
        {
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                // 如果不是 MSI 安装的默认位置，使用相对路径 ./Logs
                if (!IsMsiInstalledOnWindows())
                {
                    return Path.Combine(GetBaseDirectory(), "Logs");
                }
                return Path.Combine(GetAppDataPath(), "Logs");
            }
            else if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
            {
                var homeDir = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                return Path.Combine(homeDir, "Library", "Logs", AppName);
            }
            else if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
            {
                return Path.Combine(GetAppDataPath(), "Logs");
            }
            else
            {
                return Path.Combine(AppName, "Logs");
            }
        }

        /// <summary>
        /// 获取缓存目录（跨平台）
        /// </summary>
        public static string GetCachePath()
        {
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            {
                // 如果不是 MSI 安装的默认位置，使用相对路径 ./Cache
                if (!IsMsiInstalledOnWindows())
                {
                    return Path.Combine(GetBaseDirectory(), "Cache");
                }
                return Path.Combine(GetAppDataPath(), "Cache");
            }
            else if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
            {
                var homeDir = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                return Path.Combine(homeDir, "Library", "Caches", AppName);
            }
            else if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
            {
                var xdgCache = Environment.GetEnvironmentVariable("XDG_CACHE_HOME");
                if (string.IsNullOrEmpty(xdgCache))
                {
                    xdgCache = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".cache");
                }
                return Path.Combine(xdgCache, AppName);
            }
            else
            {
                return Path.Combine(AppName, "Cache");
            }
        }
    }
}
