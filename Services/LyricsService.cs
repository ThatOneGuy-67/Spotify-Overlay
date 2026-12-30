using System;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace SpotifyOverlay.Services
{
    public class LyricsService
    {
        private static readonly HttpClient Client = new()
        {
            Timeout = TimeSpan.FromSeconds(10)
        };

        public async Task<string> GetLyricsAsync(string title, string artist)
        {
            var lyrics = await GetFromLrclibAsync(title, artist);
            if (!string.IsNullOrWhiteSpace(lyrics))
                return lyrics;

            lyrics = await GetFromLyricsOvhAsync(title, artist);
            if (!string.IsNullOrWhiteSpace(lyrics))
                return lyrics;

            lyrics = GetFromLocalFile(title, artist);
            if (!string.IsNullOrWhiteSpace(lyrics))
                return lyrics;

            return "No lyrics found.";
        }

        private static async Task<string?> GetFromLrclibAsync(string title, string artist)
        {
            try
            {
                var url =
                    $"https://lrclib.net/api/get?artist_name={Uri.EscapeDataString(artist)}&track_name={Uri.EscapeDataString(title)}";

                using var response = await Client.GetAsync(url);
                if (response.IsSuccessStatusCode)
                {
                    var lyrics = await ReadLyricsAsync(response);
                    if (!string.IsNullOrWhiteSpace(lyrics))
                        return lyrics;
                }

                var searchUrls = new[]
                {
                    $"https://lrclib.net/api/search?q={Uri.EscapeDataString($"{artist} {title}")}",
                    $"https://lrclib.net/api/search?artist_name={Uri.EscapeDataString(artist)}&track_name={Uri.EscapeDataString(title)}"
                };

                foreach (var searchUrl in searchUrls)
                {
                    using var searchResponse = await Client.GetAsync(searchUrl);
                    if (!searchResponse.IsSuccessStatusCode)
                        continue;

                    using var searchDocument = JsonDocument.Parse(
                        await searchResponse.Content.ReadAsStringAsync());

                    foreach (var result in searchDocument.RootElement.EnumerateArray())
                    {
                        var lyrics = ReadLyrics(result);
                        if (!string.IsNullOrWhiteSpace(lyrics))
                            return lyrics;
                    }
                }

                return null;
            }
            catch
            {
                return null;
            }
        }

        private static async Task<string?> GetFromLyricsOvhAsync(string title, string artist)
        {
            try
            {
                var url =
                    $"https://api.lyrics.ovh/v1/{Uri.EscapeDataString(artist)}/{Uri.EscapeDataString(title)}";

                using var response = await Client.GetAsync(url);
                if (!response.IsSuccessStatusCode)
                    return null;

                using var document = JsonDocument.Parse(
                    await response.Content.ReadAsStringAsync());

                if (document.RootElement.TryGetProperty("lyrics", out var lyrics))
                    return lyrics.GetString();
            }
            catch
            {
            }

            return null;
        }

        private static string? GetFromLocalFile(string title, string artist)
        {
            var directory = Path.Combine(AppContext.BaseDirectory, "Lyrics");
            var baseName = SanitizeFileName($"{artist} - {title}");

            foreach (var extension in new[] { ".txt", ".lrc" })
            {
                var path = Path.Combine(directory, baseName + extension);
                if (File.Exists(path))
                    return File.ReadAllText(path);
            }

            return null;
        }

        private static string SanitizeFileName(string value)
        {
            foreach (var character in Path.GetInvalidFileNameChars())
                value = value.Replace(character, '_');

            return value;
        }

        private static async Task<string?> ReadLyricsAsync(HttpResponseMessage response)
        {
            using var document = JsonDocument.Parse(
                await response.Content.ReadAsStringAsync());

            return ReadLyrics(document.RootElement);
        }

        private static string? ReadLyrics(JsonElement result)
        {
            if (result.TryGetProperty("plainLyrics", out var plainLyrics))
            {
                var text = plainLyrics.GetString();
                if (!string.IsNullOrWhiteSpace(text))
                    return text;
            }

            if (result.TryGetProperty("syncedLyrics", out var syncedLyrics))
            {
                var text = syncedLyrics.GetString();
                if (!string.IsNullOrWhiteSpace(text))
                    return text;
            }

            return null;
        }
    }
}