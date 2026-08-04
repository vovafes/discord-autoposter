using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using DiscordAutoposter.ViewModels;

namespace DiscordAutoposter.Views
{
    public partial class MessagesView : UserControl
    {
        public MessagesView()
        {
            InitializeComponent();
        }

        private async void OnAttachFilesClick(object sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            if (DataContext is not MessagesViewModel vm) return;

            TopLevel topLevel = TopLevel.GetTopLevel(this);
            if (topLevel == null) return;

            IReadOnlyList<IStorageFile> files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "Attach files to this message",
                AllowMultiple = true,
                FileTypeFilter = new[]
                {
                    new FilePickerFileType("Images and files")
                    {
                        Patterns = new[] { "*.png", "*.jpg", "*.jpeg", "*.gif", "*.webp", "*.mp4", "*.pdf", "*.*" },
                    },
                },
            });

            vm.AddAttachmentPaths(files.Select(f => f.TryGetLocalPath()).Where(p => p != null));
        }
    }
}
