using System.ComponentModel;
using System.Windows.Input;

public class TrackedSoftwareViewModel : INotifyPropertyChanged
{
    private readonly DataService _dataService;

    public TrackedSoftware TrackedSoftware { get; }

    public string Name => TrackedSoftware.Name;

    public string TimeSpentText =>
        $"Today: {TrackedSoftware.TodayUsageMinutes / 60}h {TrackedSoftware.TodayUsageMinutes % 60}m";

    public string GoalText =>
        $"Goal: {TrackedSoftware.DailyGoalMinutes / 60}h {TrackedSoftware.DailyGoalMinutes % 60}m";

    public double ProgressPercentage =>
        Math.Min(1.0, (double)TrackedSoftware.TodayUsageMinutes / TrackedSoftware.DailyGoalMinutes);

    public bool IsGoalMet => TrackedSoftware.TodayUsageMinutes >= TrackedSoftware.DailyGoalMinutes;

    public string StreakText =>
        TrackedSoftware.CurrentStreak == 0 ? "No Streak" : $"{TrackedSoftware.CurrentStreak} days";

    public Color StreakColor =>
        TrackedSoftware.CurrentStreak == 0 ? Colors.Gray :
        TrackedSoftware.CurrentStreak < 7 ? Colors.Orange :
        TrackedSoftware.CurrentStreak < 30 ? Colors.Blue : Colors.Green;

    public ICommand ShareCommand { get; }

    public TrackedSoftwareViewModel(TrackedSoftware software, DataService dataService)
    {
        TrackedSoftware = software;
        _dataService = dataService;
        ShareCommand = new Command(async () => await ShareStreak());
    }

    public void UpdateFromMonitoring(int todayUsageMinutes)
    {
        if (TrackedSoftware.TodayUsageMinutes != todayUsageMinutes)
        {
            TrackedSoftware.TodayUsageMinutes = todayUsageMinutes;
            _dataService.UpdateSoftwareUsage(TrackedSoftware);

            // Check if goal was just met
            if (IsGoalMet && TrackedSoftware.LastStreakDate.Date != DateTime.Today)
            {
                TrackedSoftware.CurrentStreak++;
                TrackedSoftware.LastStreakDate = DateTime.Today;

                if (TrackedSoftware.CurrentStreak > TrackedSoftware.BestStreak)
                {
                    TrackedSoftware.BestStreak = TrackedSoftware.CurrentStreak;
                }

                _dataService.UpdateSoftware(TrackedSoftware);
            }

            OnPropertyChanged(nameof(TimeSpentText));
            OnPropertyChanged(nameof(ProgressPercentage));
            OnPropertyChanged(nameof(IsGoalMet));
            OnPropertyChanged(nameof(StreakText));
            OnPropertyChanged(nameof(StreakColor));
        }
    }

    private async Task ShareStreak()
    {
        var message = $"🔥 I've maintained a {TrackedSoftware.CurrentStreak}-day streak using {TrackedSoftware.Name}! " +
                     $"My goal is {TrackedSoftware.DailyGoalMinutes} minutes per day. #SoftwareStreaks";

        await Share.RequestAsync(new ShareTextRequest
        {
            Text = message,
            Title = "Share My Software Streak"
        });
    }

    public event PropertyChangedEventHandler PropertyChanged;

    protected virtual void OnPropertyChanged(string propertyName)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
