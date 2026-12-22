namespace ConsoleApp1.Tests;

public sealed class ConsoleApplicationTests : IDisposable
{
    private readonly string _root;
    private readonly LevelManager _manager;

    public ConsoleApplicationTests()
    {
        _root = Path.Combine(Path.GetTempPath(), "ConsoleApp1.Tests", Guid.NewGuid().ToString("N"));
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
    public void Run_MainMenuDisplaysThreeNumberedItems()
    {
        var output = Run("");

        for (var i = 0; i < GameMenu.Items.Count; i++)
        {
            Assert.Contains($"{i + 1}. {GameMenu.Items[i]}", output);
        }
    }

    [Fact]
    public void Run_AddLevelPromptsDimensionsAndNameAndCreatesTxt()
    {
        var output = Run(
            "1",
            "5",
            "7",
            "Старт",
            "");

        Assert.True(File.Exists(Path.Combine(_root, "levels", "Старт.txt")));
        Assert.Equal(5, File.ReadAllLines(Path.Combine(_root, "levels", "Старт.txt")).Length);
        Assert.Contains("Высота поля:", output);
        Assert.Contains("Ширина поля:", output);
        Assert.Contains("Название уровня:", output);
        Assert.Contains("Уровень «Старт» создан.", output);
    }

    [Fact]
    public void Run_DeleteLevelRemovesSelectedLevel()
    {
        _manager.AddLevel("Альфа", height: 4, width: 4);
        _manager.AddLevel("Бета", height: 4, width: 4);

        var output = Run(
            "2",
            "1",
            "");

        Assert.False(File.Exists(Path.Combine(_root, "levels", "Альфа.txt")));
        Assert.True(File.Exists(Path.Combine(_root, "levels", "Бета.txt")));
        Assert.Contains("1. Альфа", output);
        Assert.Contains("2. Бета", output);
        Assert.Contains("Уровень «Альфа» удалён.", output);
    }

    [Fact]
    public void Run_DeleteWithEmptyStorageReportsThatThereIsNothingToDelete()
    {
        var output = Run(
            "2",
            "");

        Assert.Contains("Уровней пока нет", output);
    }

    [Fact]
    public void Run_EditYesContinuesWithAnotherCellAndNoReturnsToMainMenu()
    {
        var path = WriteLevel(
            "####",
            "#@.#",
            "#$.#",
            "####");

        var output = Run(
            "3",
            "1",
            "2", "1",
            "1", "1",
            "да",
            "1", "2",
            "3", "1",
            "нет",
            "");

        Assert.Equal(
            new[]
            {
                "####",
                "#@##",
                "##.#",
                "####"
            },
            File.ReadAllLines(path));
        Assert.Equal(1, CountOccurrences(output, "Выберите уровень для изменения:"));
        Assert.Equal(2, CountOccurrences(output, "Продолжить? (да/нет):"));
        Assert.Equal(2, CountOccurrences(output, "Редактор уровней"));
    }

    [Fact]
    public void Run_EditRemoveDeletesObjectAndOffersToContinue()
    {
        var path = WriteLevel(
            "####",
            "#@.#",
            "#$.#",
            "####");

        var output = Run(
            "3",
            "1",
            "1", "2",
            "2",
            "нет",
            "");

        Assert.Equal(
            new[]
            {
                "####",
                "#@.#",
                "#..#",
                "####"
            },
            File.ReadAllLines(path));
        Assert.Contains("Продолжить? (да/нет):", output);
    }

    [Fact]
    public void Run_EditRejectsAddingToOccupiedCellAndLetsUserChooseAnotherAction()
    {
        var path = WriteLevel(
            "####",
            "#@.#",
            "#$.#",
            "####");

        var output = Run(
            "3",
            "1",
            "1", "2",
            "1",
            "2",
            "нет",
            "");

        Assert.Equal(
            new[]
            {
                "####",
                "#@.#",
                "#..#",
                "####"
            },
            File.ReadAllLines(path));
        Assert.Contains("Клетка уже занята", output);
    }

    [Fact]
    public void Run_ContinueRejectsUnknownAnswerAndAcceptsYesInAnyCase()
    {
        var path = WriteLevel(
            "####",
            "#@.#",
            "#$.#",
            "####");

        var output = Run(
            "3",
            "1",
            "1", "2",
            "2",
            "не знаю",
            "ДА",
            "1", "1",
            "2",
            "нет",
            "");

        Assert.Equal(
            new[]
            {
                "####",
                "#..#",
                "#..#",
                "####"
            },
            File.ReadAllLines(path));
        Assert.Contains("Ответьте «да» или «нет».", output);
    }

    [Fact]
    public void Run_AddRejectsInvalidInputAndCreatesLevelAfterCorrections()
    {
        var output = Run(
            "1",
            "abc",
            "3",
            "4",
            "101",
            "4",
            " ",
            "Плохо/имя",
            "Новый",
            "");

        var rows = File.ReadAllLines(Path.Combine(_root, "levels", "Новый.txt"));
        Assert.Equal(4, rows.Length);
        Assert.All(rows, row => Assert.Equal(4, row.Length));
        Assert.Contains("Введите целое число.", output);
        Assert.Contains("Высота поля должна быть от 4 до 100.", output);
        Assert.Contains("Ширина поля должна быть от 4 до 100.", output);
        Assert.Contains("Значение не может быть пустым.", output);
        Assert.Contains("Ошибка:", output);
        Assert.Contains("Уровень «Новый» создан.", output);
    }

    [Fact]
    public void Run_AddDuplicateAsksOnlyForAnotherNameAndKeepsExistingLevel()
    {
        _manager.AddLevel("Старт", height: 5, width: 7);

        var output = Run(
            "1",
            "4",
            "4",
            "Старт",
            "Новый",
            "");

        var existing = _manager.LoadLevel("Старт");
        Assert.Equal(5, existing.Height);
        Assert.Equal(7, existing.Width);
        Assert.True(File.Exists(Path.Combine(_root, "levels", "Новый.txt")));
        Assert.Equal(1, CountOccurrences(output, "Высота поля:"));
        Assert.Contains("Ошибка: Уровень «Старт» уже существует.", output);
        Assert.Contains("Уровень «Новый» создан.", output);
    }

    [Fact]
    public void Run_EditRejectsBadCoordinatesAndObjectNumberThenAppliesChange()
    {
        var path = WriteLevel(
            "####",
            "#@.#",
            "#$.#",
            "####");

        var output = Run(
            "3",
            "1",
            "4",
            "-1",
            "2",
            "abc",
            "4",
            "1",
            "1",
            "9",
            "2",
            "нет",
            "");

        Assert.Equal(
            new[]
            {
                "####",
                "#@$#",
                "#$.#",
                "####"
            },
            File.ReadAllLines(path));
        Assert.Contains("Координата X должна быть от 0 до 3.", output);
        Assert.Contains("Введите целое число.", output);
        Assert.Contains("Координата Y должна быть от 0 до 3.", output);
        Assert.Contains("Введите число от 1 до 3.", output);
    }

    [Fact]
    public void Run_EditRejectsWrongActionsForEmptyCellThenAddsObject()
    {
        var path = WriteLevel(
            "####",
            "#@.#",
            "#$.#",
            "####");

        var output = Run(
            "3",
            "1",
            "2", "1",
            "2",
            "3",
            "4",
            "1",
            "1",
            "нет",
            "");

        Assert.Equal(
            new[]
            {
                "####",
                "#@##",
                "#$.#",
                "####"
            },
            File.ReadAllLines(path));
        Assert.Contains("Клетка уже пуста.", output);
        Assert.Contains("Клетка пуста. Для добавления выберите «Добавить».", output);
        Assert.Contains("Нет такого действия.", output);
    }

    [Fact]
    public void Run_EditRejectsReplacingObjectWithTheSameType()
    {
        var path = WriteLevel(
            "####",
            "#@.#",
            "#$.#",
            "####");

        var output = Run(
            "3",
            "1",
            "1", "2",
            "3",
            "2",
            "1",
            "нет",
            "");

        Assert.Equal(
            new[]
            {
                "####",
                "#@.#",
                "##.#",
                "####"
            },
            File.ReadAllLines(path));
        Assert.Contains("В клетке уже находится этот объект. Выберите другой.", output);
    }

    [Fact]
    public void Run_EditWithMalformedLevelReportsErrorAndReturnsToMenu()
    {
        var path = WriteLevel(
            "###",
            "#?#",
            "###");

        var output = Run(
            "3",
            "1",
            "");

        Assert.Equal(
            new[]
            {
                "###",
                "#?#",
                "###"
            },
            File.ReadAllLines(path));
        Assert.Contains("Ошибка:", output);
        Assert.Equal(2, CountOccurrences(output, "Редактор уровней"));
    }

    [Fact]
    public void Run_EditWithEmptyStorageReportsThatThereIsNothingToEdit()
    {
        var output = Run(
            "3",
            "");

        Assert.Contains("Уровней пока нет — изменять нечего.", output);
    }

    private string Run(params string[] inputLines)
    {
        var input = new StringReader(string.Join('\n', inputLines) + "\n");
        var output = new StringWriter();

        new ConsoleApplication(input, output, _root).Run();

        return output.ToString();
    }

    private string WriteLevel(params string[] rows)
    {
        var levelsDirectory = Path.Combine(_root, "levels");
        Directory.CreateDirectory(levelsDirectory);
        var path = Path.Combine(levelsDirectory, "Комната.txt");
        File.WriteAllLines(path, rows);
        return path;
    }

    private static int CountOccurrences(string text, string value)
    {
        return text.Split(value).Length - 1;
    }
}
