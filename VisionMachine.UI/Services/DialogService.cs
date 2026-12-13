using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows;
using Microsoft.Win32;

namespace VisionMachine.UI.Services
{
    public sealed class DialogService : IDialogService
    {
        public void ShowInfo(string title, string message)
        {
            MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Information);
        }

        public bool Confirm(string title, string message)
        {
            return MessageBox.Show(message, title, MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes;
        }

        public bool SaveTextFile(string filter, string defaultFileName, string content)
        {
            var dialog = new SaveFileDialog
            {
                Filter = filter,
                FileName = defaultFileName
            };

            if (dialog.ShowDialog() != true)
            {
                return false;
            }

            File.WriteAllText(dialog.FileName, content, Encoding.UTF8);
            return true;
        }

        public bool OpenFolder(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || !Directory.Exists(path))
            {
                return false;
            }

            Process.Start("explorer.exe", "\"" + path + "\"");
            return true;
        }
    }
}
