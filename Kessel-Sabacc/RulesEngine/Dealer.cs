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
        GenerateCards();
        BloodCards.Shuffle();
        SandCards.Shuffle();
        Sabacc = 1;
        PrimeSabaccActive = false;
        MarkdownActive = false;
        MajorFraudActive = false;
        CookTheBooksActive = false;
    }
    public bool AddParticipant(Player player)
    {
        if (Players.Count >= 4 )
        {
            return false;
        }
        Players.Add(player);
        return true;
        
    }
    public void Reset()
    {
        BloodCards.Clear();
        SandCards.Clear();
        GenerateCards();
        SandCards = (Stack<NumberCard>)SandCards.Shuffle(); 
        BloodCards = (Stack<NumberCard>)BloodCards.Shuffle();
        Sabacc = 1;
        PrimeSabaccActive = false;
        MarkdownActive = false;
        MajorFraudActive = false;
        CookTheBooksActive = false;
        foreach(Player player in Players)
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
        if(!PlayerCanDraw(player))
            return false;
        
        bool freeDraw = player.CanDrawForFree;
        player.DrawnCard = BloodCards.Pop();
        player.CanDrawForFree = false;
        if (!freeDraw)
            player.SpendChips();
        return true;
    }

    public bool DrawSandCard(Player player)
    {
        if(!PlayerCanDraw(player))
            return false;
        
        bool freeDraw = player.CanDrawForFree;
        player.DrawnCard = SandCards.Pop();
        player.CanDrawForFree = false;
        if (!freeDraw)
            player.SpendChips();
        return true;
    }

    public bool DrawDiscardBloodCard(Player player)
    {
        if(!PlayerCanDraw(player))
            return false;
        bool freeDraw = player.CanDrawForFree;
        player.DrawnCard = FaceUpBloodCards.Pop();
        if(!freeDraw)
            player.SpendChips();
        player.CanDrawForFree = false;
        return true;
    }

    public bool DrawDiscardSandCard(Player player)
    {
        if(!PlayerCanDraw(player))
            return false;
        bool freeDraw = player.CanDrawForFree;
        player.DrawnCard = FaceUpSandCards.Pop();
        if(!freeDraw)
            player.SpendChips();
        player.CanDrawForFree = false;
        return true;
    }

    public bool RemovePlayer(int playerIndex)
    {
        DefeatedPlayers.Add(Players[playerIndex]);
        Players.Remove(Players[playerIndex]);
        return true;
    }

    public bool HandleShiftToken(int playerIndex, ShiftToken shiftToken, int targetPlayerIndex, int newSabaccNumber = 1)
    {
        Player player = Players[playerIndex];
        switch (shiftToken)
        {
            case ShiftToken.FreeDraw:
                HandleShiftFreeDrawToken(player);
                break;
            case ShiftToken.Refund:
                HandleShiftRefundToken(player);
                break;
            case ShiftToken.ExtraRefund:
                HandleShiftExtraRefundToken(player);
                break;
            case ShiftToken.GeneralTariff:
                HandleShiftGeneralTariffToken(playerIndex);
                break;
            case ShiftToken.TargetTariff:
                HandleShiftTargetTariffToken(playerIndex);
                break;
            case ShiftToken.Embargo:
                HandleShiftEmbargoToken(player, targetPlayerIndex);
                break;
            case ShiftToken.Markdown:
                HandleShiftMarkdownToken();
                break;
            case ShiftToken.Immunity:
                HandleShiftImmunityToken(player);
                break;
            case ShiftToken.GeneralAudit:
                HandleShiftGeneralAuditToken(playerIndex);
                break;
            case ShiftToken.TargetAudit:
                HandleShiftTargetAuditToken(player, targetPlayerIndex);
                break;
            case ShiftToken.MajorFraud:
                HandleShiftMajorFraudToken();
                break;
            case ShiftToken.Embezzlement:
                HandleShiftEmbezzlementToken(playerIndex);
                break;
            case ShiftToken.CookTheBooks:
                HandleShiftCookTheBooksToken();
                break;
            case ShiftToken.Exhaustion:
                HandleShiftExhaustionToken(targetPlayerIndex);
                break;
            case ShiftToken.DirectTransaction:
                HandleShiftDirectTransactionToken(player, targetPlayerIndex);
                break;
            case ShiftToken.PrimeSabacc:
                HandleShiftPrimeSabaccToken(newSabaccNumber);
                break;
            default:
                return false;
        }
        return false;
    }

    public void HandlePlayerInHandCardToMainHand(int playerIndex, bool wantToSwap)
    {
        Player player = Players[playerIndex];
        if (wantToSwap)
        {
            NumberCard? swappedCardFromPlayer = player.SwapInHandCardToMainHand();
            switch (swappedCardFromPlayer!.Family) {
                case Family.Blood:
                    FaceUpBloodCards.Push(swappedCardFromPlayer);
                    break;
                case Family.Sand:
                    FaceUpSandCards.Push(swappedCardFromPlayer);
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }
        else {
            switch (player.DrawnCard!.Family) {
                case Family.Blood:
                    FaceUpBloodCards.Push(player.DrawnCard);
                    break;
                case Family.Sand:
                    FaceUpSandCards.Push(player.DrawnCard);
                    break;
            }
        }
        player.DrawnCard = new NumberCard();
    }

    private void GenerateCards()
    {
        for (int i = 0; i < 3; i++)
        {
            for (int j = 1; j < 7; j++)
            {
                BloodCards.Push(new NumberCard() { Family = Family.Blood, Number = (Number)j });
                SandCards.Push(new NumberCard() { Family = Family.Sand, Number = (Number)j });
            }
            BloodCards.Push(new NumberCard() { Family = Family.Blood, Number = Number.Imposter });
            SandCards.Push(new NumberCard() { Family = Family.Sand, Number = Number.Imposter });
            
        }
        BloodCards.Push(new NumberCard() { Family = Family.Blood, Number = Number.Imposter });
        SandCards.Push(new NumberCard() { Family = Family.Sand, Number = Number.Imposter });
    }

    private bool PlayerCanDraw(Player player)
    {
        if (player.Chips <= 0 && !player.CanDrawForFree)
            return false;
        return true;
    }
    // Avoid the draw fee this turn
    private void HandleShiftFreeDrawToken(Player player)
    {
        player.CanDrawForFree = true;
    }
    // Retrieve 2 chips in play
    private bool HandleShiftRefundToken(Player player)
    {
        if (player.UsedChips < 1)
            return false;
        int chipsToReturn = 2;
        if (player.UsedChips == 1)
            chipsToReturn = 1;
        player.Chips += chipsToReturn;
        player.UsedChips -= chipsToReturn;
        return true;
    }
    // Retrieve 3 chips in play
    private bool HandleShiftExtraRefundToken(Player player)
    {
        if (player.UsedChips < 1)
            return false;
        int chipsToReturn = 2;
        if (player.UsedChips < 2)
            chipsToReturn = player.UsedChips;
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
            {
                Players[i].SpendChips();
            }
        }
    } 
    // Target player is taxed 2 chips
    private bool HandleShiftTargetTariffToken(int targetPlayerIndex)
    {
        if (Players[targetPlayerIndex].Immune) return false;
        Players[targetPlayerIndex].SpendChips();
        Players[targetPlayerIndex].SpendChips();
        return true;
    } 
    // Next player must stand
    private bool HandleShiftEmbargoToken(Player player, int targetPlayerIndex)
    {
        if (Players[targetPlayerIndex].Immune) return false;
        Players[targetPlayerIndex].MustStand = true;
        return true;
    } 
    // Set Sylop value to 0 until next reveal
    private void HandleShiftMarkdownToken()
    {
        MarkdownActive = true;
        
    }
    // Prevent Shift Token effects against you until next reveal
    private void HandleShiftImmunityToken(Player player)
    {
        player.Immune = true;
    }
    // Other players in stand are taxed 2 chips
    private void HandleShiftGeneralAuditToken(int playerIndex)
    {
        for (int i = 0; i < Players.Count; i++)
        {
            if (!Players[i].Immune && i != playerIndex && Players[i].StoodThisTurn)
            {
                Players[i].SpendChips();
                Players[i].SpendChips();
            }
        }
    }
    // Choose a player in Stand. They are taxed three chips.
    private bool HandleShiftTargetAuditToken(Player player, int targetPlayerIndex)
    {
        Player target =  Players[targetPlayerIndex];
        if (target.StoodThisTurn || target.Immune)
        {
            return false;
        }
        target.SpendChips();
        target.SpendChips();
        target.SpendChips();
        return true;
    }
    // Set Impostor value to 6 until next reveal
    private void HandleShiftMajorFraudToken()
    {
        MajorFraudActive = true;
    }
    // Take one chip from each player’s pot to your pot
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
    // Inverts Sabacc ranks until the next reveal (6/6 Sabacc is the best until next reveal)
    private void HandleShiftCookTheBooksToken()
    {
        CookTheBooksActive = true;
        Sabacc = 6;
    }
    // Choose a player. They must discard and draw a new hand
    private bool HandleShiftExhaustionToken(int targetPlayerIndex)
    {
        Player target = Players[targetPlayerIndex];
        if (target.Immune)
        {
            return false;
        }
        FaceUpBloodCards.Push(target.BloodCard);
        FaceUpSandCards.Push(target.SandCard);
        target.BloodCard = BloodCards.Pop();
        target.SandCard = SandCards.Pop();
        target.EvaluateMatchingPair();
        return true;
        
    } 
    // Choose a player. Trade hands with them.
    private bool HandleShiftDirectTransactionToken(Player player, int targetPlayerIndex)
    {
        Player target = Players[targetPlayerIndex];
        if (target.Immune)
            return false;
        (player.BloodCard, target.BloodCard) = (target.BloodCard, player.BloodCard);
        (player.SandCard, target.SandCard) = (target.SandCard, player.SandCard);
        player.EvaluateMatchingPair();
        target.EvaluateMatchingPair();
        return true;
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