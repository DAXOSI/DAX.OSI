using System.Text.Json;
using System.Text.Json.Serialization;
using DOSI.Core.System;

namespace DOSI.Core.Users;

public class User
{
    [JsonPropertyName("username")]
    public string Username { get; set; } = string.Empty;

    [JsonPropertyName("password")]
    public string Password { get; set; } = string.Empty;

    [JsonPropertyName("createdDate")]
    public DateTime CreatedDate { get; set; } = DateTime.Now;

    [JsonPropertyName("lastLoginDate")]
    public DateTime LastLoginDate { get; set; } = DateTime.Now;

    [JsonPropertyName("isAdmin")]
    public bool IsAdmin { get; set; }

    [JsonPropertyName("profileAccent")]
    public string ProfileAccent { get; set; } = "Blue";
    
    public bool ValidatePassword(string password)
    {
        // Empty password means no password required
        if (string.IsNullOrEmpty(Password))
            return true;
        return Password == password;
    }
}

public class UserManager
{
    private static UserManager? _instance;
    private static readonly object Lock = new();
    
    private readonly List<User> _users = new();
    private User? _currentUser;

    public static UserManager Instance
    {
        get
        {
            if (_instance == null)
            {
                lock (Lock)
                {
                    _instance ??= new UserManager();
                }
            }
            return _instance;
        }
    }

    public User? CurrentUser => _currentUser;
    public IReadOnlyList<User> Users => _users.AsReadOnly();

    private UserManager()
    {
        LoadAllUsers();
    }

    private static string GetUsersRootPath()
    {
        return Path.Combine(SystemConfiguration.DosiRootPath, "Users");
    }

    private static string GetUserFolderPath(string username)
    {
        return Path.Combine(GetUsersRootPath(), username);
    }

    private static string GetUserJsonPath(string username)
    {
        return Path.Combine(GetUserFolderPath(username), $"{username}.json");
    }

    public bool CreateUser(string username, bool isAdmin = false)
    {
        if (string.IsNullOrWhiteSpace(username))
            return false;

        // Sanitize username (remove invalid path characters)
        var sanitizedUsername = SanitizeUsername(username);
        if (string.IsNullOrWhiteSpace(sanitizedUsername))
            return false;

        // Check if user already exists
        if (UserExists(sanitizedUsername))
            return false;

        try
        {
            // Create user folder structure
            var userFolderPath = GetUserFolderPath(sanitizedUsername);
            Directory.CreateDirectory(userFolderPath);

            // Create Applications folder
            var applicationsPath = Path.Combine(userFolderPath, "Applications");
            Directory.CreateDirectory(applicationsPath);

            // Create Documents folder
            var documentsPath = Path.Combine(userFolderPath, "Documents");
            Directory.CreateDirectory(documentsPath);

            // Create user object
            var user = new User
            {
                Username = sanitizedUsername,
                CreatedDate = DateTime.Now,
                LastLoginDate = DateTime.Now,
                IsAdmin = isAdmin
            };

            // Save user JSON file
            SaveUser(user);

            // Add to in-memory list
            _users.Add(user);

            return true;
        }
        catch
        {
            return false;
        }
    }

    public bool DeleteUser(string username)
    {
        if (string.IsNullOrWhiteSpace(username))
            return false;

        var sanitizedUsername = SanitizeUsername(username);
        if (!UserExists(sanitizedUsername))
            return false;

        try
        {
            // Remove user folder and all contents
            var userFolderPath = GetUserFolderPath(sanitizedUsername);
            if (Directory.Exists(userFolderPath))
            {
                Directory.Delete(userFolderPath, recursive: true);
            }

            // Remove from in-memory list
            var user = _users.Find(u => u.Username.Equals(sanitizedUsername, StringComparison.OrdinalIgnoreCase));
            if (user != null)
            {
                _users.Remove(user);
            }

            // Clear current user if deleted
            if (_currentUser?.Username.Equals(sanitizedUsername, StringComparison.OrdinalIgnoreCase) == true)
            {
                _currentUser = null;
            }

            return true;
        }
        catch
        {
            return false;
        }
    }

    public bool UserExists(string username)
    {
        var sanitizedUsername = SanitizeUsername(username);
        var userFolderPath = GetUserFolderPath(sanitizedUsername);
        var userJsonPath = GetUserJsonPath(sanitizedUsername);

        return Directory.Exists(userFolderPath) && File.Exists(userJsonPath);
    }

    public User? GetUser(string username)
    {
        var sanitizedUsername = SanitizeUsername(username);
        return _users.Find(u => u.Username.Equals(sanitizedUsername, StringComparison.OrdinalIgnoreCase));
    }

    public bool Login(string username)
    {
        var user = GetUser(username);
        if (user == null)
            return false;

        _currentUser = user;
        _currentUser.LastLoginDate = DateTime.Now;
        SaveUser(_currentUser);

        return true;
    }
    
    public bool Login(string username, string password)
    {
        var user = GetUser(username);
        if (user == null)
            return false;

        if (!user.ValidatePassword(password))
            return false;

        _currentUser = user;
        _currentUser.LastLoginDate = DateTime.Now;
        SaveUser(_currentUser);

        return true;
    }

    public void Logout()
    {
        _currentUser = null;
    }

    public string GetUserApplicationsPath(string username)
    {
        return Path.Combine(GetUserFolderPath(SanitizeUsername(username)), "Applications");
    }

    public string GetUserDocumentsPath(string username)
    {
        return Path.Combine(GetUserFolderPath(SanitizeUsername(username)), "Documents");
    }

    public void SaveUser(User user)
    {
        var userJsonPath = GetUserJsonPath(user.Username);
        var options = new JsonSerializerOptions
        {
            WriteIndented = true
        };
        var json = JsonSerializer.Serialize(user, options);
        File.WriteAllText(userJsonPath, json);
    }

    private User? LoadUser(string username)
    {
        var userJsonPath = GetUserJsonPath(username);
        if (!File.Exists(userJsonPath))
            return null;

        try
        {
            var json = File.ReadAllText(userJsonPath);
            return JsonSerializer.Deserialize<User>(json);
        }
        catch
        {
            return null;
        }
    }

    private void LoadAllUsers()
    {
        _users.Clear();

        var usersRootPath = GetUsersRootPath();
        if (!Directory.Exists(usersRootPath))
        {
            Directory.CreateDirectory(usersRootPath);
            return;
        }

        // Get all user directories
        var userDirectories = Directory.GetDirectories(usersRootPath);
        foreach (var userDir in userDirectories)
        {
            var username = Path.GetFileName(userDir);
            var user = LoadUser(username);
            if (user != null)
            {
                _users.Add(user);
            }
        }
    }

    private static string SanitizeUsername(string username)
    {
        if (string.IsNullOrWhiteSpace(username))
            return string.Empty;

        // Remove invalid path characters
        var invalidChars = Path.GetInvalidFileNameChars();
        var sanitized = username.Trim();

        foreach (var c in invalidChars)
        {
            sanitized = sanitized.Replace(c.ToString(), string.Empty);
        }

        // Also remove some additional problematic characters
        sanitized = sanitized.Replace(".", string.Empty);
        sanitized = sanitized.Replace(" ", "_");

        return sanitized;
    }
}