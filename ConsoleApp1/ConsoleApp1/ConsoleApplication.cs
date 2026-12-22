namespace ConsoleApp1;

public sealed class ConsoleApplication
{
    private readonly TextReader _input;
    private readonly TextWriter _output;
    private readonly LevelManager _levels;

    public ConsoleApplication(TextReader input, TextWriter output, string gameDirectory)
    {
        _input = input ?? throw new ArgumentNullException(nameof(input));
        _output = output ?? throw new ArgumentNullException(nameof(output));
        _levels = new LevelManager(gameDirectory);
    }

    public void Run()
    {
        try
        {
            RunMainMenu();
        }
        catch (EndOfInputException)
        {
            _output.WriteLine();
        }
    }

    private void RunMainMenu()
    {
        while (true)
        {
            ShowMainMenu();
            var choice = ReadLine("Выберите пункт: ");

            if (choice.Length == 0)
            {
                return;
            }

            switch (choice)
            {
                case "1":
                    AddLevel();
                    break;
                case "2":
                    DeleteLevel();
                    break;
                case "3":
                    EditLevel();
                    break;
                default:
                    _output.WriteLine("Нет такого пункта меню. Введите 1, 2 или 3.");
                    break;
            }
        }
    }

    private void ShowMainMenu()
    {
        _output.WriteLine();
        _output.WriteLine("Редактор уровней");

        for (var i = 0; i < GameMenu.Items.Count; i++)
        {
            _output.WriteLine($"{i + 1}. {GameMenu.Items[i]}");
        }

        _output.WriteLine("Для выхода нажмите Enter без ввода номера.");
    }

    private void AddLevel()
    {
        var height = ReadFieldSize("Высота поля: ", "Высота");
        var width = ReadFieldSize("Ширина поля: ", "Ширина");

        while (true)
        {
            var name = ReadRequired("Название уровня: ");

            try
            {
                _levels.AddLevel(name, height, width);
                _output.WriteLine($"Уровень «{name}» создан.");
                return;
            }
            catch (Exception exception) when (
                exception is ArgumentException or
                InvalidOperationException or
                IOException or
                UnauthorizedAccessException)
            {
                _output.WriteLine($"Ошибка: {exception.Message}");
            }
        }
    }

    private void DeleteLevel()
    {
        var levels = _levels.ListLevels();

        if (levels.Count == 0)
        {
            _output.WriteLine("Уровней пока нет — удалять нечего.");
            return;
        }

        var name = SelectLevel("Выберите уровень для удаления:", levels);
        if (name is null)
        {
            return;
        }

        try
        {
            _levels.DeleteLevel(name);
            _output.WriteLine($"Уровень «{name}» удалён.");
        }
        catch (Exception exception) when (
            exception is ArgumentException or
            IOException or
            UnauthorizedAccessException)
        {
            _output.WriteLine($"Ошибка: {exception.Message}");
        }
    }

    private string? SelectLevel(string title, IReadOnlyList<string> levels)
    {
        _output.WriteLine(title);

        for (var i = 0; i < levels.Count; i++)
        {
            _output.WriteLine($"{i + 1}. {levels[i]}");
        }

        while (true)
        {
            var text = ReadLine("Номер уровня (0 — отмена): ");
            if (text.Length == 0 || text == "0")
            {
                return null;
            }

            if (int.TryParse(text, out var number) && number >= 1 && number <= levels.Count)
            {
                return levels[number - 1];
            }

            _output.WriteLine($"Введите число от 1 до {levels.Count} или 0 для отмены.");
        }
    }

    private void EditLevel()
    {
        var levels = _levels.ListLevels();

        if (levels.Count == 0)
        {
            _output.WriteLine("Уровней пока нет — изменять нечего.");
            return;
        }

        var name = SelectLevel("Выберите уровень для изменения:", levels);
        if (name is null)
        {
            return;
        }

        try
        {
            EditLevelCells(_levels.LoadLevel(name));
        }
        catch (Exception exception) when (
            exception is ArgumentException or
            IOException or
            InvalidDataException or
            UnauthorizedAccessException)
        {
            _output.WriteLine($"Ошибка: {exception.Message}");
        }
    }

    private void EditLevelCells(Level level)
    {
        while (true)
        {
            ShowLevel(level);

            var x = ReadCoordinate("X (столбец): ", "Координата X", level.Width);
            var y = ReadCoordinate("Y (строка): ", "Координата Y", level.Height);
            var newValue = ReadCellChange(level, x, y);

            try
            {
                _levels.ChangeCell(level.Name, x, y, newValue);
                level.SetCell(x, y, newValue);
            }
            catch (Exception exception) when (
                exception is ArgumentException or
                IOException or
                InvalidDataException or
                UnauthorizedAccessException)
            {
                _output.WriteLine($"Ошибка: {exception.Message}");
                return;
            }

            _output.WriteLine($"Клетка (x={x}, y={y}) изменена.");

            if (!AskContinue())
            {
                return;
            }
        }
    }

