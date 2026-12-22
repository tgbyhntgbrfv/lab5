namespace ConsoleApp1.Tests;

public class GameMenuTests
{
    [Fact]
    public void Menu_HasExactlyThreeRequiredItemsInOrder()
    {
        Assert.Equal(
            new[] { "Добавить уровень", "Удалить уровень", "Изменить уровень" },
            GameMenu.Items);
    }
}
