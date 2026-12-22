using System.Text;

namespace ConsoleApp1;

public sealed class LevelManager
{
    public const int MinimumFieldSize = 4;
    public const int MaximumFieldSize = 100;

    private const int MaximumNameLength = 50;

    private static readonly UTF8Encoding Utf8WithoutBom = new(encoderShouldEmitUTF8Identifier: false);
    private static readonly HashSet<string> ReservedDeviceNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "CON", "PRN", "AUX", "NUL",
        "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
        "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9"
    };

    private readonly string _levelsDirectory;

    public LevelManager(string gameDirectory)
    {
        if (string.IsNullOrWhiteSpace(gameDirectory))
        {
            throw new ArgumentException("Папка игры не может быть пустой.", nameof(gameDirectory));
        }

        var rootDirectory = Path.GetFullPath(gameDirectory);
        _levelsDirectory = Path.Combine(rootDirectory, "levels");
    }

    public IReadOnlyList<string> ListLevels()
    {
        if (!Directory.Exists(_levelsDirectory))
        {
            return Array.Empty<string>();
        }

        return Directory
            .EnumerateFiles(_levelsDirectory, "*.txt", SearchOption.TopDirectoryOnly)
            .Select(Path.GetFileNameWithoutExtension)
            .Where(name => !string.IsNullOrEmpty(name))
            .OrderBy(name => name, StringComparer.CurrentCultureIgnoreCase)
            .ToArray()!;
    }

    public void AddLevel(string name, int height, int width)
    {
        name = ValidateName(name);
        ValidateFieldSize(height, nameof(height), "Высота");
        ValidateFieldSize(width, nameof(width), "Ширина");

        var path = GetLevelPath(name);
        if (File.Exists(path))
        {
            throw new InvalidOperationException($"Уровень «{name}» уже существует.");
        }

        Directory.CreateDirectory(_levelsDirectory);
        WriteLevel(path, Level.CreateNew(name, height, width), overwrite: false);
    }

    public void DeleteLevel(string name)
    {
        name = ValidateName(name);
        var path = GetLevelPath(name);

        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"Уровень «{name}» не найден.", path);
        }

        File.Delete(path);
    }

    public Level LoadLevel(string name)
    {
        name = ValidateName(name);
        var path = GetLevelPath(name);

        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"Уровень «{name}» не найден.", path);
        }

        return Level.FromLines(name, File.ReadAllLines(path));
    }

    public void ChangeCell(string name, int x, int y, LevelObject value)
    {
        if (!Enum.IsDefined(value))
        {
            throw new ArgumentOutOfRangeException(nameof(value), value, "Неизвестный объект уровня.");
        }

        var level = LoadLevel(name);
        level.SetCell(x, y, value);
        WriteLevel(GetLevelPath(name), level, overwrite: true);
    }

    private static void ValidateFieldSize(int value, string parameterName, string title)
    {
        if (value < MinimumFieldSize || value > MaximumFieldSize)
        {
            throw new ArgumentOutOfRangeException(
                parameterName,
                value,
                $"{title} поля должна быть от {MinimumFieldSize} до {MaximumFieldSize}.");
        }
    }

    private static string ValidateName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Название уровня не может быть пустым.", nameof(name));
        }

        name = name.Trim();

        if (name.Length > MaximumNameLength)
        {
            throw new ArgumentException(
                $"Название уровня не должно быть длиннее {MaximumNameLength} символов.",
                nameof(name));
        }

        if (name is "." or ".." ||
            name.EndsWith('.') ||
            name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
            Path.GetFileName(name) != name)
        {
            throw new ArgumentException(
                "Название уровня содержит недопустимые для имени файла символы.",
                nameof(name));
        }

        var baseName = name.Split('.')[0].TrimEnd();
        if (ReservedDeviceNames.Contains(baseName))
        {
            throw new ArgumentException("Это название зарезервировано Windows.", nameof(name));
        }

        return name;
    }

    private string GetLevelPath(string name)
    {
        return Path.Combine(_levelsDirectory, name + ".txt");
    }

    private static void WriteLevel(string path, Level level, bool overwrite)
    {
        var temporaryPath = path + "." + Guid.NewGuid().ToString("N") + ".tmp";

        try
        {
            File.WriteAllLines(temporaryPath, level.ToLines(), Utf8WithoutBom);
            File.Move(temporaryPath, path, overwrite);
        }
        catch (IOException) when (!overwrite && File.Exists(path))
        {
            throw new InvalidOperationException(
                $"Уровень «{level.Name}» уже существует.",
                new IOException($"Файл «{path}» уже существует."));
        }
        finally
        {
            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }
        }
    }
}
