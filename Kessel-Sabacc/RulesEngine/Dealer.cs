namespace RulesEngine;

public class Dealer
{
    public const int MaxPlayerCount = 4;

    public Stack<NumberCard> BloodCards { get; private set; } = new();
    public Stack<NumberCard> SandCards { get; private set; } = new();
    public Stack<NumberCard> FaceUpBloodCards { get; private set; } = new();
    public Stack<NumberCard> FaceUpSandCards { get; private set; } = new();
    public List<Player> Players { get; private set; } = [];
    public List<Player> DefeatedPlayers { get; private set; } = [];
    public int Sabacc { get; private set; } = 1;
    public bool PrimeSabaccActive { get; private set; }
    public bool MarkdownActive { get; private set; }
    public bool MajorFraudActive { get; private set; }
    public bool CookTheBooksActive { get; private set; }

    public Dealer()
    {
        BuildDecks();
    }

    public bool AddParticipant(Player player)
    {
        if (Players.Count >= MaxPlayerCount)
        {
            return false;
        }
        Players.Add(player);
        return true;
    }

    public void Reset()
    {
        BuildDecks();
        FaceUpBloodCards.Clear();
        FaceUpSandCards.Clear();
        Sabacc = 1;
        PrimeSabaccActive = false;
        MarkdownActive = false;
        MajorFraudActive = false;
        CookTheBooksActive = false;
        foreach (Player player in Players)
        {
            player.resetState();
        }
        DealCards();
    }

    public void DealCards()
    {
        foreach (Player player in Players)
        {
            player.BloodCard = BloodCards.Pop();
            player.SandCard = SandCards.Pop();
            player.EvaluateMatchingPair();
        }
        FaceUpBloodCards.Push(BloodCards.Pop());
        FaceUpSandCards.Push(SandCards.Pop());
    }

    public bool DrawBloodCard(Player player)
    {
        if (!PlayerCanDraw(player) || BloodCards.Count == 0)
            return false;
        Draw(player, BloodCards.Pop());
        return true;
    }

    public bool DrawSandCard(Player player)
    {
        if (!PlayerCanDraw(player) || SandCards.Count == 0)
            return false;
        Draw(player, SandCards.Pop());
        return true;
    }

    public bool DrawDiscardBloodCard(Player player)
    {
        if (!PlayerCanDraw(player) || FaceUpBloodCards.Count == 0)
            return false;
        Draw(player, FaceUpBloodCards.Pop());
        return true;
    }

    public bool DrawDiscardSandCard(Player player)
    {
        if (!PlayerCanDraw(player) || FaceUpSandCards.Count == 0)
            return false;
        Draw(player, FaceUpSandCards.Pop());
        return true;
    }

    public bool RemovePlayer(int playerIndex)
    {
        if (playerIndex < 0 || playerIndex >= Players.Count)
            return false;
        DefeatedPlayers.Add(Players[playerIndex]);
        Players.RemoveAt(playerIndex);
        return true;
    }