    private void ShowLevel(Level level)
    {
        _output.WriteLine();
        _output.WriteLine($"Уровень «{level.Name}» (X — столбец, Y — строка):");
        _output.Write("     ");

        for (var x = 0; x < level.Width; x++)
        {
            _output.Write($"{x,3}");
        }

        _output.WriteLine();

        for (var y = 0; y < level.Height; y++)
        {
            _output.Write($"{y,3}  ");

            for (var x = 0; x < level.Width; x++)
            {
                _output.Write($"  {Level.ToSymbol(level.GetCell(x, y))}");
            }

            _output.WriteLine();
        }

        _output.WriteLine("Обозначения: # — стена, $ — ящик, @ — игрок, . — пусто.");
    }

    private int ReadCoordinate(string prompt, string title, int size)
    {
        while (true)
        {
            var text = ReadRequired(prompt);

            if (!int.TryParse(text, out var value))
            {
                _output.WriteLine("Введите целое число.");
                continue;
            }

            if (value < 0 || value >= size)
            {
                _output.WriteLine($"{title} должна быть от 0 до {size - 1}.");
                continue;
            }

            return value;
        }
    }

    private LevelObject ReadCellChange(Level level, int x, int y)
    {
        while (true)
        {
            _output.WriteLine("Что сделать с клеткой?");
            _output.WriteLine("1. Добавить объект");
            _output.WriteLine("2. Удалить объект");
            _output.WriteLine("3. Изменить объект");

            var action = ReadLine("Действие: ");
            var current = level.GetCell(x, y);

            switch (action)
            {
                case "1":
                    if (current != LevelObject.Empty)
                    {
                        _output.WriteLine(
                            "Клетка уже занята. Для замены выберите «Изменить», для удаления — «Удалить».");
                        continue;
                    }

                    return ReadNewObject("Какой объект добавить?", current: null);
                case "2":
                    if (current == LevelObject.Empty)
                    {
                        _output.WriteLine("Клетка уже пуста.");
                        continue;
                    }

                    return LevelObject.Empty;
                case "3":
                    if (current == LevelObject.Empty)
                    {
                        _output.WriteLine("Клетка пуста. Для добавления выберите «Добавить».");
                        continue;
                    }

                    return ReadNewObject("На какой объект заменить?", current);
                default:
                    _output.WriteLine("Нет такого действия. Введите 1, 2 или 3.");
                    continue;
            }
        }
    }

    private LevelObject ReadNewObject(string prompt, LevelObject? current)
    {
        _output.WriteLine(prompt);
        _output.WriteLine("1 — стена (#)");
        _output.WriteLine("2 — ящик ($)");
        _output.WriteLine("3 — игрок (@)");

        while (true)
        {
            var text = ReadRequired("Объект: ");
            if (!int.TryParse(text, out var number) || number < 1 || number > 3)
            {
                _output.WriteLine("Введите число от 1 до 3.");
                continue;
            }

            var value = number switch
            {
                1 => LevelObject.Wall,
                2 => LevelObject.Box,
                _ => LevelObject.Player
            };

            if (current.HasValue && value == current.Value)
            {
                _output.WriteLine("В клетке уже находится этот объект. Выберите другой.");
                continue;
            }

            return value;
        }
    }

    private bool AskContinue()
    {
        while (true)
        {
            var answer = ReadLine("Продолжить? (да/нет): ");

            if (string.Equals(answer, "да", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            if (string.Equals(answer, "нет", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            _output.WriteLine("Ответьте «да» или «нет».");
        }
    }

    private int ReadFieldSize(string prompt, string title)
    {
        while (true)
        {
            var text = ReadRequired(prompt);

            if (!int.TryParse(text, out var value))
            {
                _output.WriteLine("Введите целое число.");
                continue;
            }

            if (value < LevelManager.MinimumFieldSize || value > LevelManager.MaximumFieldSize)
            {
                _output.WriteLine(
                    $"{title} поля должна быть от {LevelManager.MinimumFieldSize} " +
                    $"до {LevelManager.MaximumFieldSize}.");
                continue;
            }

            return value;
        }
    }

    private string ReadRequired(string prompt)
    {
        while (true)
        {
            var value = ReadLine(prompt);
            if (value.Length > 0)
            {
                return value;
            }

            _output.WriteLine("Значение не может быть пустым.");
        }
    }

    private string ReadLine(string prompt)
    {
        _output.Write(prompt);
        var line = _input.ReadLine();

        if (line is null)
        {
            throw new EndOfInputException();
        }

        return line.Trim();
    }

    private sealed class EndOfInputException : Exception;
}
