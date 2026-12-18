using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;

namespace EmailMarketing.Web.Security;

public sealed class WebUserStore
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true
    };

    private static readonly Regex UserNamePattern = new(
        "^[a-zA-Z0-9._-]{3,50}$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private readonly string _filePath;
    private readonly string? _initialAdminPassword;
    private readonly PasswordHasher<WebUser> _passwordHasher = new();
    private readonly SemaphoreSlim _gate = new(1, 1);

    public WebUserStore(string filePath, string? initialAdminPassword = null)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException("A user file path is required.", nameof(filePath));
        }

        _filePath = Path.GetFullPath(filePath);
        _initialAdminPassword = string.IsNullOrWhiteSpace(initialAdminPassword)
            ? null
            : initialAdminPassword;
    }

    public string FilePath => _filePath;

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            var file = await LoadCoreAsync(cancellationToken);
            await SaveCoreAsync(file, cancellationToken);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<List<WebUser>> ListAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            var file = await LoadCoreAsync(cancellationToken);
            return file.Users
                .OrderBy(user => user.UserName, StringComparer.OrdinalIgnoreCase)
                .Select(Clone)
                .ToList();
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task<WebUser?> FindAsync(string? userName, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(userName))
        {
            return null;
        }

        await _gate.WaitAsync(cancellationToken);
        try
        {
            var file = await LoadCoreAsync(cancellationToken);
            var user = file.Users.FirstOrDefault(item =>
                string.Equals(item.UserName, userName, StringComparison.OrdinalIgnoreCase));
            return user is null ? null : Clone(user);
        }
        finally
        {
            _gate.Release();
        }
    }

    public bool VerifyPassword(WebUser user, string password) =>
        _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, password) !=
        PasswordVerificationResult.Failed;

    public async Task<WebUser> CreateAsync(
        string userName,
        string displayName,
        string password,
        IReadOnlyCollection<string> roles,
        CancellationToken cancellationToken = default)
    {
        ValidateUserName(userName);
        ValidatePassword(password);
        var normalizedRoles = ValidateRoles(roles);

        await _gate.WaitAsync(cancellationToken);
        try
        {
            var file = await LoadCoreAsync(cancellationToken);
            if (file.Users.Any(item =>
                    string.Equals(item.UserName, userName, StringComparison.OrdinalIgnoreCase)))
            {
                throw new InvalidOperationException($"Пользователь «{userName}» уже существует.");
            }

            var user = new WebUser
            {
                UserName = userName.Trim(),
                DisplayName = string.IsNullOrWhiteSpace(displayName) ? userName.Trim() : displayName.Trim(),
                Roles = normalizedRoles
            };
            user.PasswordHash = _passwordHasher.HashPassword(user, password);

            file.Users.Add(user);
            await SaveCoreAsync(file, cancellationToken);
            return Clone(user);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task UpdateAsync(
        string userName,
        string displayName,
        IReadOnlyCollection<string> roles,
        string? newPassword,
        CancellationToken cancellationToken = default)
    {
        var normalizedRoles = ValidateRoles(roles);
        if (!string.IsNullOrEmpty(newPassword))
        {
            ValidatePassword(newPassword);
        }

        await _gate.WaitAsync(cancellationToken);
        try
        {
            var file = await LoadCoreAsync(cancellationToken);
            var user = file.Users.FirstOrDefault(item =>
                string.Equals(item.UserName, userName, StringComparison.OrdinalIgnoreCase))
                ?? throw new InvalidOperationException($"Пользователь «{userName}» не найден.");

            user.DisplayName = string.IsNullOrWhiteSpace(displayName)
                ? user.UserName
                : displayName.Trim();
            user.Roles = normalizedRoles;
            if (!string.IsNullOrEmpty(newPassword))
            {
                user.PasswordHash = _passwordHasher.HashPassword(user, newPassword);
            }

            await SaveCoreAsync(file, cancellationToken);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task DeleteAsync(string userName, CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            var file = await LoadCoreAsync(cancellationToken);
            var user = file.Users.FirstOrDefault(item =>
                string.Equals(item.UserName, userName, StringComparison.OrdinalIgnoreCase));
            if (user is null)
            {
                return;
            }

            file.Users.Remove(user);
            await SaveCoreAsync(file, cancellationToken);
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task<UserFile> LoadCoreAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(_filePath))
        {
            var seeded = CreateSeedFile();
            await SaveCoreAsync(seeded, cancellationToken);
            return seeded;
        }

        await using var stream = File.OpenRead(_filePath);
        var file = await JsonSerializer.DeserializeAsync<UserFile>(stream, JsonOptions, cancellationToken);
        if (file is null || file.Users.Count == 0)
        {
            file = CreateSeedFile();
            await SaveCoreAsync(file, cancellationToken);
        }

        return file;
    }

    private async Task SaveCoreAsync(UserFile file, CancellationToken cancellationToken)
    {
        var directory = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var temporaryPath = _filePath + ".tmp";
        await using (var stream = File.Create(temporaryPath))
        {
            await JsonSerializer.SerializeAsync(stream, file, JsonOptions, cancellationToken);
        }

        File.Move(temporaryPath, _filePath, overwrite: true);
    }

    private UserFile CreateSeedFile()
    {
        if (_initialAdminPassword is not null)
        {
            ValidatePassword(_initialAdminPassword);
            return new UserFile
            {
                Users =
                [
                    CreateSeedUser("admin", "Администратор системы", _initialAdminPassword, AppRoles.Admin)
                ]
            };
        }

        var users = new[]
        {
            CreateSeedUser("admin", "Администратор системы", "Admin123!", AppRoles.Admin),
            CreateSeedUser("manager", "Менеджер рассылок", "Manager123!", AppRoles.Marketer),
            CreateSeedUser("viewer", "Наблюдатель (чтение)", "Viewer123!", AppRoles.Viewer)
        };

        return new UserFile { Users = users.ToList() };
    }

    private WebUser CreateSeedUser(
        string userName,
        string displayName,
        string password,
        string role)
    {
        var user = new WebUser
        {
            UserName = userName,
            DisplayName = displayName,
            Roles = [role]
        };
        user.PasswordHash = _passwordHasher.HashPassword(user, password);
        return user;
    }

    private static List<string> ValidateRoles(IReadOnlyCollection<string> roles)
    {
        var normalized = roles
            .Where(role => !string.IsNullOrWhiteSpace(role))
            .Distinct(StringComparer.Ordinal)
            .ToList();

        if (normalized.Count == 0)
        {
            throw new InvalidOperationException("Выберите хотя бы одну роль.");
        }

        if (normalized.Any(role => !AppRoles.All.Contains(role)))
        {
            throw new InvalidOperationException("Указана неизвестная роль.");
        }

        return normalized;
    }

    private static void ValidateUserName(string userName)
    {
        if (string.IsNullOrWhiteSpace(userName) || !UserNamePattern.IsMatch(userName.Trim()))
        {
            throw new InvalidOperationException(
                "Логин должен содержать 3–50 символов: латинские буквы, цифры, точку, дефис или подчёркивание.");
        }
    }

    private static void ValidatePassword(string password)
    {
        if (string.IsNullOrEmpty(password) || password.Length < 8)
        {
            throw new InvalidOperationException("Пароль должен быть не короче 8 символов.");
        }
    }

    private static WebUser Clone(WebUser user) => new()
    {
        UserName = user.UserName,
        DisplayName = user.DisplayName,
        PasswordHash = user.PasswordHash,
        Roles = user.Roles.ToList()
    };

    private sealed class UserFile
    {
        public List<WebUser> Users { get; set; } = [];
    }
}
