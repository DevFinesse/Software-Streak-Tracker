using SQLite;

public class TrackedSoftware
{
    private int _id;

    public TrackedSoftware()
    {
        _id = 0;
        Name = string.Empty;
        ProcessName = string.Empty;
        ExecutablePath = string.Empty;
        LastStreakDate = DateTime.Now;
        CreatedDate = DateTime.Now;
    }

    // Copy constructor to ensure proper cloning
    public TrackedSoftware(TrackedSoftware other)
    {
        if (other == null) throw new ArgumentNullException(nameof(other));
        
        _id = other._id;
        Name = other.Name;
        ProcessName = other.ProcessName;
        ExecutablePath = other.ExecutablePath;
        DailyGoalMinutes = other.DailyGoalMinutes;
        CurrentStreak = other.CurrentStreak;
        BestStreak = other.BestStreak;
        LastStreakDate = other.LastStreakDate;
        TodayUsageMinutes = other.TodayUsageMinutes;
        CreatedDate = other.CreatedDate;
    }

    // Clone method for safe copying
    public TrackedSoftware Clone()
    {
        return new TrackedSoftware(this);
    }

    [PrimaryKey, AutoIncrement]
    public int Id 
    { 
        get => _id;
        set
        {
            if (_id != 0 && value != _id)
            {
                throw new InvalidOperationException("Cannot change Id once it has been set");
            }
            _id = value;
        }
    }
    
    [NotNull]
    public string Name { get; set; }
    
    [NotNull]
    public string ProcessName { get; set; } = string.Empty;
    
    [NotNull]
    public string ExecutablePath { get; set; } = string.Empty;
    public int DailyGoalMinutes { get; set; }
    public int CurrentStreak { get; set; }
    public int BestStreak { get; set; }
    public DateTime LastStreakDate { get; set; }
    public int TodayUsageMinutes { get; set; }
    public DateTime CreatedDate { get; set; }
}