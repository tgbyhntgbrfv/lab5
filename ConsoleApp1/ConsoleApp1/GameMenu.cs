namespace ConsoleApp1;

public static class GameMenu
{
    public static IReadOnlyList<string> Items { get; } = Array.AsReadOnly(new[]
    {
        "Добавить уровень",
        "Удалить уровень",
        "Изменить уровень"
    });
}
