using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace MoviePosterTool.Services
{
    public class TmdbService
    {
    private readonly HttpClient _httpClient;
        private const string BaseUrl = "https://api.themoviedb.org/3";
        private readonly string _cacheDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "MoviePosterTool", "Posters"
        );
        private string _apiKey;

    public TmdbService(string apiKey)
    {
        var handler = new HttpClientHandler();
        // 移除代理相关逻辑，因为配置中不再包含 ProxyUrl
        _httpClient = new HttpClient(handler);
        Directory.CreateDirectory(_cacheDir); // 运行时创建缓存目录（符合"不创建项目文件夹"要求）
        _apiKey = apiKey;
    }

    public async Task<List<MovieSearchResult>> SearchMoviesAsync(string query)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(_apiKey))
            {
                throw new Exception("API密钥为空，请检查配置文件");
            }

            var url = $"{BaseUrl}/search/movie?api_key={_apiKey}&query={Uri.EscapeDataString(query)}";
            var response = await _httpClient.GetAsync(url);
            
            var json = await response.Content.ReadAsStringAsync();
            
            if (!response.IsSuccessStatusCode)
            {
                throw new Exception($"API请求失败: {response.StatusCode} - {json}");
            }
            
            var result = JsonSerializer.Deserialize<SearchResponse>(json, new JsonSerializerOptions 
            { 
                PropertyNameCaseInsensitive = true 
            });
            
            if (result?.Results == null || result.Results.Count == 0)
            {
                return new List<MovieSearchResult>();
            }
            
            return result.Results;
        }
        catch (Exception ex)
        {
            throw new Exception($"搜索电影时出错: {ex.Message}", ex);
        }
    }

        public async Task<MovieDetail> GetMovieDetailsAsync(int movieId)
        {
            var response = await _httpClient.GetAsync(
                $"{BaseUrl}/movie/{movieId}?api_key={_apiKey}"
            );
            response.EnsureSuccessStatusCode();
            
            var json = await response.Content.ReadAsStringAsync();
            var detail = JsonSerializer.Deserialize<MovieDetail>(json) ?? new MovieDetail
            {
                Id = 0,
                Title = string.Empty,
                PosterPath = string.Empty,
                Overview = string.Empty,
                PosterLocalPath = string.Empty
            };
            
            if (!string.IsNullOrEmpty(detail?.PosterPath))
            {
                detail.PosterLocalPath = await GetCachedPosterPathAsync(detail.PosterPath, "w500");
            }
            return detail;
        }

        private async Task<string> GetCachedPosterPathAsync(string posterPath, string size)
        {
            var fileName = $"{size}_{Path.GetFileName(posterPath)}";
            var cachePath = Path.Combine(_cacheDir, fileName);
            
            if (File.Exists(cachePath)) return cachePath;
            
            var imageUrl = $"https://image.tmdb.org/t/p/{size}{posterPath}";
            await using var responseStream = await _httpClient.GetStreamAsync(imageUrl);
            await using var fileStream = new FileStream(cachePath, FileMode.Create, FileAccess.Write, FileShare.None, 4096, true);
            await responseStream.CopyToAsync(fileStream);
            
            return cachePath;
        }

        // DTOs
        public class SearchResponse
        {
            public List<MovieSearchResult> Results { get; set; } = new();
        }

        public class MovieSearchResult
        {
            public int Id { get; set; }
            public string Title { get; set; } = string.Empty;
            public string PosterPath { get; set; } = string.Empty;
        }

        public class MovieDetail : MovieSearchResult
        {
            public double VoteAverage { get; set; }
            public string Overview { get; set; } = string.Empty;
            public string PosterLocalPath { get; set; } = string.Empty; // 本地缓存路径
        }
    }
}