    public bool HandleShiftToken(int playerIndex, ShiftToken shiftToken, int targetPlayerIndex, int newSabaccNumber = 1)
    {
        if (playerIndex < 0 || playerIndex >= Players.Count)
            return false;

        bool needsTarget = shiftToken == ShiftToken.TargetTariff
                           || shiftToken == ShiftToken.Embargo
                           || shiftToken == ShiftToken.TargetAudit
                           || shiftToken == ShiftToken.Exhaustion
                           || shiftToken == ShiftToken.DirectTransaction;
        if (needsTarget && (targetPlayerIndex < 0
                            || targetPlayerIndex >= Players.Count
                            || targetPlayerIndex == playerIndex))
        {
            return false;
        }

        Player player = Players[playerIndex];
        switch (shiftToken)
        {
            case ShiftToken.FreeDraw:
                HandleShiftFreeDrawToken(player);
                return true;
            case ShiftToken.Refund:
                return HandleShiftRefundToken(player);
            case ShiftToken.ExtraRefund:
                return HandleShiftExtraRefundToken(player);
            case ShiftToken.GeneralTariff:
                HandleShiftGeneralTariffToken(playerIndex);
                return true;
            case ShiftToken.TargetTariff:
                HandleShiftTargetTariffToken(targetPlayerIndex);
                return true;
            case ShiftToken.Embargo:
                HandleShiftEmbargoToken(targetPlayerIndex);
                return true;
            case ShiftToken.Markdown:
                MarkdownActive = true;
                return true;
            case ShiftToken.Immunity:
                player.Immune = true;
                return true;
            case ShiftToken.GeneralAudit:
                HandleShiftGeneralAuditToken(playerIndex);
                return true;
            case ShiftToken.TargetAudit:
                return HandleShiftTargetAuditToken(targetPlayerIndex);
            case ShiftToken.MajorFraud:
                MajorFraudActive = true;
                return true;
            case ShiftToken.Embezzlement:
                HandleShiftEmbezzlementToken(playerIndex);
                return true;
            case ShiftToken.CookTheBooks:
                CookTheBooksActive = true;
                Sabacc = 6;
                return true;
            case ShiftToken.Exhaustion:
                return HandleShiftExhaustionToken(targetPlayerIndex);
            case ShiftToken.DirectTransaction:
                HandleShiftDirectTransactionToken(player, targetPlayerIndex);
                return true;
            case ShiftToken.PrimeSabacc:
                return HandleShiftPrimeSabaccToken(newSabaccNumber);
            default:
                return false;
        }
    }

    public void HandlePlayerInHandCardToMainHand(int playerIndex, bool wantToSwap)
    {
        if (playerIndex < 0 || playerIndex >= Players.Count)
            return;
        Player player = Players[playerIndex];
        if (player.DrawnCard == null)
            return;

        if (wantToSwap)
        {
            // The replaced main-hand card goes onto the matching discard pile.
            NumberCard? replaced = player.SwapInHandCardToMainHand();
            if (replaced != null)
                PushFaceUp(replaced);
        }
        else
        {
            PushFaceUp(player.DrawnCard);
            player.DrawnCard = null;
        }
    }

