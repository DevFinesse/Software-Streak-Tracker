using System.Collections.ObjectModel;
using System.Diagnostics;

namespace SoftwareStreakTracker;

public partial class AddSoftwarePage : ContentPage
{
    private readonly DataService _dataService;
    public ObservableCollection<InstalledSoftwareItem> InstalledSoftware { get; set; }
    public event EventHandler<TrackedSoftware> SoftwareAdded;

    public AddSoftwarePage(DataService dataService)
    {
        InitializeComponent();
        _dataService = dataService;
        InstalledSoftware = new ObservableCollection<InstalledSoftwareItem>();

        LoadInstalledSoftware();
        InstalledSoftwareList.ItemsSource = InstalledSoftware;
    }

    private void LoadInstalledSoftware()
    {
        var processes = Process.GetProcesses()
            .Where(p => !string.IsNullOrEmpty(p.MainWindowTitle))
            .GroupBy(p => p.ProcessName)
            .Select(g => g.First())
            .OrderBy(p => p.ProcessName)
            .ToList();

        foreach (var process in processes)
        {
            try
            {
                InstalledSoftware.Add(new InstalledSoftwareItem
                {
                    Name = process.MainWindowTitle ?? process.ProcessName,
                    ProcessName = process.ProcessName,
                    ExecutablePath = process.MainModule?.FileName ?? ""
                });
            }
            catch
            {
                // Skip processes we can't access
            }
        }
    }

    private async void OnAddSoftwareClicked(object sender, EventArgs e)
    {
        var selectedItems = InstalledSoftware.Where(x => x.IsSelected).ToList();

        if (!selectedItems.Any() && string.IsNullOrWhiteSpace(CustomSoftwareEntry.Text))
        {
            await DisplayAlert("Error", "Please select software or enter a custom name.", "OK");
            return;
        }

        var hours = int.TryParse(HoursEntry.Text, out var h) ? h : 0;
        var minutes = int.TryParse(MinutesEntry.Text, out var m) ? m : 30;
        var totalMinutes = hours * 60 + minutes;

        if (totalMinutes <= 0)
        {
            await DisplayAlert("Error", "Please set a valid time goal.", "OK");
            return;
        }

        // Add selected software
        foreach (var item in selectedItems)
        {
            var software = new TrackedSoftware
            {
                Name = item.Name,
                ProcessName = item.ProcessName,
                ExecutablePath = item.ExecutablePath,
                DailyGoalMinutes = totalMinutes,
                CreatedDate = DateTime.Now
            };

            _dataService.AddSoftware(software);
            SoftwareAdded?.Invoke(this, software);
        }

        // Add custom software if specified
        if (!string.IsNullOrWhiteSpace(CustomSoftwareEntry.Text))
        {
            var customSoftware = new TrackedSoftware
            {
                Name = CustomSoftwareEntry.Text.Trim(),
                ProcessName = CustomSoftwareEntry.Text.Trim().ToLower(),
                ExecutablePath = "",
                DailyGoalMinutes = totalMinutes,
                CreatedDate = DateTime.Now
            };

            _dataService.AddSoftware(customSoftware);
            SoftwareAdded?.Invoke(this, customSoftware);
        }

        await Navigation.PopAsync();
    }
}

public class InstalledSoftwareItem
{
    public string Name { get; set; }
    public string ProcessName { get; set; }
    public string ExecutablePath { get; set; }
    public bool IsSelected { get; set; }
}