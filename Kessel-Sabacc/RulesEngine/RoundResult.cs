namespace RulesEngine;

public record RoundResult
{
    public List<int> Winners { get; init; } = [];
    public List<int> Losers { get; init; } = [];
}
