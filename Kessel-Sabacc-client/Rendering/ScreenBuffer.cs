namespace KesselSabacc.Client.Rendering;

/// <summary>One character on the screen and its colour.</summary>
public readonly record struct Cell(char Character, ConsoleColor Color);

public class ScreenBuffer
{
    private static readonly Cell Empty = new(' ', ConsoleColor.Gray);
    private readonly Cell[,] _cells;

    public int Width { get; }
    public int Height { get; }

    public ScreenBuffer(int width, int height)
    {
        Width = width;
        Height = height;
        _cells = new Cell[height, width];
        Clear();
    }

    public void Clear()
    {
        for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
                _cells[y, x] = Empty;
    }

    public void Set(int x, int y, char character, ConsoleColor color)
    {
        if (x < 0 || x >= Width || y < 0 || y >= Height)
            return;
        _cells[y, x] = new Cell(character, color);
    }

    public void Write(int x, int y, string text, ConsoleColor color)
    {
        for (int i = 0; i < text.Length; i++)
            Set(x + i, y, text[i], color);
    }

    public void Flush()
    {
        try
        {
            Console.CursorVisible = false;
            for (int y = 0; y < Height; y++)
                FlushRow(y);
        }
        catch (ArgumentOutOfRangeException)
        {
            // The window shrank while drawing
        }
        finally
        {
            Console.ResetColor();
        }
    }

    public void WriteBox(int x, int y, int width, int height, ConsoleColor color)
    {
        Set(x, y, '┌', color);
        Set(x + width - 1, y, '┐', color);
        Set(x, y + height - 1, '└', color);
        Set(x + width - 1, y + height - 1, '┘', color);

        for (int i = x + 1; i < (x + width - 1); i++)
        {
            Set(i, y, '─', color);
            Set(i, y + height - 1, '─', color);
        }

        for (int i = y + 1; i < (y + height - 1); i++)
        {
            Set(x, i, '│', color);
            Set(x +  width - 1, i, '│', color);
        }
    }
    private void FlushRow(int y)
    {
        int end = y == Height - 1 ? Width - 1 : Width;
        Console.SetCursorPosition(0, y);

        int x = 0;
        while (x < end)
        {
            ConsoleColor color = _cells[y, x].Color;
            string run = "";
            while (x < end && _cells[y, x].Color == color)
            {
                run += _cells[y, x].Character;
                x++;
            }
            Console.ForegroundColor = color;
            Console.Write(run);
        }
    }
}
