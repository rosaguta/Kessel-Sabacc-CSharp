using RulesEngine;

namespace KesselSabacc.Client;

public static class CardArt
{
    public const int Width = 5;
    public const int Height = 5;

    public static readonly IReadOnlyDictionary<Number, string[]> Drawings = new Dictionary<Number, string[]>
    {
        [Number.Sylop] =
        [
            "  █  ",
            " █ █ ",
            "█   █",
            " █ █ ",
            "  █  ",
        ],
        [Number.One] =
        [
            "  █  ",
            " ██  ",
            "  █  ",
            "  █  ",
            "█████",
        ],
        [Number.Two] =
        [
            "████ ",
            "    █",
            " ███ ",
            "█    ",
            "█████",
        ],
        [Number.Three] =
        [
            "████ ",
            "    █",
            " ███ ",
            "    █",
            "████ ",
        ],
        [Number.Four] =
        [
            "█   █",
            "█   █",
            "█████",
            "    █",
            "    █",
        ],
        [Number.Five] =
        [
            "█████",
            "█    ",
            "████ ",
            "    █",
            "████ ",
        ],
        [Number.Six] =
        [
            " ███ ",
            "█    ",
            "████ ",
            "█   █",
            " ███ ",
        ],
        [Number.Imposter] =
        [
            "█   █",
            " █ █ ",
            "  █  ",
            " █ █ ",
            "█   █",
        ],
    };
}
