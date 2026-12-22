namespace ConsoleApp1.Tests;

// Формат txt: одна клетка — один символ: # стена, $ ящик, @ игрок, . пусто.
// Координаты: x — столбец, y — строка; отсчёт с нуля.
public sealed class LevelManagerTests : IDisposable
{
    private const string LevelName = "Комната";

    private readonly string _root;
    private readonly string _levelsDirectory;
    private readonly LevelManager _manager;

    public LevelManagerTests()
    {
        _root = Path.Combine(Path.GetTempPath(), "ConsoleApp1.Tests", Guid.NewGuid().ToString("N"));
        _levelsDirectory = Path.Combine(_root, "levels");
        _manager = new LevelManager(_root);
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    [Fact]
    public void AddLevel_CreatesTxtFileInLevelsSubdirectory()
    {
        _manager.AddLevel("Старт", height: 5, width: 7);

        Assert.True(File.Exists(LevelPath("Старт")));
    }

    [Fact]
    public void AddLevel_CreatesFieldWithRequestedSizeAndAllObjectTypes()
    {
        _manager.AddLevel("Старт", height: 5, width: 7);

        var rows = File.ReadAllLines(LevelPath("Старт"));
        var map = string.Concat(rows);

        Assert.Equal(5, rows.Length);
        Assert.All(rows, row => Assert.Equal(7, row.Length));
        Assert.Contains('@', map);
        Assert.Contains('$', map);
        Assert.Contains('#', map);
    }

    [Fact]
    public void AddLevel_MakesLevelAvailableInList()
    {
        _manager.AddLevel("Старт", height: 5, width: 7);

        Assert.Equal(new[] { "Старт" }, _manager.ListLevels());
    }

    [Fact]
    public void DeleteLevel_RemovesOnlySelectedLevel()
    {
        _manager.AddLevel("Первый", height: 5, width: 7);
        _manager.AddLevel("Второй", height: 5, width: 7);

        _manager.DeleteLevel("Первый");

        Assert.False(File.Exists(LevelPath("Первый")));
        Assert.True(File.Exists(LevelPath("Второй")));
        Assert.Equal(new[] { "Второй" }, _manager.ListLevels());
    }

    [Fact]
    public void LoadLevel_ReadsSizeAndObjects()
    {
        WriteLevel(
            "####",
            "#@.#",
            "#$.#",
            "####");

        var level = _manager.LoadLevel(LevelName);

        Assert.Equal(LevelName, level.Name);
        Assert.Equal(4, level.Height);
        Assert.Equal(4, level.Width);
        Assert.Equal(LevelObject.Wall, level.GetCell(0, 0));
        Assert.Equal(LevelObject.Player, level.GetCell(1, 1));
        Assert.Equal(LevelObject.Box, level.GetCell(1, 2));
        Assert.Equal(LevelObject.Empty, level.GetCell(2, 1));
    }

    [Fact]
    public void ChangeCell_AddsObjectInEmptyCell()
    {
        var path = WriteLevel(
            "####",
            "#@.#",
            "#$.#",
            "####");

        _manager.ChangeCell(LevelName, x: 2, y: 1, LevelObject.Wall);

        Assert.Equal(
            new[]
            {
                "####",
                "#@##",
                "#$.#",
                "####"
            },
            File.ReadAllLines(path));
    }

    [Fact]
    public void ChangeCell_RemovesObjectFromCell()
    {
        var path = WriteLevel(
            "####",
            "#@.#",
            "#$.#",
            "####");

        _manager.ChangeCell(LevelName, x: 1, y: 2, LevelObject.Empty);

        Assert.Equal(
            new[]
            {
                "####",
                "#@.#",
                "#..#",
                "####"
            },
            File.ReadAllLines(path));
    }

    [Fact]
    public void ChangeCell_ReplacesObjectInOccupiedCell()
    {
        var path = WriteLevel(
            "####",
            "#@.#",
            "#$.#",
            "####");

        _manager.ChangeCell(LevelName, x: 1, y: 2, LevelObject.Wall);

        Assert.Equal(
            new[]
            {
                "####",
                "#@.#",
                "##.#",
                "####"
            },
            File.ReadAllLines(path));
    }

    [Fact]
    public void AddLevel_RejectsNameWithPathSeparatorAndDoesNotWriteOutsideLevels()
    {
        Assert.Throws<ArgumentException>(
            () => _manager.AddLevel("../ВнеХранилища", height: 4, width: 4));

        Assert.False(File.Exists(Path.Combine(_root, "ВнеХранилища.txt")));
        Assert.Empty(_manager.ListLevels());
    }

    [Fact]
    public void AddLevel_DoesNotOverwriteExistingLevel()
    {
        _manager.AddLevel("Старт", height: 5, width: 7);

        Assert.Throws<InvalidOperationException>(
            () => _manager.AddLevel("Старт", height: 4, width: 4));

        var level = _manager.LoadLevel("Старт");
        Assert.Equal(5, level.Height);
        Assert.Equal(7, level.Width);
    }

    [Fact]
    public void AddLevel_RejectsFieldSizesOutsideAllowedRange()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => _manager.AddLevel("Старт", height: 3, width: 4));
        Assert.Throws<ArgumentOutOfRangeException>(
            () => _manager.AddLevel("Старт", height: 4, width: 101));

        Assert.Empty(_manager.ListLevels());
    }

    [Fact]
    public void ChangeCell_WithOutOfRangeCoordinateThrowsAndLeavesFileUnchanged()
    {
        var original = new[]
        {
            "####",
            "#@.#",
            "#$.#",
            "####"
        };
        var path = WriteLevel(original);

        Assert.Throws<ArgumentOutOfRangeException>(
            () => _manager.ChangeCell(LevelName, x: 4, y: 1, LevelObject.Wall));

        Assert.Equal(original, File.ReadAllLines(path));
    }

    [Fact]
    public void LoadLevel_RejectsNonRectangularMatrix()
    {
        WriteLevel(
            "###",
            "#@",
            "###");

        Assert.Throws<InvalidDataException>(() => _manager.LoadLevel(LevelName));
    }

    private string LevelPath(string name) => Path.Combine(_levelsDirectory, $"{name}.txt");

    private string WriteLevel(params string[] rows)
    {
        Directory.CreateDirectory(_levelsDirectory);
        var path = LevelPath(LevelName);
        File.WriteAllLines(path, rows);
        return path;
    }
}
