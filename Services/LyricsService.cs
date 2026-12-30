using System;
using System;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace SpotifyOverlay.Services
{
    public class LyricsService
    {
        private static readonly HttpClient client = new();

        public async Task<string> GetLyricsAsync(string title, string artist)
        {
            try
            {
                var url =
                    $"https://lrclib.net/api/get?artist_name={Uri.EscapeDataString(artist)}&track_name={Uri.EscapeDataString(title)}";

                using var response = await client.GetAsync(url);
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
                    using var searchResponse = await client.GetAsync(searchUrl);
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

                return "No lyrics found.";
            }
            catch
            {
                return "Lyrics unavailable.";
            }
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