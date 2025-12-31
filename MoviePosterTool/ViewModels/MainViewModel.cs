using CommunityToolkit.Mvvm.ComponentModel;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;
using System.IO;
using System;
using MoviePosterTool.Services;
using CommunityToolkit.Mvvm.Input;

namespace MoviePosterTool.ViewModels;

public record MovieDetail(string Director, int Year, string Country);

public record Setting(string Theme, bool AutoUpdate);

public record AppConfig(
    Setting setting,
    List<Dictionary<string, MovieDetail>> Film_and_television
);

public static class DataService
{
    private static readonly string ConfigPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "MoviePosterTool_config.json"
    );

    public static async Task<AppConfig> LoadConfigAsync()
    {
        if (!File.Exists(ConfigPath)) return new AppConfig(
            new Setting("Light", true),
            new List<Dictionary<string, MovieDetail>>()
        );
        
        await using var stream = File.OpenRead(ConfigPath);
        return await JsonSerializer.DeserializeAsync<AppConfig>(stream) 
            ?? new AppConfig(new Setting("Light", true), new List<Dictionary<string, MovieDetail>>());
    }

    public static async Task SaveConfigAsync(AppConfig config)
    {
        await using var stream = File.Create(ConfigPath);
        await JsonSerializer.SerializeAsync(stream, config, new JsonSerializerOptions { WriteIndented = true });
    }
}

public partial class MainViewModel : ViewModelBase
{
    private readonly TmdbService _tmdbService = new();

    [ObservableProperty]
    private string _searchQuery = string.Empty;

    [ObservableProperty]
    private List<TmdbService.MovieSearchResult> _movies = new();

    [ObservableProperty]
    private TmdbService.MovieSearchResult? _selectedMovie;

    [ObservableProperty]
    private TmdbService.MovieDetail? _selectedMovieDetail;

    [RelayCommand]
    private async Task Search()
    {
        if (!string.IsNullOrWhiteSpace(SearchQuery))
        {
            Movies = await _tmdbService.SearchMoviesAsync(SearchQuery);
        }
    }

    partial void OnSelectedMovieChanged(TmdbService.MovieSearchResult? oldValue, TmdbService.MovieSearchResult? newValue)
    {
        if (newValue != null)
        {
            _ = LoadMovieDetailAsync(newValue.Id);
        }
    }

    private async Task LoadMovieDetailAsync(int movieId)
    {
        var detail = await _tmdbService.GetMovieDetailsAsync(movieId);
        SelectedMovieDetail = detail;
    }
}
