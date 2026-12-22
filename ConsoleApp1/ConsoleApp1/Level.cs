using System.Text;

namespace ConsoleApp1;

public sealed class Level
{
    private readonly LevelObject[,] _cells;

    internal Level(string name, LevelObject[,] cells)
    {
        Name = name;
        _cells = cells;
        Height = cells.GetLength(0);
        Width = cells.GetLength(1);
    }

    public string Name { get; }

    public int Height { get; }

    public int Width { get; }

    public LevelObject GetCell(int x, int y)
    {
        ValidateCellPosition(x, y);
        return _cells[y, x];
    }

    internal void SetCell(int x, int y, LevelObject value)
    {
        ValidateCellPosition(x, y);

        if (!Enum.IsDefined(value))
        {
            throw new ArgumentOutOfRangeException(nameof(value), value, "Неизвестный объект уровня.");
        }

        _cells[y, x] = value;
    }

    internal static Level CreateNew(string name, int height, int width)
    {
        var cells = new LevelObject[height, width];

        for (var y = 0; y < height; y++)
        {
            for (var x = 0; x < width; x++)
            {
                var isBorder = x == 0 || y == 0 || x == width - 1 || y == height - 1;
                cells[y, x] = isBorder ? LevelObject.Wall : LevelObject.Empty;
            }
        }

        cells[1, 1] = LevelObject.Player;
        cells[height / 2, width / 2] = LevelObject.Box;

        return new Level(name, cells);
    }

    internal static Level FromLines(string name, IReadOnlyList<string> lines)
    {
        if (lines.Count == 0)
        {
            throw new InvalidDataException("Файл уровня пуст.");
        }

        var width = lines[0].Length;
        if (width == 0)
        {
            throw new InvalidDataException("Строка уровня не может быть пустой.");
        }

        var cells = new LevelObject[lines.Count, width];

        for (var y = 0; y < lines.Count; y++)
        {
            if (lines[y].Length != width)
            {
                throw new InvalidDataException(
                    $"Строка {y + 1} содержит {lines[y].Length} клеток вместо {width}.");
            }

            for (var x = 0; x < width; x++)
            {
                cells[y, x] = FromChar(lines[y][x], x, y);
            }
        }

        return new Level(name, cells);
    }

    internal string[] ToLines()
    {
        var lines = new string[Height];

        for (var y = 0; y < Height; y++)
        {
            var row = new StringBuilder(Width);
            for (var x = 0; x < Width; x++)
            {
                row.Append(ToSymbol(_cells[y, x]));
            }

            lines[y] = row.ToString();
        }

        return lines;
    }

    private static LevelObject FromChar(char symbol, int x, int y)
    {
        return symbol switch
        {
            '.' => LevelObject.Empty,
            '#' => LevelObject.Wall,
            '$' => LevelObject.Box,
            '@' => LevelObject.Player,
            _ => throw new InvalidDataException(
                $"Неизвестный символ «{symbol}» в клетке (x={x}, y={y}).")
        };
    }

    internal static char ToSymbol(LevelObject value)
    {
        return value switch
        {
            LevelObject.Empty => '.',
            LevelObject.Wall => '#',
            LevelObject.Box => '$',
            LevelObject.Player => '@',
            _ => throw new ArgumentOutOfRangeException(nameof(value), value, "Неизвестный объект уровня.")
        };
    }

    private void ValidateCellPosition(int x, int y)
    {
        if (x < 0 || x >= Width)
        {
            throw new ArgumentOutOfRangeException(
                nameof(x), x, $"Координата X должна быть от 0 до {Width - 1}.");
        }

        if (y < 0 || y >= Height)
        {
            throw new ArgumentOutOfRangeException(
                nameof(y), y, $"Координата Y должна быть от 0 до {Height - 1}.");
        }
    }
}
