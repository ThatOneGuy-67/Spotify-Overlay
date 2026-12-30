using System.Windows;

using System;
using System.IO;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using SpotifyOverlay.Models;
using SpotifyOverlay.Services;

namespace SpotifyOverlay
{
    public partial class MainWindow : Window
    {
        private readonly SpotifyService _spotifyService = new();
        private readonly LyricsService _lyricsService = new();
        private readonly DispatcherTimer _timer;
        private bool _isLoading;
        private string? _lyricsTrackKey;

        public MainWindow()
        {
            InitializeComponent();

            _timer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(1)
            };
            _timer.Tick += async (_, _) => await LoadCurrentSongAsync();

            Loaded += async (_, _) =>
            {
                try
                {
                    await _spotifyService.InitializeAsync();
                    await LoadCurrentSongAsync();
                    _timer.Start();
                }
                catch (Exception ex)
                {
                    SongTitle.Text = "Spotify unavailable";
                    ArtistName.Text = ex.Message;
                }
            };

            Closed += (_, _) => _timer.Stop();
        }

        private async Task LoadCurrentSongAsync()
        {
            if (_isLoading)
                return;

            _isLoading = true;

            try
            {
                var song = await _spotifyService.GetCurrentSongAsync();

                if (song == null)
                {
                    SongTitle.Text = "Nothing playing";
                    ArtistName.Text = "Open Spotify and play a song";
                    SongProgress.Value = 0;
                    LyricsText.Text = "Lyrics will appear here";
                    _lyricsTrackKey = null;
                    return;
                }

                UpdateSong(song);

                var trackKey = $"{song.Artist}\n{song.Title}";
                if (!string.Equals(_lyricsTrackKey, trackKey, StringComparison.Ordinal))
                {
                    _lyricsTrackKey = trackKey;
                    _ = LoadLyricsAsync(song.Title, song.Artist, trackKey);
                }
            }
            catch (Exception ex)
            {
                SongTitle.Text = "Unable to read Spotify";
                ArtistName.Text = ex.Message;
            }
            finally
            {
                _isLoading = false;
            }
        }

        private void UpdateSong(SongInfo song)
        {
            SongTitle.Text = song.Title;
            ArtistName.Text = song.Artist;

            SongProgress.Maximum = Math.Max(song.Duration, 1);
            SongProgress.Value = Math.Clamp(song.Position, 0, SongProgress.Maximum);

            if (song.AlbumArt is { Length: > 0 })
            {
                using var stream = new MemoryStream(song.AlbumArt);
                var image = new BitmapImage();
                image.BeginInit();
                image.CacheOption = BitmapCacheOption.OnLoad;
                image.StreamSource = stream;
                image.EndInit();
                image.Freeze();
                AlbumArt.Source = image;
            }

            PlayPauseImage.Source = new BitmapImage(new Uri(
                song.IsPlaying ? "/Assets/Pause.png" : "/Assets/Play.png",
                UriKind.Relative));
        }

        private async Task LoadLyricsAsync(string title, string artist, string trackKey)
        {
            LyricsText.Text = "Loading lyrics...";

            var lyrics = await _lyricsService.GetLyricsAsync(title, artist);

            if (string.Equals(_lyricsTrackKey, trackKey, StringComparison.Ordinal))
                LyricsText.Text = lyrics;
        }

        private async void Prev_Click(object sender, RoutedEventArgs e)
        {
            await _spotifyService.PreviousAsync();
        }

        private async void PlayPause_Click(object sender, RoutedEventArgs e)
        {
            await _spotifyService.PlayPauseAsync();
        }

        private async void Next_Click(object sender, RoutedEventArgs e)
        {
            await _spotifyService.NextAsync();
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void Github_Click(object sender, RoutedEventArgs e)
        {
        }

        private void LyricsToggle_Click(object sender, RoutedEventArgs e)
        {
            var isCollapsed = LyricsScrollViewer.Visibility == Visibility.Collapsed;
            LyricsScrollViewer.Visibility = isCollapsed ? Visibility.Visible : Visibility.Collapsed;
            Height = isCollapsed ? 280 : 150;

            if (sender is Button button)
                button.Content = isCollapsed ? "Lyrics ▲" : "Lyrics ▼";
        }

        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
                DragMove();
        }
    }
}