    private void PushFaceUp(NumberCard card)
    {
        switch (card.Family)
        {
            case Family.Blood:
                FaceUpBloodCards.Push(card);
                break;
            case Family.Sand:
                FaceUpSandCards.Push(card);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(card));
        }
    }

    private void BuildDecks()
    {
        BloodCards = new Stack<NumberCard>(GenerateCards(Family.Blood));
        SandCards = new Stack<NumberCard>(GenerateCards(Family.Sand));
    }

    // Returns a shuffled list: 3 x (1-6 + Imposter) plus one Sylop.
    private static List<NumberCard> GenerateCards(Family family)
    {
        List<NumberCard> cards = [];
        for (int i = 0; i < 3; i++)
        {
            for (int j = 1; j < 7; j++)
            {
                cards.Add(new NumberCard { Family = family, Number = (Number)j });
            }
            cards.Add(new NumberCard { Family = family, Number = Number.Imposter });
        }
        cards.Add(new NumberCard { Family = family, Number = Number.Sylop });
        Random.Shared.Shuffle(CollectionsMarshalSpan(cards));
        return cards;
    }

    private static Span<NumberCard> CollectionsMarshalSpan(List<NumberCard> list) =>
        System.Runtime.InteropServices.CollectionsMarshal.AsSpan(list);

    private static bool PlayerCanDraw(Player player)
    {
        return player.Chips > 0 || player.CanDrawForFree;
    }

    private static void Draw(Player player, NumberCard card)
    {
        bool freeDraw = player.CanDrawForFree;
        player.DrawnCard = card;
        player.CanDrawForFree = false;
        if (!freeDraw)
            player.SpendChips();
    }

    // Avoid the draw fee this turn
    private static void HandleShiftFreeDrawToken(Player player)
    {
        player.CanDrawForFree = true;
    }

    // Retrieve 2 chips in play
    private static bool HandleShiftRefundToken(Player player)
    {
        if (player.UsedChips < 1 || player.Immune)
            return false;
        int chipsToReturn = player.UsedChips == 1 ? 1 : 2;
        player.Chips += chipsToReturn;
        player.UsedChips -= chipsToReturn;
        return true;
    }

    // Retrieve 3 chips in play
    private static bool HandleShiftExtraRefundToken(Player player)
    {
        if (player.UsedChips < 1 || player.Immune)
            return false;
        int chipsToReturn = Math.Min(3, player.UsedChips);
        player.Chips += chipsToReturn;
        player.UsedChips -= chipsToReturn;
        return true;
    }

    // Other players are taxed one chip
    private void HandleShiftGeneralTariffToken(int playerIndex)
    {
        for (int i = 0; i < Players.Count; i++)
        {
            if (i != playerIndex && !Players[i].Immune)
                Players[i].SpendChips();
        }
    }

    // Target player is taxed 2 chips
    private void HandleShiftTargetTariffToken(int targetPlayerIndex)
    {
        Player target = Players[targetPlayerIndex];
        if (!target.Immune)
            target.Chips = Math.Max(0, target.Chips - 2);
    }

    // Next player must stand
    private void HandleShiftEmbargoToken(int targetPlayerIndex)
    {
        Player target = Players[targetPlayerIndex];
        if (!target.Immune)
            target.MustStand = true;
    }

    // Other players in stand are taxed 2 chips
    private void HandleShiftGeneralAuditToken(int playerIndex)
    {
        for (int i = 0; i < Players.Count; i++)
        {
            if (i != playerIndex && Players[i].StoodThisTurn && !Players[i].Immune)
            {
                Players[i].SpendChips();
                Players[i].SpendChips();
            }
        }
    }

    // Choose a player in Stand. They are taxed three chips.
    private bool HandleShiftTargetAuditToken(int targetPlayerIndex)
    {
        Player target = Players[targetPlayerIndex];
        if (!target.StoodThisTurn)
            return false;
        if (!target.Immune)
        {
            target.SpendChips();
            target.SpendChips();
            target.SpendChips();
        }
        return true;
    }

    // Take one chip from each player's pot to your pot
    private void HandleShiftEmbezzlementToken(int playerIndex)
    {
        for (int i = 0; i < Players.Count; i++)
        {
            if (i != playerIndex && !Players[i].Immune && Players[i].UsedChips > 0)
            {
                Players[i].UsedChips--;
                Players[playerIndex].UsedChips++;
            }
        }
    }

    // Choose a player. They must discard and draw a new hand
    private bool HandleShiftExhaustionToken(int targetPlayerIndex)
    {
        Player target = Players[targetPlayerIndex];
        if (target.Immune)
            return true;
        if (BloodCards.Count == 0 || SandCards.Count == 0)
            return false;

        FaceUpBloodCards.Push(target.BloodCard);
        FaceUpSandCards.Push(target.SandCard);
        target.BloodCard = BloodCards.Pop();
        target.SandCard = SandCards.Pop();
        target.EvaluateMatchingPair();
        return true;
    }

    // Choose a player. Trade hands with them.
    private void HandleShiftDirectTransactionToken(Player player, int targetPlayerIndex)
    {
        Player target = Players[targetPlayerIndex];
        if (target.Immune)
            return;
        (player.BloodCard, target.BloodCard) = (target.BloodCard, player.BloodCard);
        (player.SandCard, target.SandCard) = (target.SandCard, player.SandCard);
        player.EvaluateMatchingPair();
        target.EvaluateMatchingPair();
    }

    // Roll two dice. Pick one value as the new best sabacc
    private bool HandleShiftPrimeSabaccToken(int newSabaccNumber)
    {
        if (newSabaccNumber < 1 || newSabaccNumber > 6)
            return false;
        Sabacc = newSabaccNumber;
        PrimeSabaccActive = true;
        return true;
    }
}
