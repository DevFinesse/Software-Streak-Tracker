using SQLite;
using System.Diagnostics;

public class DataService : IDisposable
{
    private readonly string _dbPath;
    private readonly SQLiteConnection _database;
    private bool _disposed;

    private bool IsValidId(int id)
    {
        if (id <= 0)
        {
            Debug.WriteLine($"Invalid software ID provided: {id}");
            return false;
        }
        return true;
    }

    private bool VerifyDatabaseConnection()
    {
        try
        {
            // Simple query to verify database connection
            _database.ExecuteScalar<int>("SELECT COUNT(*) FROM sqlite_master");
            return true;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Database connection verification failed: {ex.Message}");
            return false;
        }
    }

    private bool DoesSoftwareExist(int id)
    {
        if (!IsValidId(id))
        {
            return false;
        }

        try
        {
            if (!VerifyDatabaseConnection())
            {
                Debug.WriteLine("Database connection is not valid");
                return false;
            }
            return _database.Find<TrackedSoftware>(id) != null;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Error checking software existence: {ex.Message}");
            return false;
        }
    }

    public DataService()
    {
        // Ensure we use LocalApplicationData for persistent storage
        string appDataPath = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        string appFolder = Path.Combine(appDataPath, "SoftwareStreakTracker");
        
        // Create the directory if it doesn't exist
        if (!Directory.Exists(appFolder))
        {
            Directory.CreateDirectory(appFolder);
        }

        _dbPath = Path.Combine(appFolder, "SoftwareStreaks.db3");
        Debug.WriteLine($"Database path: {_dbPath}");

        bool isNewDatabase = !File.Exists(_dbPath);
        
        try
        {
            _database = new SQLiteConnection(_dbPath);
            _database.CreateTable<TrackedSoftware>();

            if (isNewDatabase)
            {
                Debug.WriteLine("Created new database file");
            }
            else
            {
                Debug.WriteLine("Connected to existing database file");
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Error initializing database: {ex.Message}");
            throw;
        }
    }

    public List<TrackedSoftware> GetTrackedSoftware()
    {
        ThrowIfDisposed();
        try
        {
            if (!VerifyDatabaseConnection())
            {
                Debug.WriteLine("Database connection is not valid when retrieving software list");
                return new List<TrackedSoftware>();
            }

            var list = _database.Table<TrackedSoftware>().ToList();
            Debug.WriteLine($"Retrieved {list.Count} software entries from database");
            return list;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Error retrieving software list: {ex.Message}");
            return new List<TrackedSoftware>();
        }
    }

    public TrackedSoftware? GetSoftwareById(int id)
    {
        ThrowIfDisposed();
        if (id <= 0)
            throw new ArgumentException($"Invalid software ID: {id}", nameof(id));

        try
        {
            var software = _database.Find<TrackedSoftware>(id);
            if (software == null)
            {
                Debug.WriteLine($"Software with ID {id} not found in database");
                return null;
            }
            return software;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Error retrieving software with ID {id}: {ex.Message}");
            return null;
        }
    }

    public void AddSoftware(TrackedSoftware software)
    {
        ThrowIfDisposed();
        if (software == null)
            throw new ArgumentNullException(nameof(software));

        try
        {
            _database.Insert(software);
        }
        catch (SQLiteException ex)
        {
            throw new InvalidOperationException($"Failed to add software '{software.Name}'", ex);
        }
    }

    public void UpdateSoftware(TrackedSoftware software)
    {
        ThrowIfDisposed();
        if (software == null)
            throw new ArgumentNullException(nameof(software));
        if (software.Id <= 0)
            throw new ArgumentException("Invalid software ID", nameof(software));

        try
        {
            var result = _database.Update(software);
            if (result == 0)
                throw new InvalidOperationException($"Software with ID {software.Id} not found");
        }
        catch (SQLiteException ex)
        {
            throw new InvalidOperationException($"Failed to update software '{software.Name}'", ex);
        }
    }

    public bool UpdateSoftwareUsage(TrackedSoftware software)
    {
        ThrowIfDisposed();
        if (software == null)
        {
            Debug.WriteLine("Attempted to update null software");
            return false;
        }
        
        if (!IsValidId(software.Id))
        {
            Debug.WriteLine($"Attempted to update software with invalid ID: {software.Id}");
            return false;
        }

        try
        {
            // Check if software exists before attempting update
            var existingSoftware = _database.Find<TrackedSoftware>(software.Id);
            if (existingSoftware == null)
            {
                Debug.WriteLine($"Software with ID {software.Id} no longer exists in database. Skipping usage update.");
                return false;
            }

            // Create a new instance with updated usage while preserving other data
            var updatedSoftware = existingSoftware.Clone();
            updatedSoftware.CurrentStreak = software.CurrentStreak;
            updatedSoftware.BestStreak = software.BestStreak;
            updatedSoftware.LastStreakDate = software.LastStreakDate;
            updatedSoftware.TodayUsageMinutes = software.TodayUsageMinutes;
            
            var result = _database.Update(updatedSoftware);
            if (result > 0)
            {
                Debug.WriteLine($"Successfully updated usage for software ID {software.Id}");
                return true;
            }
            Debug.WriteLine($"Failed to update usage for software ID {software.Id}");
            return false;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Error updating software usage for ID {software.Id}: {ex.Message}");
            return false;
        }
    }

    public void DeleteSoftware(int id)
    {
        ThrowIfDisposed();
        if (id <= 0)
            throw new ArgumentException("Invalid software ID", nameof(id));

        try
        {
            var result = _database.Delete<TrackedSoftware>(id);
            if (result == 0)
                throw new InvalidOperationException($"Software with ID {id} not found");
        }
        catch (SQLiteException ex)
        {
            throw new InvalidOperationException($"Failed to delete software with ID {id}", ex);
        }
    }

    private void ThrowIfDisposed()
    {
        if (_disposed)
            throw new ObjectDisposedException(nameof(DataService));
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _database?.Close();
            _database?.Dispose();
            _disposed = true;
        }
    }
}