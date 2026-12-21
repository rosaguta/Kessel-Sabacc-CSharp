namespace RulesEngine;

public class Game
{
    private readonly Dealer _dealer;
    public bool GameFinished { get; internal set; }
    public GamePhase CurrentPhase { get; internal set;}
    public int CurrentRound { get; internal set; }
    public int CurrentTurn { get; internal set; }
    public int ActivePlayerIndex { get; internal set; }

    public Game(Dealer dealer)
    {
        _dealer = dealer;
        GameFinished = false;
        CurrentPhase = GamePhase.AwaitingPlayerAction;
        CurrentRound = 1;
        CurrentTurn = 1;
        ActivePlayerIndex = 0;
    }

    public bool ApplyAction(PlayerAction action)
    {
        if (action.PlayerId < 0 || action.PlayerId >= _dealer.Players.Count)
            return false;
        Player player = _dealer.Players[action.PlayerId];
        switch (action.Type)
        {
            case ActionType.DrawBloodDeck:
                if (player.StoodThisTurn || player.MustStand) return false;
                return _dealer.DrawBloodCard(player);
            case ActionType.DrawBloodDiscard:
                if (player.StoodThisTurn || player.MustStand) return false;
                return _dealer.DrawDiscardBloodCard(player);
            case ActionType.DrawSandDeck:
                if (player.StoodThisTurn || player.MustStand) return false;
                return _dealer.DrawSandCard(player);
            case ActionType.DrawSandDiscard:
                if (player.StoodThisTurn || player.MustStand) return false;
                return _dealer.DrawDiscardSandCard(player);
            case ActionType.UseToken:
                if (player.StoodThisTurn || player.MustStand || !player.CanUseToken) return false;
                if (!player.ShiftTokens.Contains(action.Token)
                    || !_dealer.HandleShiftToken(action.PlayerId, action.Token, action.TargetPlayerIndex, action.SabaccNumber))
                {
                    return false;
                }
                player.ShiftTokensUsed.Add(action.Token);
                player.ShiftTokens.Remove(action.Token);
                player.CanUseToken = false;
                return true;
            case ActionType.Stand:
                player.StoodThisTurn = true;
                player.MustStand = false;
                return true;
            default:
                return false;
        }
    }

    public RoundResult ResolveEndOfRound()
    {
        RoundResult result = EvaluateRound();
        for (int i = _dealer.Players.Count - 1; i >= 0; i--)
        {
            if (_dealer.Players[i].Chips <= 0)
                _dealer.RemovePlayer(i);
        }
        if (_dealer.Players.Count <= 1)
        {
            GameFinished = true;
            return result;
        }
        CurrentRound++;
        CurrentTurn = 1;
        ActivePlayerIndex = 0;
        _dealer.Reset();
        return result;
    }

    public bool IsGameOver()
    {
        return GameFinished;
    }

    public bool Prepare()
    {
        if (_dealer.Players.Count <= 1)
            return false;
        _dealer.DealCards();
        return true;
    }

    private RoundResult EvaluateRound()
    {
        //TODO: let the player resolve the impostor cards. in the hit game StarWars Outlaws,
        //      the player gets prompted to roll a dice to set the value of te impostor cards.
        ResolveImpostorCards();
        int pureSabaccWinner = ResolveSylopCards();
        RoundResult result = new();
        if (pureSabaccWinner == -1)
        {
            bool matchingPairExist = false;
            foreach (Player player in _dealer.Players)
            {
                if (player.MatchingPair)
                {
                    matchingPairExist = true;
                    break;
                }
            }

            if (!matchingPairExist)
            {
                result = ResolveMatchingPairWinner();
            }
            else
            {
                result = ResolveNonMatchingPairWinner();
            }
        }
        else
        {
            result.Winners.Add(pureSabaccWinner);
            for (int i = 0; i < _dealer.Players.Count; i++)
            {
                if (i != pureSabaccWinner)
                {
                    result.Losers.Add(i);
                }
            }
        }

        foreach (int winnerIndex in result.Winners)
        {
            _dealer.Players[winnerIndex].RefundChips();
        }

        foreach (int loserIndex in result.Losers)
        {
            _dealer.Players[loserIndex].TaxChips();
        }

        return result;
    }

