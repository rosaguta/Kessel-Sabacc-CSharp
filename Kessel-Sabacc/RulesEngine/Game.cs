namespace RulesEngine;

public class Game
{
    public const int TurnsPerRound = 3;

    private readonly Dealer _dealer;
    public bool GameFinished { get; internal set; }
    public GamePhase CurrentPhase { get; internal set; }
    public int CurrentRound { get; internal set; }
    public int CurrentTurn { get; internal set; }
    public int ActivePlayerIndex { get; internal set; }

    /// <summary>The player whose turn it is.</summary>
    public Player ActivePlayer => _dealer.Players[ActivePlayerIndex];

    public Game(Dealer dealer)
    {
        _dealer = dealer;
        GameFinished = false;
        CurrentPhase = GamePhase.AwaitingPlayerAction;
        CurrentRound = 1;
        CurrentTurn = 1;
        ActivePlayerIndex = 0;
    }

    /// <summary>
    /// Validates and applies an action from the active player, then moves the game on:
    /// <list type="bullet">
    /// <item>Stand ends the player's turn.</item>
    /// <item>A draw moves to <see cref="GamePhase.AwaitingCardDecision"/>; call <see cref="ResolveCardDecision"/> next.</item>
    /// <item>A token does not end the turn: the same player still stands or draws (as in Star Wars Outlaws).</item>
    /// </list>
    /// Returns false, changing nothing, if the action is not allowed right now.
    /// </summary>
    public bool ApplyAction(PlayerAction action)
    {
        if (CurrentPhase != GamePhase.AwaitingPlayerAction)
            return false;
        Player? player = _dealer.FindPlayer(action.PlayerId);
        if (player == null || player != ActivePlayer)
            return false;
        // Rejects stale actions, e.g. a client acting on an old state.
        if (action.RoundNumber != CurrentRound || action.TurnNumber != CurrentTurn)
            return false;
        if (!ApplyActionEffect(player, action))
            return false;

        switch (action.Type)
        {
            case ActionType.UseToken:
                break;
            case ActionType.Stand:
                EndPlayerTurn(player);
                break;
            default:
                CurrentPhase = GamePhase.AwaitingCardDecision;
                break;
        }
        return true;
    }

    /// <summary>
    /// The active player keeps the drawn card (swapping it into their hand) or discards it.
    /// Ends their turn.
    /// </summary>
    public bool ResolveCardDecision(int playerId, bool keepDrawnCard)
    {
        if (CurrentPhase != GamePhase.AwaitingCardDecision)
            return false;
        Player player = ActivePlayer;
        if (player.Id != playerId || player.DrawnCard == null)
            return false;

        _dealer.HandlePlayerInHandCardToMainHand(playerId, keepDrawnCard);
        CurrentPhase = GamePhase.AwaitingPlayerAction;
        EndPlayerTurn(player);
        return true;
    }

    private void EndPlayerTurn(Player player)
    {
        player.CanDrawForFree = false;
        player.CanUseToken = true;

        ActivePlayerIndex++;
        if (ActivePlayerIndex < _dealer.Players.Count)
            return;

        ActivePlayerIndex = 0;
        if (CurrentTurn >= TurnsPerRound)
        {
            CurrentPhase = GamePhase.RoundEnd;
            return;
        }

        CurrentTurn++;
        foreach (Player p in _dealer.Players)
        {
            p.StoodThisTurn = false;
            p.MustStand = false;
        }
    }

