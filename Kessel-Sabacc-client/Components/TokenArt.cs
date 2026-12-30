using RulesEngine;

namespace KesselSabacc.Client;

public static class TokenArt
{
    public const int Width = 7;
    public const int Height = 5;

    public static readonly IReadOnlyDictionary<ShiftToken, string[]> Drawings = new Dictionary<ShiftToken, string[]>
    {
        // An empty card
        [ShiftToken.FreeDraw] =
        [
            " ╭───╮ ",
            " │   │ ",
            " │   │ ",
            " │   │ ",
            " ╰───╯ ",
        ],
        // Two chips coming back
        [ShiftToken.Refund] =
        [
            "  ╭─╮  ",
            "  ├─┤  ",
            "  ╰─╯  ",
            " ▀███▀ ",
            "   ▀   ",
        ],
        // Three chips coming back
        [ShiftToken.ExtraRefund] =
        [
            "  ╭─╮  ",
            "╭─┼─┼─╮",
            "╰─╯ ╰─╯",
            " ▀███▀ ",
            "   ▀   ",
        ],
        // One chip
        [ShiftToken.GeneralTariff] =
        [
            "   █   ",
            " ▄ █ ▄ ",
            "██ ▀ ██",
            "███████",
            " ▀███▀ ",
        ],
        // Two chips with an arrow
        [ShiftToken.TargetTariff] =
        [
            "  ▀█▀  ",
            " █▄ ▄█ ",
            " ▀███▀ ",
            " ▄▀▀▀▄ ",
            " ▀███▀ ",
        ],
        // A filled card, cut in half
        [ShiftToken.Embargo] =
        [
            " ███ █ ",
            " ███ █ ",
            " ██ ██ ",
            " █ ███ ",
            " █ ███ ",
        ],
        // A four-pointed star
        [ShiftToken.Markdown] =
        [
            "█▄   ▄▀",
            " ██▄█▀ ",
            "  ███  ",
            " ▄█▀██ ",
            "▄▀   ▀█",
        ],
        // A crossed-out shift token
        [ShiftToken.Immunity] =
        [
            " ╭───╮ ",
            " │  /│ ",
            " ╡ / ╞ ",
            " │/  │ ",
            " ╰───╯ ",
        ],
        // Two chips under a roof
        [ShiftToken.GeneralAudit] =
        [
            "▄▀ █ ▀▄",
            " █▄▀▄█ ",
            " ▀███▀ ",
            " ▄▀▀▀▄ ",
            " ▀███▀ ",
        ],
        // Three chips under a roof, with an arrow
        [ShiftToken.TargetAudit] =
        [
            "▄▀▀█▀▀▄",
            " █▄ ▄█ ",
            " ▀███▀ ",
            "▄██ ██▄",
            "▀█▀ ▀█▀",
        ],
        // The six symbol with the imposter symbol inside
        [ShiftToken.MajorFraud] =
        [
            " ▄███▄ ",
            "██▀▄▀██",
            "███▄███",
            "       ",
            " ▀███▀ ",
        ],
        // Three chips, one arrow each
        [ShiftToken.Embezzlement] =
        [
            "  ╭─╮  ",
            "╭─┼─┼─╮",
            "╰─╯ ╰─╯",
            "▄ ███ ▄",
            "█▄ ▀ ▄█",
        ],
        // Down and up arrows: the ranking is reversed
        [ShiftToken.CookTheBooks] =
        [
            " █   ▄ ",
            " █  ███",
            " █   █ ",
            "███  █ ",
            " ▀   █ ",
        ],
        // A stack of cards
        [ShiftToken.Exhaustion] =
        [
            " ▄▀▀▀▄ ",
            " █   █ ",
            " ▀▄▄▄▀ ",
            " ▀▄▄▄▀ ",
            " ▀▄▄▄▀ ",
        ],
        // Two hands trading places
        [ShiftToken.DirectTransaction] =
        [
            "╭───╮  ",
            "│   │  ",
            "│ ▄▄▄▄▄",
            "╰─█████",
            "  █████",
        ],
        // A die
        [ShiftToken.PrimeSabacc] =
        [
            "  ▄▀▄  ",
            "▄▀   ▀▄",
            "█▄   ▄█",
            "▀██▄██▀",
            "  ▀█▀  ",
        ],
    };
}