    private bool MatchingPairExists()
    {
        bool pairFound = false;
        foreach (Player player in _dealer.Players)
        {
            if(player.MatchingPair)
                pairFound = true;
            break;
        }
        return pairFound;
    }

    private RoundResult ResolveMatchingPairWinner()
    {
        RoundResult result = new();
        bool primeSabaccExists = false;
        foreach (Player player in _dealer.Players)
        {
            if(_dealer is { PrimeSabaccActive: true, CookTheBooksActive: false } && 
               player.MatchingPair && player.BloodCard.Number == (Number)_dealer.Sabacc)
            {
                primeSabaccExists = true;
                break;
            }
        }

        int bestPairValue = _dealer.CookTheBooksActive ? 1 : 6;
        for (int i = 0; i < _dealer.Players.Count; i++)
        {
            Player player = _dealer.Players[i];
            if (!player.MatchingPair)
            {
                result.Losers.Add(i);
                continue;
            }

            int pairValue = (int)player.BloodCard.Number;
            if (primeSabaccExists)
            {
                if (pairValue == _dealer.Sabacc)
                {
                    result.Winners.Add(i);
                }
                else
                {
                    result.Losers.Add(i);
                }
            }
            else if ((_dealer.CookTheBooksActive && pairValue < bestPairValue) ||
                     (_dealer.CookTheBooksActive && pairValue > bestPairValue))
            {
                bestPairValue = pairValue;
                result.Winners.Clear();
                result.Winners.Add(i);
            }else if(pairValue == bestPairValue)
            {
                result.Winners.Add(i);
            }
        }

        if (!primeSabaccExists)
        {
            for (int i = 0; i < _dealer.Players.Count; i++)
            {
                Player player = _dealer.Players[i];
                if (player.MatchingPair && (int)player.BloodCard.Number != bestPairValue)
                {
                    result.Losers.Add(i);
                }
            }
        }

        return result;
    }

    private RoundResult ResolveNonMatchingPairWinner()
    {
        RoundResult result = new();
        int playerCount = _dealer.Players.Count;
        List<int> differences = new(playerCount - 1);
        int lowestDifference = int.MaxValue;
        for (int i = 0; i < playerCount; i++)
        {
            Player player = _dealer.Players[i];
            differences[i] = Math.Abs((int)player.BloodCard.Number - (int)player.SandCard.Number);
            lowestDifference = Math.Min(lowestDifference, differences[i]);
        }

        for (int i = 0; i < playerCount; i++)
        {
            if (differences[i] == lowestDifference)
            {
                result.Winners.Add(i);
            }else{
                result.Losers.Add(i);
            }
        }
        return result;
    }

    private void ResolveImpostorCards()
    {
        foreach (Player player in _dealer.Players)
        {
            if (player.BloodCard.Number == Number.Imposter)
            {
                player.BloodCard.Number = _dealer.MajorFraudActive && !player.Immune
                    ? Number.Six
                    : (Number)RollDice();
            }
            if (player.SandCard.Number == Number.Imposter)
            {
                player.SandCard.Number = _dealer.MajorFraudActive && !player.Immune
                    ? Number.Six
                    : (Number)RollDice();
            }
        }
    
    }

    private int ResolveSylopCards()
    {
        int pureSabaccWinner = -1;
        for (int i = 0; i < _dealer.Players.Count; i++)
        {
            Player player = _dealer.Players[i];
            bool bloodSylop = player.BloodCard.Number == Number.Sylop;
            bool sandSylop = player.SandCard.Number == Number.Sylop;
            if (bloodSylop && sandSylop)
            {
                pureSabaccWinner = i;
                continue;
            }

            if (bloodSylop)
            {
                player.BloodCard.Number = _dealer.MarkdownActive && !player.Immune
                    ? Number.Sylop
                    : player.SandCard.Number;
            }
            if (sandSylop)
            {
                player.SandCard.Number = _dealer.MarkdownActive && !player.Immune
                    ? Number.Sylop
                    : player.BloodCard.Number;
            }
            player.EvaluateMatchingPair();
        }
        return pureSabaccWinner;
    }
    
    private int RollDice()
    {
        Random rng = new();
        return rng.Next(1, 7);
    }

}