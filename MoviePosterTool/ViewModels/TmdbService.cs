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
        private const string ApiKey = "YOUR_API_KEY"; // 从环境变量获取
        private const string BaseUrl = "https://api.themoviedb.org/3";
        private readonly string _cacheDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "MoviePosterTool", "Posters"
        );

        public TmdbService(string? proxyUrl = null)
        {
            var handler = new HttpClientHandler();
            // 使用传入的代理URL或检查环境变量
            var finalProxyUrl = proxyUrl ?? Environment.GetEnvironmentVariable("HTTP_PROXY") ?? Environment.GetEnvironmentVariable("http_proxy");
            if (Uri.TryCreate(finalProxyUrl, UriKind.Absolute, out Uri? proxyUri))
            {
                handler.Proxy = new System.Net.WebProxy(proxyUri);
                handler.UseProxy = true;
            }
            _httpClient = new HttpClient(handler);
            Directory.CreateDirectory(_cacheDir); // 运行时创建缓存目录（符合"不创建项目文件夹"要求）
        }

        public async Task<List<MovieSearchResult>> SearchMoviesAsync(string query)
        {
            var response = await _httpClient.GetAsync(
                $"{BaseUrl}/search/movie?api_key={ApiKey}&query={Uri.EscapeDataString(query)}"
            );
            response.EnsureSuccessStatusCode();
            
            var json = await response.Content.ReadAsStringAsync();
            var result = JsonSerializer.Deserialize<SearchResponse>(json) ?? new SearchResponse();
            return result.Results;
        }

        public async Task<MovieDetail> GetMovieDetailsAsync(int movieId)
        {
            var response = await _httpClient.GetAsync(
                $"{BaseUrl}/movie/{movieId}?api_key={ApiKey}"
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
