using Avalonia.Controls;
using Avalonia.Threading;
using DiscordAutoposter.ViewModels;

namespace DiscordAutoposter;

public partial class MainWindow : Window
{
    private readonly MainWindowViewModel viewModel;

    public MainWindow()
    {
        InitializeComponent();
        viewModel = new MainWindowViewModel();
        DataContext = viewModel;

        Opened += (_, _) => Dispatcher.UIThread.Post(async () => await viewModel.InitializeAsync());
        Closing += (_, _) => viewModel.Shutdown();
    }
}
