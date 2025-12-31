using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;
using System.IO;
using System;
using MoviePosterTool.Services;
using CommunityToolkit.Mvvm.Input;
using SkiaSharp;

namespace MoviePosterTool.ViewModels;

public record MovieDetailItem(string tmdb_id, string Join_date);

public record MovieDetailList(string 电影名字, List<MovieDetailItem> items);

public record ConfigSetting(string language, string api_key);

public record AppConfig(
    ConfigSetting setting,
    List<MovieDetailList> Film_and_television,
    List<MovieDetailItem> WatchedMovies
);

public static class DataService
{
    private static readonly string ConfigPath = Path.Combine(
        AppDomain.CurrentDomain.BaseDirectory,
        "config.json"
    );

    public static async Task<AppConfig> LoadConfigAsync()
    {
        if (!File.Exists(ConfigPath))
        {
            var defaultConfig = new AppConfig(
                new ConfigSetting("zh-CN", ""),
                new List<MovieDetailList>(),
                new List<MovieDetailItem>()
            );
            // 自动保存默认配置
            await SaveConfigAsync(defaultConfig);
            return defaultConfig;
        }

        await using var stream = File.OpenRead(ConfigPath);
        return await JsonSerializer.DeserializeAsync<AppConfig>(stream)
            ?? new AppConfig(new ConfigSetting("zh-CN", "主人的TMDB密钥喵"), new List<MovieDetailList>(), new List<MovieDetailItem>());
    }

    public static async Task SaveConfigAsync(AppConfig config)
    {
        await using var stream = File.Create(ConfigPath);
        await JsonSerializer.SerializeAsync(stream, config, new JsonSerializerOptions { WriteIndented = true });
    }
}

public partial class MainViewModel : ViewModelBase
{
    private readonly TmdbService _tmdbService;
    private AppConfig _config;
    private readonly ILogger<MainViewModel>? _logger;

    public MainViewModel(IServiceProvider serviceProvider)
    {
        // 初始化日志记录器实例（如果可用）
        _logger = serviceProvider.GetService<ILogger<MainViewModel>>();
        
        try
        {
            // 使用GetAwaiter().GetResult()替代.Result，避免死锁
            _config = DataService.LoadConfigAsync().GetAwaiter().GetResult();
            _tmdbService = new TmdbService(_config.setting.api_key);
            WatchedMovies = new List<MovieDetailItem>(_config.WatchedMovies);
            
            // 记录初始化信息（如果日志器可用）
            _logger?.LogInformation("MainViewModel 初始化成功");
            _logger?.LogInformation($"配置文件路径: {AppDomain.CurrentDomain.BaseDirectory}");
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "MainViewModel 初始化失败");
            // 使用默认配置
            _config = new AppConfig(
                new ConfigSetting("zh-CN", ""),
                new List<MovieDetailList>(),
                new List<MovieDetailItem>()
            );
            _tmdbService = new TmdbService("");
            WatchedMovies = new List<MovieDetailItem>();
        }
    }

    [ObservableProperty]
    private string _searchQuery = string.Empty;

    [ObservableProperty]
    private List<TmdbService.MovieSearchResult> _movies = new();

    [ObservableProperty]
    private TmdbService.MovieSearchResult? _selectedMovie;

    [ObservableProperty]
    private TmdbService.MovieDetail? _selectedMovieDetail;

    [ObservableProperty]
    private List<MovieDetailItem> _watchedMovies = new();

    [ObservableProperty]
    private string _searchMessage = string.Empty;

    [RelayCommand]
    private async Task AddToWatched(TmdbService.MovieSearchResult movie)
    {
        if (movie == null) return;

        var item = new MovieDetailItem(movie.Id.ToString(), DateTime.Now.ToString("yyyy-MM-dd"));
        if (!_config.WatchedMovies.Contains(item))
        {
            _config.WatchedMovies.Add(item);
            WatchedMovies = new List<MovieDetailItem>(_config.WatchedMovies);
            await DataService.SaveConfigAsync(_config);
        }
    }

    [RelayCommand]
    private async Task Search()
    {
        if (string.IsNullOrWhiteSpace(SearchQuery))
        {
            SearchMessage = "请输入搜索关键词喵~";
            return;
        }

        try
        {
            _logger?.LogInformation($"开始搜索: {SearchQuery}");
            Movies = await _tmdbService.SearchMoviesAsync(SearchQuery);
            
            if (Movies.Count == 0)
            {
                SearchMessage = $"没有找到关于{SearchQuery}的电影喵~";
            }
            else
            {
                SearchMessage = $"找到 {Movies.Count} 部电影喵！";
                _logger?.LogInformation($"搜索成功，找到 {Movies.Count} 部电影");
            }
        }
        catch (Exception ex)
        {
            SearchMessage = $"搜索失败: {ex.Message}";
            Movies = new List<TmdbService.MovieSearchResult>();
            _logger?.LogError(ex, $"搜索失败: {SearchQuery}");
        }
    }

    private async Task LoadMovieDetailAsync(int movieId)
    {
        var detail = await _tmdbService.GetMovieDetailsAsync(movieId);
        SelectedMovieDetail = detail;
    }
}

