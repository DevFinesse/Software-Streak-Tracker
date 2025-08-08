using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

public class SoftwareMonitoringService
{
    private readonly Dictionary<string, DateTime> _lastActivityTime = new();
    private readonly Dictionary<string, int> _todayUsage = new();
    private readonly DataService _dataService;
    private System.Timers.Timer _monitoringTimer;
    private System.Timers.Timer _persistenceTimer;
    private DateTime _lastPersistDate = DateTime.Now.Date;

    public SoftwareMonitoringService(DataService dataService)
    {
        _dataService = dataService;
        InitializeUsageFromDatabase();
    }

    private void InitializeUsageFromDatabase()
    {
        try
        {
            var trackedSoftware = _dataService.GetTrackedSoftware();
            foreach (var software in trackedSoftware)
            {
                if (software.LastStreakDate.Date == DateTime.Now.Date)
                {
                    _todayUsage[software.ProcessName] = software.TodayUsageMinutes * 60; // Convert minutes to seconds
                }
                else
                {
                    _todayUsage[software.ProcessName] = 0;
                }
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Error initializing usage from database: {ex.Message}");
        }
    }

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern int GetWindowText(IntPtr hWnd, StringBuilder text, int count);

    [DllImport("user32.dll")]
    private static extern int GetWindowTextLength(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

    public void StartMonitoring(List<TrackedSoftware> trackedSoftware)
    {
        // Initialize monitoring timer
        _monitoringTimer = new System.Timers.Timer(1000); // Check every second
        _monitoringTimer.Elapsed += (s, e) => MonitorActiveWindow(trackedSoftware);
        _monitoringTimer.Start();

        // Initialize persistence timer to save data every minute
        _persistenceTimer = new System.Timers.Timer(60000); // Save every minute
        _persistenceTimer.Elapsed += (s, e) => PersistUsageData(trackedSoftware);
        _persistenceTimer.Start();
    }

    private void PersistUsageData(List<TrackedSoftware> trackedSoftware)
    {
        try
        {
            var now = DateTime.Now;

            // Check if day has changed
            if (now.Date != _lastPersistDate)
            {
                // Reset usage for new day
                _todayUsage.Clear();
                _lastPersistDate = now.Date;
            }

            foreach (var software in trackedSoftware)
            {
                var usage = _todayUsage.GetValueOrDefault(software.ProcessName, 0);
                var minutesUsed = usage / 60; // Convert seconds to minutes

                if (software.TodayUsageMinutes != minutesUsed || 
                    software.LastStreakDate.Date != now.Date)
                {
                    software.TodayUsageMinutes = minutesUsed;
                    software.LastStreakDate = now;

                    // Update streak if daily goal is met
                    if (minutesUsed >= software.DailyGoalMinutes)
                    {
                        if (software.LastStreakDate.Date == now.Date.AddDays(-1))
                        {
                            software.CurrentStreak++;
                            if (software.CurrentStreak > software.BestStreak)
                            {
                                software.BestStreak = software.CurrentStreak;
                            }
                        }
                        else if (software.LastStreakDate.Date != now.Date)
                        {
                            software.CurrentStreak = 1;
                        }
                    }

                    _dataService.UpdateSoftwareUsage(software);
                }
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Error persisting usage data: {ex.Message}");
        }
    }

    private void MonitorActiveWindow(List<TrackedSoftware> trackedSoftware)
    {
        try
        {
            var foregroundWindow = GetForegroundWindow();
            if (foregroundWindow == IntPtr.Zero) return;
            
            GetWindowThreadProcessId(foregroundWindow, out uint processId);
            if (processId == 0) return;

            var process = Process.GetProcessById((int)processId);
            var processName = process.ProcessName;

            var trackedItem = trackedSoftware.FirstOrDefault(x =>
                x.ProcessName.Equals(processName, StringComparison.OrdinalIgnoreCase));

            if (trackedItem != null)
            {
                var now = DateTime.Now;

                // Check if day has changed
                if (now.Date != _lastPersistDate)
                {
                    _todayUsage.Clear();
                    _lastPersistDate = now.Date;
                }

                if (_lastActivityTime.ContainsKey(processName))
                {
                    var timeDiff = (now - _lastActivityTime[processName]).TotalSeconds;
                    if (timeDiff < 5) // Only count if less than 5 seconds since last check
                    {
                        _todayUsage[processName] = _todayUsage.GetValueOrDefault(processName, 0) + 1;
                    }
                }

                _lastActivityTime[processName] = now;
            }
        }
        catch (Exception ex)
        {
            // Handle exceptions silently - process might have closed, etc.
        }
    }

    public int GetTodayUsage(string processName)
    {
        return _todayUsage.GetValueOrDefault(processName, 0) / 60; // Convert seconds to minutes
    }

    public void StopMonitoring()
    {
        try
        {
            _monitoringTimer?.Stop();
            _monitoringTimer?.Dispose();
            
            _persistenceTimer?.Stop();
            _persistenceTimer?.Dispose();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Error stopping monitoring: {ex.Message}");
        }
    }
}