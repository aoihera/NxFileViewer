using System;
using System.IO;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace NxFileViewer.Avalonia;

public partial class MainWindow
{
    private void AddLinuxShortcutSettings()
    {
        var group = ProgramGroup(_text.LinuxShortcuts);
        var status = new TextBlock { TextWrapping = TextWrapping.Wrap };
        var menu = new Button
        {
            Content = _text.LinuxShortcutMenu,
            Margin = new Thickness(0, 0, 8, 4)
        };
        var desktop = new Button { Content = _text.LinuxShortcutDesktop };
        menu.Click += (_, _) => CreateShortcut(false);
        desktop.Click += (_, _) => CreateShortcut(true);
        group.Children.Add(new WrapPanel { Children = { menu, desktop } });
        group.Children.Add(status);

        void CreateShortcut(bool onDesktop)
        {
            try
            {
                var appImage = ViewerDataDirectory.IsAppImage;
                var executable = (appImage ? Environment.GetEnvironmentVariable("APPIMAGE") : Environment.ProcessPath)
                    ?? throw new IOException(_text.LinuxShortcutNoExecutable);
                var dataHome = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData,
                    Environment.SpecialFolderOption.DoNotVerify);
                var directory = onDesktop
                    ? Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory, Environment.SpecialFolderOption.DoNotVerify)
                    : Path.Combine(dataHome, "applications");
                if (string.IsNullOrEmpty(directory) || (onDesktop &&
                    Path.TrimEndingDirectorySeparator(directory) == Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)))
                    throw new IOException(_text.LinuxShortcutNoDesktop);
                var launcher = LinuxDesktopLauncher.Create(executable, dataHome, directory, appImage);
                status.Text = _text.LinuxShortcutCreated + Environment.NewLine + launcher;
                if (onDesktop)
                    status.Text += Environment.NewLine + _text.LinuxShortcutAllow;
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidOperationException or ArgumentException)
            {
                status.Text = error.Message;
            }
        }
    }
}
