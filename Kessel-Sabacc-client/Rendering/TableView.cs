using KesselSabacc.Protocol;

namespace KesselSabacc.Client.Rendering;

public class TableView
{
    private const int MinWidth = 106;
    private const int MinHeight = 30;

    private const int Margin = 2;
    private const int CardGap = 2;
    private const int TokenGap = 1;

    private const int InputRows = 3;

    private const int TokenMenuStart = 6;

    public void Draw(ScreenBuffer buffer, GameStateView state)
    {
        buffer.Clear();

        if (buffer.Width < MinWidth || buffer.Height < MinHeight)
        {
            buffer.Write(0, 0, $"Please enlarge the window to at least {MinWidth} x {MinHeight}.", ConsoleColor.White);
            return;
        }

        DrawHand(buffer, state.You);
        DrawTokens(buffer, state.You);
        DrawPlayerStats(buffer, state.You);
    }

    // two cards, in the middle at the bottom.
    private static void DrawHand(ScreenBuffer buffer, PlayerView you)
    {
        int handWidth = CardDisplay.CardWidth * 2 + CardGap;
        int x = (buffer.Width - handWidth) / 2;
        int y = buffer.Height - InputRows - CardDisplay.CardHeight;

        CardDisplay.DrawCard(buffer, x, y, you.BloodCard);
        CardDisplay.DrawCard(buffer, x + CardDisplay.CardWidth + CardGap, y, you.SandCard);
    }

    // shift tokens, at the bottom left. The extra row is for the menu number.
    private static void DrawTokens(ScreenBuffer buffer, PlayerView you)
    {
        int y = buffer.Height - InputRows - (TokenDisplay.TokenHeight + 1);

        for (int i = 0; i < you.ShiftTokens.Count; i++)
        {
            int x = Margin + i * (TokenDisplay.TokenWidth + TokenGap);
            TokenDisplay.DrawToken(buffer, x, y, you.ShiftTokens[i], TokenMenuStart + i);
        }
    }

    private static void DrawPlayerStats(ScreenBuffer buffer, PlayerView you)
    {
        int y = buffer.Height - InputRows - PlayerStats.StatHeight;
        int x = buffer.Width - PlayerStats.StatWidth - 1;
        PlayerStats.DrawPlayerStats(buffer, x, y, you);
    }
}
