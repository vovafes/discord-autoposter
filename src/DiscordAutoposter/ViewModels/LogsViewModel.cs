using System.Collections.ObjectModel;
using DiscordAutoposter.Services;

namespace DiscordAutoposter.ViewModels
{
    public class LogsViewModel : ViewModelBase
    {
        public ObservableCollection<string> MessageLogs { get; } = new ObservableCollection<string>();
        public ObservableCollection<string> SearchLogs { get; } = new ObservableCollection<string>();

        public LogsViewModel(JobRunnerService jobs)
        {
            jobs.LogAdded += (_, e) =>
            {
                ObservableCollection<string> target = e.IsSearchJob ? SearchLogs : MessageLogs;
                target.Insert(0, e.Text);
                while (target.Count > 500) target.RemoveAt(target.Count - 1);
            };
        }
    }
}
