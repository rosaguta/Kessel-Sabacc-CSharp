using RulesEngine;
using KesselSabacc.Client.Rendering;

namespace KesselSabacc.Client;

public static class TokenDisplay
{
    public const int TokenWidth = 11;
    public const int TokenHeight = 7;

    private const ConsoleColor Color = ConsoleColor.DarkGray;

    public static void DrawToken(ScreenBuffer buffer, int x, int y, ShiftToken token, int menuNumber)
    {
        buffer.WriteBox(x, y, TokenWidth, TokenHeight, Color);
        string[] rows = TokenArt.Drawings[token];

        int artX = x + (TokenWidth - TokenArt.Width) / 2;
        int artY = y + (TokenHeight - TokenArt.Height) / 2;

        for (int i = 0; i < rows.Length; i++)
        {
            buffer.Write(artX, artY + i, rows[i], Color);
        }

        string label = menuNumber.ToString();
        int labelX = x + (TokenWidth - label.Length) / 2;
        buffer.Write(labelX, y + TokenHeight, label, Color);
    }
}
