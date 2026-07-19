using System;
using System.IO;

namespace Text_Expander
{
    internal sealed class ConfigWatcher : IDisposable
    {
        private readonly FileSystemWatcher _watcher;
        private readonly System.Threading.Timer _reloadTimer;
        private bool _disposed;

        public event Action? ConfigurationChanged;

        public ConfigWatcher(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath))
            {
                throw new ArgumentException(
                    "Ścieżka pliku konfiguracji nie może być pusta.",
                    nameof(filePath));
            }

            string fullPath = Path.GetFullPath(filePath);

            string directory =
                Path.GetDirectoryName(fullPath)
                ?? AppContext.BaseDirectory;

            string fileName = Path.GetFileName(fullPath);

            _reloadTimer = new System.Threading.Timer(
                OnReloadTimerElapsed,
                null,
                System.Threading.Timeout.Infinite,
                System.Threading.Timeout.Infinite);

            _watcher = new FileSystemWatcher(directory, fileName)
            {
                NotifyFilter =
                    NotifyFilters.LastWrite |
                    NotifyFilters.FileName |
                    NotifyFilters.Size,

                IncludeSubdirectories = false,
                EnableRaisingEvents = true
            };

            _watcher.Changed += OnFileChanged;
            _watcher.Created += OnFileChanged;
            _watcher.Deleted += OnFileChanged;
            _watcher.Renamed += OnFileRenamed;
        }

        private void OnFileChanged(
            object sender,
            FileSystemEventArgs e)
        {
            ScheduleReload();
        }

        private void OnFileRenamed(
            object sender,
            RenamedEventArgs e)
        {
            ScheduleReload();
        }

        private void ScheduleReload()
        {
            if (_disposed)
                return;

            _reloadTimer.Change(
                dueTime: 400,
                period: System.Threading.Timeout.Infinite);
        }

        private void OnReloadTimerElapsed(object? state)
        {
            if (_disposed)
                return;

            ConfigurationChanged?.Invoke();
        }

        public void Dispose()
        {
            if (_disposed)
                return;

            _disposed = true;

            _watcher.EnableRaisingEvents = false;

            _watcher.Changed -= OnFileChanged;
            _watcher.Created -= OnFileChanged;
            _watcher.Deleted -= OnFileChanged;
            _watcher.Renamed -= OnFileRenamed;

            _watcher.Dispose();
            _reloadTimer.Dispose();
        }
    }
}