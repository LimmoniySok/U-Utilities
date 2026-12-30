using System.Windows;

namespace Island;

// Чтобы добавить новую функцию: реализуйте этот интерфейс
// и допишите класс в список modules в IslandWindow.cs
public interface IModule
{
    string Title { get; }          // название вкладки
    FrameworkElement View { get; } // содержимое вкладки
    string? Status { get; }        // текст в свёрнутом островке (или null)
    void Tick();                   // вызывается раз в секунду
}
