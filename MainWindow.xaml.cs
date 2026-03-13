using Microsoft.UI;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using MangaVault.Dialogs;
using MangaVault.Pages;
using MangaVault.Services;
using System;
using Windows.Graphics;

namespace MangaVault
{
    /// <summary>
    /// Shell window — custom titlebar, sidebar navigation, content frame, status bar.
    /// Also starts the ClipboardWatcherService if the user has it enabled.
    /// </summary>
    public sealed partial class MainWindow : Window
    {
        public MainWindow()
        {
            this.InitializeComponent();

            SetupCustomTitleBar();
            SetupWindowSize();

            // Default view
            NavigateTo("Library", NavAllManga);
            RefreshStatusBar();

            // Start clipboard watcher if configured
            var settings = DatabaseService.Instance.GetSettings();
            // (User enables it via Settings dialog; default off on first launch)

            // Subscribe to clipboard watcher toast
            ClipboardWatcherService.Instance.TagsSynced += OnTagsSynced;
        }

        // ── Titlebar ──────────────────────────────────────────────────────────

        private void SetupCustomTitleBar()
        {
            ExtendsContentIntoTitleBar = true;
            SetTitleBar(DragRegion);
        }

        private void SetupWindowSize()
        {
            var hwnd      = WinRT.Interop.WindowNative.GetWindowHandle(this);
            var windowId  = Win32Interop.GetWindowIdFromWindow(hwnd);
            var appWindow = AppWindow.GetFromWindowId(windowId);

            appWindow.Resize(new SizeInt32(1380, 860));

            if (appWindow.Presenter is OverlappedPresenter p)
            {
                p.IsResizable    = true;
                p.IsMaximizable  = true;
            }
        }

        // ── Navigation ────────────────────────────────────────────────────────

