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
                var bank = LoadQuestionBank(args);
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

    /// <summary>
    /// Loads the question bank, preferring the compiled-in copy so an installed
    /// build needs no data files, and falling back to a file for overrides.
    /// </summary>
    private static QuestionBank LoadQuestionBank(string[] args)
    {
        // An explicit argument always wins, so users can point at their own data.
        if (args.Length > 0 && !args[0].StartsWith('-') && File.Exists(args[0]))
            return QuestionBankLoader.Load(Path.GetFullPath(args[0]));

        var embedded = EmbeddedResources.OpenQuestionBank();
        if (embedded is not null)
        {
            using (embedded)
            {
                return QuestionBankLoader.Load(embedded, "embedded question bank");
            }
        }

        return QuestionBankLoader.Load(ResolveDataPath(args));
    }
}
