namespace RulesEngine;

public class NumberCard
{
    public Family Family { get; set; }
    public Number Number { get; set; }

    public override string ToString()
    {
        string familyName = nameof(Family);
        string numberName;
        switch (Number)
        {
            case Number.One:
                numberName = "1";
                break;
            case Number.Two:
                numberName = "2";
                break;
            case Number.Three:
                numberName = "3";
                break;
            case Number.Four:
                numberName = "4";
                break;
            case Number.Five:
                numberName = "5";
                break;
            case Number.Six:
                numberName = "6";
                break;
            case Number.Imposter:
                numberName = "Imposter";
                break;
            default:
                numberName = "Unknown";
                break;
        }
        return $"{familyName} [{numberName}]";
    }
}