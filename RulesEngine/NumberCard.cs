namespace RulesEngine;

public class NumberCard
{
    public Family Family { get; set; }
    public Number Number { get; set; }

    public override string ToString()
    {
        string numberName = Number switch
        {
            Number.Sylop => "Sylop",
            Number.One => "1",
            Number.Two => "2",
            Number.Three => "3",
            Number.Four => "4",
            Number.Five => "5",
            Number.Six => "6",
            Number.Imposter => "Imposter",
            _ => "Unknown"
        };
        return $"{Family} [{numberName}]";
    }
}
