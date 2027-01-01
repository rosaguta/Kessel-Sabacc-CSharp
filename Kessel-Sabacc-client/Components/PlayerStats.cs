using System.Runtime.CompilerServices;
using KesselSabacc.Client.Rendering;
using KesselSabacc.Protocol;

namespace KesselSabacc.Client;

public static class PlayerStats
{
    public const int StatHeight = 10;
    public const int StatWidth = 60;
    
    private const ConsoleColor Color = ConsoleColor.White;
    private const ConsoleColor Color2 = ConsoleColor.Gray;

    public static void DrawPlayerStats(ScreenBuffer buffer, int x, int y, PlayerView playerView)
    {
        buffer.WriteBox(x, y, StatWidth, StatHeight, Color); x += 2; y++;
        buffer.Write(x, y, $"Your stats", Color); y++;
        buffer.Write(x,y,$"Your Chips: {playerView.Chips.ToString()}", Color2); y++;
        buffer.Write(x,y,$"Your spent Chips: {playerView.UsedChips.ToString()}", Color2);
        
    }
    
}