using RulesEngine;
using KesselSabacc.Client.Rendering;

namespace KesselSabacc.Client;

public static class CardDisplay
{
    public const int CardWidth = 13;
    public const int CardHeight = 9;
    
    public static void DrawCard(ScreenBuffer buffer,int x, int y, NumberCard card)
    {
        ConsoleColor color = ConsoleColor.Green;
        switch (card.Family)
        {
            case Family.Blood:
                color = ConsoleColor.DarkRed;
                break;
            case Family.Sand:
                color = ConsoleColor.DarkYellow;
                break;
        }
        
        buffer.WriteBox(x, y, CardWidth, CardHeight, color);
        string[] rows = CardArt.Drawings[card.Number];

        int artX = x + (CardWidth - CardArt.Width) / 2;
        int artY = y + (CardHeight - CardArt.Height) / 2;

        for (int i = 0; i < rows.Length; i++)
        {
            buffer.Write(artX, artY + i, rows[i], color);
        }
        
        
    }
}