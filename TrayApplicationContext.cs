using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace Text_Expander
{
    internal sealed class TrayApplicationContext : ApplicationContext
    {
        private const string ConfigurationFileName =
            "TextExpander.txt";

        private const string ConfigurationResourceName =
            "Text_Expander.TextExpander.template";

        private readonly NotifyIcon _trayIcon;
        private readonly ConfigLoader _configLoader;
        private readonly ConfigWatcher _configWatcher;
        private readonly ShortcutManager _shortcutManager;
        private readonly SynchronizationContext _uiContext;
        private readonly string _configPath;
        private readonly Icon? _customTrayIcon;

        private bool _disposed;

        public TrayApplicationContext()
        {
            _uiContext =
                SynchronizationContext.Current ??
                new WindowsFormsSynchronizationContext();

            _configPath = Path.Combine(
                AppContext.BaseDirectory,
                ConfigurationFileName);

            EnsureConfigurationFileExists();

            _configLoader = new ConfigLoader();
            _shortcutManager = new ShortcutManager();
            _configWatcher = new ConfigWatcher(_configPath);

            string iconPath = Path.Combine(
                AppContext.BaseDirectory,
                "Text_Expander.ico");

            if (File.Exists(iconPath))
            {
                _customTrayIcon = new Icon(iconPath);
            }

            var contextMenu = new ContextMenuStrip();

            contextMenu.Items.Add(
                "Otwórz konfigurację",
                null,
                OnOpenConfigurationClicked);

            contextMenu.Items.Add(
                "Przeładuj konfigurację",
                null,
                OnReloadConfigurationClicked);

            contextMenu.Items.Add(new ToolStripSeparator());

            contextMenu.Items.Add(
                "Zakończ",
                null,
                OnExitClicked);

            _trayIcon = new NotifyIcon
            {
                Icon =
                    _customTrayIcon ??
                    SystemIcons.Application,
                Text = "Text Expander",
                ContextMenuStrip = contextMenu,
                Visible = true
            };

            _shortcutManager.ShortcutPressed +=
                OnShortcutPressed;

            _configWatcher.ConfigurationChanged +=
                OnConfigurationChanged;

            ReloadConfiguration(true);
        }

        private void EnsureConfigurationFileExists()
        {
            if (File.Exists(_configPath))
                return;

            var assembly =
                typeof(TrayApplicationContext).Assembly;

            using Stream? resourceStream =
                assembly.GetManifestResourceStream(
                    ConfigurationResourceName);

            if (resourceStream is null)
            {
                throw new InvalidOperationException(
                    "Nie znaleziono osadzonego szablonu konfiguracji: " +
                    ConfigurationResourceName);
            }

            using FileStream configurationFile =
                new(
                    _configPath,
                    FileMode.CreateNew,
                    FileAccess.Write,
                    FileShare.None);

            resourceStream.CopyTo(configurationFile);
        }

        private void ReloadConfiguration(
            bool showErrorMessage)
        {
            try
            {
                IReadOnlyList<ShortcutDefinition> shortcuts =
                    _configLoader.Load(_configPath);

                _shortcutManager.SetShortcuts(shortcuts);

                SetTrayText(
                    $"Text Expander — skróty: {shortcuts.Count}");
            }
            catch (Exception ex)
            {
                SetTrayText(
                    "Text Expander — błąd konfiguracji");

                if (showErrorMessage)
                {
                    MessageBox.Show(
                        ex.Message,
                        "Text Expander",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                }
            }
        }

        private void OnConfigurationChanged()
        {
            _uiContext.Post(
                _ => ReloadConfiguration(false),
                null);
        }

        private async void OnShortcutPressed(
            ShortcutDefinition shortcut)
        {
            try
            {
                await TextSender.SendAsync(shortcut.Text);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "Text Expander",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void OnOpenConfigurationClicked(
            object? sender,
            EventArgs e)
        {
            Process.Start(
                new ProcessStartInfo
                {
                    FileName = _configPath,
                    UseShellExecute = true
                });
        }

        private void OnReloadConfigurationClicked(
            object? sender,
            EventArgs e)
        {
            ReloadConfiguration(true);
        }

        private void OnExitClicked(
            object? sender,
            EventArgs e)
        {
            ExitThread();
        }

        private void SetTrayText(string text)
        {
            _trayIcon.Text =
                text.Length > 63
                    ? text[..63]
                    : text;
        }

        protected override void ExitThreadCore()
        {
            if (_disposed)
                return;

            _disposed = true;

            _configWatcher.ConfigurationChanged -=
                OnConfigurationChanged;

            _shortcutManager.ShortcutPressed -=
                OnShortcutPressed;

            _configWatcher.Dispose();
            _shortcutManager.Dispose();

            _trayIcon.Visible = false;
            _trayIcon.Dispose();
            _customTrayIcon?.Dispose();

            base.ExitThreadCore();
        }
    }
}