    private bool ApplyActionEffect(Player player, PlayerAction action)
    {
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
                    || !_dealer.HandleShiftToken(action.PlayerId, action.Token, action.TargetPlayerId, action.SabaccNumber))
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
        foreach (Player broke in _dealer.Players.Where(p => p.Chips <= 0).ToList())
            _dealer.RemovePlayer(broke.Id);
        if (_dealer.Players.Count <= 1)
        {
            GameFinished = true;
            CurrentPhase = GamePhase.GameOver;
            return result;
        }
        CurrentRound++;
        CurrentTurn = 1;
        ActivePlayerIndex = 0;
        CurrentPhase = GamePhase.AwaitingPlayerAction;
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
        CurrentPhase = GamePhase.AwaitingPlayerAction;
        return true;
    }

    private RoundResult EvaluateRound()
    {
        //TODO: let the player resolve the impostor cards. in the hit game StarWars Outlaws,
        //      the player gets prompted to roll a dice to set the value of te impostor cards.
        ResolveImpostorCards();
        Player? pureSabaccWinner = ResolveSylopCards();
        RoundResult result = new();
        if (pureSabaccWinner == null)
        {
            // Matching pairs always beat non-matching hands.
            result = MatchingPairExists() ? ResolveMatchingPairWinner() : ResolveNonMatchingPairWinner();
        }
        else
        {
            result.Winners.Add(pureSabaccWinner.Id);
            foreach (Player player in _dealer.Players)
            {
                if (player != pureSabaccWinner)
                    result.Losers.Add(player.Id);
            }
        }

        foreach (int winnerId in result.Winners)
            _dealer.FindPlayer(winnerId)!.RefundChips();
        // TODO: losers should pay the extra difference amount
        foreach (int loserId in result.Losers)
            _dealer.FindPlayer(loserId)!.TaxChips(2);

        return result;
    }

    private bool MatchingPairExists()
    {
        foreach (Player player in _dealer.Players)
        {
            if (player.MatchingPair)
                return true;
        }
        return false;
    }

    private RoundResult ResolveMatchingPairWinner()
    {
        RoundResult result = new();
        bool primeSabaccExists = false;
        foreach (Player player in _dealer.Players)
        {
            if (_dealer is { PrimeSabaccActive: true, CookTheBooksActive: false }
                && player.MatchingPair && (int)player.BloodCard.Number == _dealer.Sabacc)
            {
                primeSabaccExists = true;
                break;
            }
        }

        int bestPairValue = _dealer.CookTheBooksActive ? 1 : 6;
        foreach (Player player in _dealer.Players)
        {
            if (!player.MatchingPair)
            {
                result.Losers.Add(player.Id);
                continue;
            }

            int pairValue = (int)player.BloodCard.Number;
            if (primeSabaccExists)
            {
                if (pairValue == _dealer.Sabacc)
                    result.Winners.Add(player.Id);
                else
                    result.Losers.Add(player.Id);
            }
            else if ((!_dealer.CookTheBooksActive && pairValue < bestPairValue)
                     || (_dealer.CookTheBooksActive && pairValue > bestPairValue))
            {
                bestPairValue = pairValue;
                result.Winners.Clear();
                result.Winners.Add(player.Id);
            }
            else if (pairValue == bestPairValue)
            {
                result.Winners.Add(player.Id);
            }
        }

        if (!primeSabaccExists)
        {
            foreach (Player player in _dealer.Players)
            {
                if (player.MatchingPair && (int)player.BloodCard.Number != bestPairValue)
                    result.Losers.Add(player.Id);
            }
        }

        return result;
    }

    // If nobody has a matching pair, the lowest difference wins. Ties all win.
    private RoundResult ResolveNonMatchingPairWinner()
    {
        RoundResult result = new();
        Dictionary<int, int> differences = [];
        int lowestDifference = int.MaxValue;
        foreach (Player player in _dealer.Players)
        {
            int difference = Math.Abs((int)player.BloodCard.Number - (int)player.SandCard.Number);
            differences[player.Id] = difference;
            lowestDifference = Math.Min(lowestDifference, difference);
        }

        foreach ((int playerId, int difference) in differences)
        {
            if (difference == lowestDifference)
                result.Winners.Add(playerId);
            else
                result.Losers.Add(playerId);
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
            player.EvaluateMatchingPair();
        }
    }

    private Player? ResolveSylopCards()
    {
        Player? pureSabaccWinner = null;
        foreach (Player player in _dealer.Players)
        {
            bool bloodSylop = player.BloodCard.Number == Number.Sylop;
            bool sandSylop = player.SandCard.Number == Number.Sylop;
            if (bloodSylop && sandSylop)
            {
                pureSabaccWinner = player;
                continue;
            }

            if (bloodSylop)
            {
                player.BloodCard.Number = _dealer.MarkdownActive && !player.Immune
                    ? Number.Sylop
                    : player.SandCard.Number;
            }
            else if (sandSylop)
            {
                player.SandCard.Number = _dealer.MarkdownActive && !player.Immune
                    ? Number.Sylop
                    : player.BloodCard.Number;
            }
            player.EvaluateMatchingPair();
        }
        return pureSabaccWinner;
    }

    private static int RollDice()
    {
        return Random.Shared.Next(1, 7);
    }
}
