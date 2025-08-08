using Microsoft.Maui.Controls;
using System.Collections.ObjectModel;
using System.ComponentModel;
using Timer = System.Timers.Timer;
using Microsoft.Maui.ApplicationModel;

namespace SoftwareStreakTracker
{
    public partial class MainPage : ContentPage, INotifyPropertyChanged
    {
        private readonly SoftwareMonitoringService _monitoringService;
        private readonly DataService _dataService;
        private Timer? _updateTimer;

        protected override void OnPropertyChanged(string? propertyName = null)
        {
            base.OnPropertyChanged(propertyName);
        }

        public Command<TrackedSoftwareViewModel> RemoveSoftwareCommand { get; private set; }

        public ObservableCollection<TrackedSoftwareViewModel> TrackedSoftware { get; set; }

        public MainPage(DataService dataService, SoftwareMonitoringService monitoringService)
        {
            _dataService = dataService;
            _monitoringService = monitoringService;
            TrackedSoftware = new ObservableCollection<TrackedSoftwareViewModel>();
            RemoveSoftwareCommand = new Command<TrackedSoftwareViewModel>(ExecuteRemoveCommand);
            BindingContext = this;

            InitializeComponent();
            LoadTrackedSoftware();
            StartMonitoring();
            SetupUpdateTimer();
        }

        private void LoadTrackedSoftware()
        {
            var software = _dataService.GetTrackedSoftware();
            TrackedSoftware.Clear();

            foreach (var item in software)
            {
                TrackedSoftware.Add(new TrackedSoftwareViewModel(item, _dataService));
            }

            UpdateSummary();
        }

        private void StartMonitoring()
        {
            _monitoringService.StartMonitoring(TrackedSoftware.Select(x => x.TrackedSoftware).ToList());
        }

        private void SetupUpdateTimer()
        {
            _updateTimer = new System.Timers.Timer(5000); // Update every 5 seconds
            _updateTimer.Elapsed += (s, e) =>
            {
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    UpdateProgress();
                    UpdateSummary();
                });
            };
            _updateTimer.Start();
        }

        private void UpdateProgress()
        {
            foreach (var software in TrackedSoftware)
            {
                software.UpdateFromMonitoring(_monitoringService.GetTodayUsage(software.TrackedSoftware.ProcessName));
            }
        }

        public string TotalTime { get; private set; } = "0h 0m";
        public string CompletedGoals { get; private set; } = "0/0";
        public string ActiveStreaks { get; private set; } = "0";

        private void UpdateSummary()
        {
            var totalMinutes = TrackedSoftware.Sum(x => x.TrackedSoftware.TodayUsageMinutes);
            var hours = totalMinutes / 60;
            var minutes = totalMinutes % 60;
            TotalTime = $"{hours}h {minutes}m";
            OnPropertyChanged(nameof(TotalTime));

            var completedGoals = TrackedSoftware.Count(x => x.IsGoalMet);
            CompletedGoals = $"{completedGoals}/{TrackedSoftware.Count}";
            OnPropertyChanged(nameof(CompletedGoals));

            var activeStreaks = TrackedSoftware.Count(x => x.TrackedSoftware.CurrentStreak > 0);
            ActiveStreaks = activeStreaks.ToString();
            OnPropertyChanged(nameof(ActiveStreaks));
        }

        private async void OnAddSoftwareClicked(object sender, EventArgs e)
        {
            var addPage = new AddSoftwarePage(_dataService);
            addPage.SoftwareAdded += (s, software) =>
            {
                TrackedSoftware.Add(new TrackedSoftwareViewModel(software, _dataService));
                StartMonitoring();
            };

            await Navigation.PushAsync(addPage);
        }

        private async Task RemoveSoftware(TrackedSoftwareViewModel software)
        {
            bool answer = await DisplayAlert("Remove Software",
                $"Are you sure you want to stop tracking {software.Name}?",
                "Yes", "No");

            if (answer)
            {
                TrackedSoftware.Remove(software);
                _dataService.DeleteSoftware(software.TrackedSoftware.Id);
                // Restart monitoring with updated list
                StartMonitoring();
                UpdateSummary();
            }
        }

        private async void ExecuteRemoveCommand(TrackedSoftwareViewModel software)
        {
            if (software != null)
            {
                await RemoveSoftware(software);
            }
        }

        private async void OnRemoveSoftwareClicked(object sender, EventArgs e)
        {
            if (sender is Button button && button.BindingContext is TrackedSoftwareViewModel software)
            {
                bool answer = await DisplayAlert("Remove Software",
                    $"Are you sure you want to stop tracking {software.Name}?",
                    "Yes", "No");

                if (answer)
                {
                    TrackedSoftware.Remove(software);
                    _dataService.DeleteSoftware(software.TrackedSoftware.Id);
                    // Restart monitoring with updated list
                    StartMonitoring();
                    UpdateSummary();
                }
            }
        }
    }
}