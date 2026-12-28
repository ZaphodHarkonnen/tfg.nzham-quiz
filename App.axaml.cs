using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using nzart_quiz.Services;
using nzart_quiz.ViewModels;
using nzart_quiz.Views;

namespace nzart_quiz;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            try
            {
                var args = desktop.Args ?? Array.Empty<string>();
                var dataPath = ResolveDataPath(args);
                var bank = QuestionBankLoader.Load(dataPath);
                var store = new StatsStore(StatsStore.DefaultDatabasePath());

                var vm = new MainViewModel(bank, store);
                vm.Initialize();

                // Optional --stats flag opens the statistics screen first.
                if (args.Any(a => string.Equals(a, "--stats", StringComparison.OrdinalIgnoreCase)))
                    vm.ShowStatsCommand.Execute(null);

                desktop.MainWindow = new MainWindow { DataContext = vm };
            }
            catch (Exception ex)
            {
                desktop.MainWindow = StartupErrorWindow.Create(ex.Message);
            }
        }

        base.OnFrameworkInitializationCompleted();
    }

    private static string ResolveDataPath(string[] args)
    {
        // Optional first non-flag argument overrides the bundled question bank.
        if (args.Length > 0 && !args[0].StartsWith('-') && File.Exists(args[0]))
            return Path.GetFullPath(args[0]);

        if (File.Exists(PathResolver.DefaultDataPath))
            return PathResolver.DefaultDataPath;

        // Fall back to the source tree when run straight from the repo.
        return Path.Combine(PathResolver.AppDirectory, "data", "nzart.json");
    }
}