        private void ViewTab_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is string tag)
            {
                NavigateTo(tag, null);
                UpdateViewTabStyles(btn);
            }
        }

        private void SidebarNav_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is string tag)
                NavigateTo(tag, btn);
        }

        private void NavigateTo(string destination, Button? navButton)
        {
            if (navButton != null)
                HighlightNavButton(navButton);

            switch (destination)
            {
                case "Library":
                case "AllManga":
                case "Favorites":
                case "Reading":
                    ContentFrame.Navigate(typeof(LibraryPage), destination);
                    break;

                case "Tags":
                case "TagStats":
                case "MergeAlias":
                    ContentFrame.Navigate(typeof(TagsPage), destination);
                    break;

                case "FavoriteTags":
                    ContentFrame.Navigate(typeof(FavoriteTagsPage));
                    break;

                case "Series":
                    ContentFrame.Navigate(typeof(SeriesPage));
                    break;

                case "Stats":
                    ContentFrame.Navigate(typeof(StatsPage));
                    break;

                case "Duplicates":
                    ContentFrame.Navigate(typeof(DuplicatesPage));
                    break;

                case "Sessions":
                    ContentFrame.Navigate(typeof(SessionsPage));
                    break;

                case "Artists":
                    ContentFrame.Navigate(typeof(ArtistsPage));
                    break;

                default:
                    ContentFrame.Navigate(typeof(LibraryPage), "Library");
                    break;
            }

            UpdateStatusMessage(destination);
        }

        private void HighlightNavButton(Button active)
        {
            Button[] all =
            {
                NavAllManga, NavFavorites, NavReading, NavSeries,
                NavDuplicates, NavSessions, NavBrowseTags, NavFavoriteTags, NavTagStats, NavMergeAlias, NavArtists
            };

            foreach (var btn in all)
            {
                btn.Background = new SolidColorBrush(Colors.Transparent);
                btn.Foreground = (SolidColorBrush)Application.Current.Resources["MutedTextBrush"];
            }

            active.Background = (SolidColorBrush)Application.Current.Resources["TagBackgroundBrush"];
            active.Foreground = (SolidColorBrush)Application.Current.Resources["PrimaryTextBrush"];
        }

        private void UpdateViewTabStyles(Button activeTab)
        {
            Button[] tabs = { TabLibrary, TabTags, TabSeries, TabStats };
            foreach (var tab in tabs)
            {
                tab.Background = new SolidColorBrush(Colors.Transparent);
                tab.Foreground = (SolidColorBrush)Application.Current.Resources["MutedTextBrush"];
            }
            activeTab.Background = (SolidColorBrush)Application.Current.Resources["TagBackgroundBrush"];
            activeTab.Foreground = (SolidColorBrush)Application.Current.Resources["PrimaryTextBrush"];
        }

        // ── Search ────────────────────────────────────────────────────────────

        private void GlobalSearch_QuerySubmitted(AutoSuggestBox sender,
            AutoSuggestBoxQuerySubmittedEventArgs args)
        {
            if (!string.IsNullOrWhiteSpace(args.QueryText))
            {
                ContentFrame.Navigate(typeof(LibraryPage), $"search:{args.QueryText}");
                UpdateStatusMessage($"Search: {args.QueryText}");
            }
        }

        private void GlobalSearch_TextChanged(AutoSuggestBox sender,
            AutoSuggestBoxTextChangedEventArgs args)
        {
            if (args.Reason != AutoSuggestionBoxTextChangeReason.UserInput) return;
            var suggestions = DatabaseService.Instance.AutocompleteTags(sender.Text);
            sender.ItemsSource = suggestions;
        }

        // ── Status bar ────────────────────────────────────────────────────────

        public void RefreshStatusBar()
        {
            var db    = DatabaseService.Instance;
            int total = db.GetTotalMangaCount();
            int pages = db.GetTotalPageCount();

            StatusTotalTitles.Text = $"{total:N0} titles";
            StatusTotalPages.Text  = $"{pages:N0} pages";

            BadgeAllManga.Text   = total.ToString();
            BadgeFavorites.Text  = db.GetFavoritesCount().ToString();
            BadgeReading.Text    = db.GetReadingCount().ToString();
            BadgeSeries.Text     = db.GetSeriesCount().ToString();
            BadgeDuplicates.Text = db.GetDuplicatesCount().ToString();
        }

        private void UpdateStatusMessage(string context)
        {
            StatusMessage.Text = context switch
            {
                "Library"    => "Library ready",
                "Favorites"  => "Showing favourites",
                "Reading"    => "Currently reading",
                "Series"     => "Series browser",
                "Tags"       => "Tag browser",
                "TagStats"   => "Tag statistics",
                "MergeAlias" => "Merge & alias tags",
                "Duplicates" => "Duplicate finder",
                "Sessions" => "CDisplayEx sessions",
                "Artists"    => "Artist browser",
                "FavoriteTags" => "Favorite tags",
                "Stats"      => "Library statistics",
                _ => context.StartsWith("Search:") || context.StartsWith("search:")
                     ? $"Search: {context.Split(':',2)[1]}"
                     : context
            };
        }

        // ── Bottom toolbar buttons ─────────────────────────────────────────────

        private void StatsButton_Click(object sender, RoutedEventArgs e)
            => NavigateTo("Stats", null);

        private async void SettingsButton_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new SettingsDialog { XamlRoot = this.Content.XamlRoot };
            await dialog.ShowAsync();
            // Refresh status bar in case root path or DB changed
            RefreshStatusBar();
        }

        private async void AboutButton_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new AboutDialog { XamlRoot = this.Content.XamlRoot };
            await dialog.ShowAsync();
        }

        // ── Clipboard watcher toast ───────────────────────────────────────────

        private void OnTagsSynced(string message, Models.ImportResult result)
        {
            // Already on UI thread via DispatcherQueue in ClipboardWatcherService
            ShowToast(message);
        }

        private async void ShowToast(string message)
        {
            ToastText.Text       = message;
            ToastPanel.Opacity   = 0;
            ToastPanel.Visibility = Visibility.Visible;

            // Fade in
            var fadeIn = new Microsoft.UI.Xaml.Media.Animation.DoubleAnimation
            {
                From     = 0, To = 1,
                Duration = new Duration(TimeSpan.FromMilliseconds(200))
            };
            var sbIn = new Microsoft.UI.Xaml.Media.Animation.Storyboard();
            Microsoft.UI.Xaml.Media.Animation.Storyboard.SetTarget(fadeIn, ToastPanel);
            Microsoft.UI.Xaml.Media.Animation.Storyboard.SetTargetProperty(fadeIn, "Opacity");
            sbIn.Children.Add(fadeIn);
            sbIn.Begin();

            await System.Threading.Tasks.Task.Delay(3000);

            // Fade out
            var fadeOut = new Microsoft.UI.Xaml.Media.Animation.DoubleAnimation
            {
                From     = 1, To = 0,
                Duration = new Duration(TimeSpan.FromMilliseconds(400))
            };
            var sbOut = new Microsoft.UI.Xaml.Media.Animation.Storyboard();
            Microsoft.UI.Xaml.Media.Animation.Storyboard.SetTarget(fadeOut, ToastPanel);
            Microsoft.UI.Xaml.Media.Animation.Storyboard.SetTargetProperty(fadeOut, "Opacity");
            sbOut.Completed += (_, _) => ToastPanel.Visibility = Visibility.Collapsed;
            sbOut.Children.Add(fadeOut);
            sbOut.Begin();
        }
    }
}
