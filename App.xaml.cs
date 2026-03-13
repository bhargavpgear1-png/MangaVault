using Microsoft.UI.Xaml;
using MangaVault.Services;
using System;
using System.IO;
using Windows.UI.Popups;

namespace MangaVault
{
    /// <summary>
    /// Application entry point.
    /// Resolves the database path, initialises DatabaseService, then shows MainWindow.
    ///
    /// DB path resolution order:
    ///   1. %LOCALAPPDATA%\MangaVault\db_path.txt  — stores the user's chosen path across sessions.
    ///   2. If that file is absent, defaults to %LOCALAPPDATA%\MangaVault\MangaDB.sqlite.
    ///
    /// On first run the user can open an existing MangaDB.sqlite via Settings → Database.
    /// </summary>
    public partial class App : Application
    {
        /// <summary>The single MainWindow instance kept alive for the app's lifetime.</summary>
        public static MainWindow? MainWindow { get; private set; }

        /// <summary>The full path to the active MangaDB.sqlite file.</summary>
        public static string DbPath { get; private set; } = string.Empty;

        public App()
        {
            try
            {
                LogError("App() constructor started");
                this.InitializeComponent();
                LogError("InitializeComponent() completed");

                // Capture any crash paths that bypass local try/catch.
                this.UnhandledException += (_, e) =>
                {
                    LogError($"UI UnhandledException: {e.Exception.GetType().Name}: {e.Exception.Message}");
                    LogError($"Stack: {e.Exception.StackTrace}");
                };

                AppDomain.CurrentDomain.UnhandledException += (_, e) =>
                {
                    if (e.ExceptionObject is Exception ex)
                    {
                        LogError($"AppDomain UnhandledException: {ex.GetType().Name}: {ex.Message}");
                        LogError($"Stack: {ex.StackTrace}");
                    }
                    else
                    {
                        LogError("AppDomain UnhandledException: non-Exception object");
                    }
                };

                System.Threading.Tasks.TaskScheduler.UnobservedTaskException += (_, e) =>
                {
                    LogError($"UnobservedTaskException: {e.Exception.GetType().Name}: {e.Exception.Message}");
                    LogError($"Stack: {e.Exception.StackTrace}");
                    e.SetObserved();
                };
            }
            catch (Exception ex)
            {
                LogError($"Exception in App constructor: {ex.GetType().Name}: {ex.Message}");
                LogError($"Stack: {ex.StackTrace}");
                if (ex.InnerException != null)
                {
                    LogError($"Inner: {ex.InnerException.Message}\n{ex.InnerException.StackTrace}");
                }
                throw;
            }
        }

        private static void LogError(string message)
        {
            try
            {
                string logPath = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "MangaVault", "error.log");
                
                File.AppendAllText(logPath, message + "\n");
            }
            catch { }
        }

        private static void LogError(Exception ex)
        {
            LogError($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {ex.GetType().Name}: {ex.Message}\n{ex.StackTrace}");
        }

        protected override void OnLaunched(LaunchActivatedEventArgs args)
        {
            try
            {
                LogError($"OnLaunched started at {DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}");
                
                DbPath = ResolveDbPath();
                LogError($"DbPath resolved: {DbPath}");

                // Initialise the database — creates schema on first run,
                // or connects to the existing MangaDB.sqlite safely.
                DatabaseService.Instance.Initialise(DbPath);
                LogError("DatabaseService initialized");

                SessionService.Instance.Initialise(DbPath);
                LogError("SessionService initialized");

                // Pre-load the favourite tags cache so tag chips can render bold immediately.
                Services.FavoriteTagService.Instance.Load();
                LogError("FavoriteTagService loaded");

                MainWindow = new MainWindow();
                LogError("MainWindow created");
                
                MainWindow.Activate();
                LogError("MainWindow activated");
            }
            catch (Exception ex)
            {
                LogError($"Exception in OnLaunched: {ex.GetType().Name}: {ex.Message}\n{ex.StackTrace}");
                LogError($"InnerException: {ex.InnerException?.Message}");
            }
        }

        /// <summary>
        /// Finds the database file to open.
        /// Reads a saved path pointer from db_path.txt; creates a default path if absent.
        /// </summary>
        private static string ResolveDbPath()
        {
            string appDataDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "MangaVault");

            Directory.CreateDirectory(appDataDir);

            string pointerFile = Path.Combine(appDataDir, "db_path.txt");

            if (File.Exists(pointerFile))
            {
                string savedPath = File.ReadAllText(pointerFile).Trim();
                if (!string.IsNullOrWhiteSpace(savedPath))
                    return savedPath;
            }

            // Default location — user can change this via Settings → Database.
            return Path.Combine(appDataDir, "MangaDB.sqlite");
        }

        /// <summary>
        /// Saves a new database path choice and restarts the database connection.
        /// Called from SettingsDialog when the user selects a different DB file.
        /// </summary>
        public static void ChangeDbPath(string newPath)
        {
            string appDataDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "MangaVault");
            Directory.CreateDirectory(appDataDir);

            string pointerFile = Path.Combine(appDataDir, "db_path.txt");
            File.WriteAllText(pointerFile, newPath);

            DbPath = newPath;
            DatabaseService.Instance.Initialise(newPath);
            SessionService.Instance.Initialise(newPath);
            Services.FavoriteTagService.Instance.Load();
        }
    }
}
