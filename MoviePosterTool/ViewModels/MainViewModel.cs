using CommunityToolkit.Mvvm.ComponentModel;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;
using System.IO;
using System;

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
    [ObservableProperty]
    private string _greeting = "Welcome to Avalonia!";
}
