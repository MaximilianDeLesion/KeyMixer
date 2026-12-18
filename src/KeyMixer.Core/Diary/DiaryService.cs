using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace KeyMixer.Core.Diary;

public sealed record DiaryEntry(
    DateTime Timestamp,
    string ProcessName,
    string WindowTitle,
    string Text);

public sealed class DiaryService
{
    private const int Pbkdf2Iterations = 100_000;
    private const int SaltSize = 16;
    private const int NonceSize = 12;
    private const int TagSize = 16;
    private const int KeySize = 32;
    private static readonly byte[] Magic = "KMDS1"u8.ToArray();
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    private readonly object _lock = new();
    private readonly string? _filePath;
    private List<DiaryEntry> _entries = [];
    private string? _password;
    private bool _locked;
    private bool _fileIsEncrypted;

    public DiaryService(string? filePath = null)
    {
        _filePath = filePath;
        LoadInitialState();
    }

    public bool IsLocked
    {
        get { lock (_lock) return _locked; }
    }

    public bool HasPassword
    {
        get { lock (_lock) return !string.IsNullOrEmpty(_password) || _fileIsEncrypted; }
    }

    public void Append(DiaryEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        lock (_lock)
        {
            if (_locked)
                throw new InvalidOperationException("Дневник заблокирован.");

            _entries.Add(entry);
            SaveLocked();
        }
    }

    public IReadOnlyList<DiaryEntry> Search(string? query = null, DateOnly? date = null, string? processName = null)
    {
        lock (_lock)
        {
            if (_locked)
                return [];

            IEnumerable<DiaryEntry> items = _entries;

            if (!string.IsNullOrWhiteSpace(query))
            {
                items = items.Where(e =>
                    e.Text.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                    e.WindowTitle.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                    e.ProcessName.Contains(query, StringComparison.OrdinalIgnoreCase));
            }

            if (date is not null)
            {
                items = items.Where(e => DateOnly.FromDateTime(e.Timestamp) == date.Value);
            }

            if (!string.IsNullOrWhiteSpace(processName))
            {
                items = items.Where(e => e.ProcessName.Equals(processName, StringComparison.OrdinalIgnoreCase));
            }

            return items.ToList();
        }
    }

    public string ExportAsText()
    {
        lock (_lock)
        {
            if (_locked)
                throw new InvalidOperationException("Дневник заблокирован.");

            var sb = new StringBuilder();
            foreach (var entry in _entries.OrderBy(e => e.Timestamp))
            {
                sb.AppendLine($"[{entry.Timestamp:yyyy-MM-dd HH:mm:ss}] {entry.ProcessName} — {entry.WindowTitle}");
                sb.AppendLine(entry.Text);
                sb.AppendLine();
            }

            return sb.ToString();
        }
    }

    public void Clear()
    {
        lock (_lock)
        {
            if (_locked)
                throw new InvalidOperationException("Дневник заблокирован.");

            _entries.Clear();
            SaveLocked();
        }
    }

    public void SetPassword(string? newPassword)
    {
        lock (_lock)
        {
            if (_locked)
                throw new InvalidOperationException("Дневник заблокирован.");

            _password = string.IsNullOrEmpty(newPassword) ? null : newPassword;
            _fileIsEncrypted = _password is not null;
            SaveLocked();
        }
    }

    public bool Unlock(string password)
    {
        if (string.IsNullOrEmpty(password))
            return false;

        lock (_lock)
        {
            if (!_locked)
                return true;

            if (_filePath is null || !File.Exists(_filePath))
            {
                if (_password == password)
                {
                    _locked = false;
                    return true;
                }
                return false;
            }

            try
            {
                var data = File.ReadAllBytes(_filePath);
                if (!IsEncryptedPayload(data))
                    return false;

                var json = Decrypt(data, password);
                _entries = JsonSerializer.Deserialize<List<DiaryEntry>>(json, JsonOptions) ?? [];
                _password = password;
                _fileIsEncrypted = true;
                _locked = false;
                return true;
            }
            catch (CryptographicException)
            {
                return false;
            }
        }
    }

    public void Lock()
    {
        lock (_lock)
        {
            if (!HasPassword)
                return;

            SaveLocked();
            _entries = [];
            _password = null;
            _locked = true;
        }
    }

    private void LoadInitialState()
    {
        if (_filePath is null || !File.Exists(_filePath))
            return;

        var data = File.ReadAllBytes(_filePath);
        if (IsEncryptedPayload(data))
        {
            _fileIsEncrypted = true;
            _locked = true;
            return;
        }

        var json = Encoding.UTF8.GetString(data);
        if (!string.IsNullOrWhiteSpace(json))
            _entries = JsonSerializer.Deserialize<List<DiaryEntry>>(json, JsonOptions) ?? [];
    }

    private void SaveLocked()
    {
        if (_filePath is null)
            return;

        var dir = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        var json = JsonSerializer.Serialize(_entries, JsonOptions);
        if (_password is not null)
        {
            File.WriteAllBytes(_filePath, Encrypt(json, _password));
        }
        else
        {
            File.WriteAllText(_filePath, json, Encoding.UTF8);
        }
    }

    private static bool IsEncryptedPayload(byte[] data) =>
        data.Length >= Magic.Length + SaltSize + NonceSize + TagSize &&
        data.AsSpan(0, Magic.Length).SequenceEqual(Magic);

    private static byte[] Encrypt(string plainText, string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var nonce = RandomNumberGenerator.GetBytes(NonceSize);
        var key = DeriveKey(password, salt);
        var plainBytes = Encoding.UTF8.GetBytes(plainText);
        var cipherBytes = new byte[plainBytes.Length];
        var tag = new byte[TagSize];

        using var aes = new AesGcm(key, TagSize);
        aes.Encrypt(nonce, plainBytes, cipherBytes, tag);

        var result = new byte[Magic.Length + SaltSize + NonceSize + TagSize + cipherBytes.Length];
        var offset = 0;
        Magic.CopyTo(result, offset); offset += Magic.Length;
        salt.CopyTo(result, offset); offset += SaltSize;
        nonce.CopyTo(result, offset); offset += NonceSize;
        tag.CopyTo(result, offset); offset += TagSize;
        cipherBytes.CopyTo(result, offset);
        return result;
    }

    private static string Decrypt(byte[] payload, string password)
    {
        var offset = Magic.Length;
        var salt = payload.AsSpan(offset, SaltSize).ToArray(); offset += SaltSize;
        var nonce = payload.AsSpan(offset, NonceSize).ToArray(); offset += NonceSize;
        var tag = payload.AsSpan(offset, TagSize).ToArray(); offset += TagSize;
        var cipherBytes = payload.AsSpan(offset).ToArray();

        var key = DeriveKey(password, salt);
        var plainBytes = new byte[cipherBytes.Length];

        using var aes = new AesGcm(key, TagSize);
        aes.Decrypt(nonce, cipherBytes, tag, plainBytes);
        return Encoding.UTF8.GetString(plainBytes);
    }

    private static byte[] DeriveKey(string password, byte[] salt) =>
        Rfc2898DeriveBytes.Pbkdf2(password, salt, Pbkdf2Iterations, HashAlgorithmName.SHA256, KeySize);
}