public enum TemplateType
{
    Classic,
    Modern,
    Minimalist
}

public class PosterElement
{
    public float X { get; set; }
    public float Y { get; set; }
    public string Text { get; set; } = string.Empty;
    public string FontFamily { get; set; } = "Arial";
    public float FontSize { get; set; } = 12;
}

public class PosterRenderer
{
    public void RenderPoster(SKCanvas canvas, string mode, object config)
    {
        if (mode == "template")
        {
            RenderTemplate(canvas, (TemplateType)config);
        }
        else if (mode == "edit")
        {
            RenderEditMode(canvas, (List<PosterElement>)config);
        }
    }

    private void RenderTemplate(SKCanvas canvas, TemplateType templateType)
    {
        switch (templateType)
        {
            case TemplateType.Classic:
                DrawClassicTemplate(canvas);
                break;
            case TemplateType.Modern:
                DrawModernTemplate(canvas);
                break;
            case TemplateType.Minimalist:
                DrawMinimalistTemplate(canvas);
                break;
        }
    }

    private void DrawClassicTemplate(SKCanvas canvas)
    {
        canvas.Clear(SKColors.White);
        using var typeface = SKTypeface.FromFamilyName("Arial");
        using var font = new SKFont(typeface, 48);
        using var paint = new SKPaint
        {
            Color = SKColors.Black,
            IsAntialias = true
        };
        canvas.DrawText("Classic Template", 50, 100, SKTextAlign.Left, font, paint);
    }

    private void DrawModernTemplate(SKCanvas canvas)
    {
        canvas.Clear(SKColors.White);
        using var typeface = SKTypeface.FromFamilyName("Arial");
        using var font = new SKFont(typeface, 36);
        using var paint = new SKPaint
        {
            Color = SKColors.DarkSlateGray,
            IsAntialias = true
        };
        canvas.DrawText("Modern Template", 50, 100, SKTextAlign.Left, font, paint);
    }

    private void DrawMinimalistTemplate(SKCanvas canvas)
    {
        canvas.Clear(SKColors.White);
        using var typeface = SKTypeface.FromFamilyName("Arial");
        using var font = new SKFont(typeface, 24);
        using var paint = new SKPaint
        {
            Color = SKColors.DimGray,
            IsAntialias = true
        };
        canvas.DrawText("Minimalist", 50, 100, SKTextAlign.Left, font, paint);
    }

    private void RenderEditMode(SKCanvas canvas, List<PosterElement> elements)
    {
        canvas.Clear(SKColors.White);
        foreach (var element in elements)
        {
            using var typeface = SKTypeface.FromFamilyName(element.FontFamily);
            using var font = new SKFont(typeface, element.FontSize);
            using var paint = new SKPaint
            {
                Color = SKColors.Black,
                IsAntialias = true
            };
            canvas.DrawText(element.Text, element.X, element.Y, SKTextAlign.Left, font, paint);
        }
    }

    public void ExportToPng(string filePath, int width, int height, string mode, object config)
    {
        var info = new SKImageInfo(width, height, SKImageInfo.PlatformColorType, SKAlphaType.Premul);
        using (var surface = SKSurface.Create(info))
        {
            var canvas = surface.Canvas;
            RenderPoster(canvas, mode, config);
            using (var image = surface.Snapshot())
            using (var data = image.Encode(SKEncodedImageFormat.Png, 100))
            {
                File.WriteAllBytes(filePath, data.ToArray());
            }
        }
    }
}
