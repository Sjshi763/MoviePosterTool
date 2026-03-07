using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using MoviePosterTool.ViewModels;

namespace MoviePosterTool.Services
{
    public class TmdbService
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<TmdbService> _logger;
        private const string BaseUrl = "https://api.themoviedb.org/3";
        private readonly string _cacheDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "MoviePosterTool", "Posters"
        );
        private string _apiKey;

        public TmdbService(string apiKey)
        {
            var handler = new HttpClientHandler();
            _httpClient = new HttpClient(handler);
            Directory.CreateDirectory(_cacheDir);
            _apiKey = apiKey;
            _logger = LoggingService.Instance.CreateLogger<TmdbService>();
            _logger.LogInformation("TmdbService 初始化完成，API Key: {Key}", apiKey.Substring(0, Math.Min(8, apiKey.Length)) + "...");
        }

    public async Task<List<MovieSearchResult>> SearchMoviesAsync(string query)
    {
        _logger.LogInformation("开始搜索电影：{Query}", query);
        try
        {
            if (string.IsNullOrWhiteSpace(_apiKey))
            {
                _logger.LogError("API 密钥为空");
                throw new Exception("API 密钥为空，请检查配置文件");
            }

            var url = $"{BaseUrl}/search/movie?api_key={_apiKey}&query={Uri.EscapeDataString(query)}";
            _logger.LogDebug("请求 URL: {Url}", url);
            
            var response = await _httpClient.GetAsync(url);
            var json = await response.Content.ReadAsStringAsync();
            
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("API 请求失败：{StatusCode} - {Response}", response.StatusCode, json);
                throw new Exception($"API 请求失败：{response.StatusCode} - {json}");
            }
            
            var result = JsonSerializer.Deserialize<SearchResponse>(json, new JsonSerializerOptions 
            { 
                PropertyNameCaseInsensitive = true 
            });
            
            if (result?.Results == null || result.Results.Count == 0)
            {
                _logger.LogWarning("未找到匹配的电影：{Query}", query);
                return new List<MovieSearchResult>();
            }
            
            _logger.LogInformation("搜索完成，找到 {Count} 个结果", result.Results.Count);
            return result.Results;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "搜索电影时出错：{Query}", query);
            throw new Exception($"搜索电影时出错：{ex.Message}", ex);
        }
    }

        public async Task<MovieDetail> GetMovieDetailsAsync(int movieId)
        {
            _logger.LogInformation("获取电影详情：{MovieId}", movieId);
            try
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
                
                _logger.LogInformation("获取电影详情成功：{Title}", detail?.Title);
                return detail;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "获取电影详情失败：{MovieId}", movieId);
                throw;
            }
        }

        private async Task<string> GetCachedPosterPathAsync(string posterPath, string size)
        {
            var fileName = $"{size}_{Path.GetFileName(posterPath)}";
            var cachePath = Path.Combine(_cacheDir, fileName);
            
            if (File.Exists(cachePath))
            {
                _logger.LogDebug("海报已缓存：{Path}", cachePath);
                return cachePath;
            }
            
            _logger.LogDebug("下载海报：{Url}", $"https://image.tmdb.org/t/p/{size}{posterPath}");
            var imageUrl = $"https://image.tmdb.org/t/p/{size}{posterPath}";
            await using var responseStream = await _httpClient.GetStreamAsync(imageUrl);
            await using var fileStream = new FileStream(cachePath, FileMode.Create, FileAccess.Write, FileShare.None, 4096, true);
            await responseStream.CopyToAsync(fileStream);
            
            _logger.LogInformation("海报已缓存：{Path}", cachePath);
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
