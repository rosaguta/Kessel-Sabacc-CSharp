using KesselSabacc.Protocol;
using RulesEngine;

namespace KesselSabacc.Server;

/// <summary>Turns the engine's state into what one player is allowed to see.</summary>
public static class GameStateViews
{
    public static GameStateView For(Game game, Dealer dealer, int playerId)
    {
        Player? self = dealer.FindPlayer(playerId);
        bool eliminated = self == null;
        self ??= dealer.DefeatedPlayers.First(p => p.Id == playerId);

        return new GameStateView
        {
            Round = game.CurrentRound,
            Turn = game.CurrentTurn,
            TurnsPerRound = Game.TurnsPerRound,
            Phase = game.CurrentPhase,
            ActivePlayerId = game.ActivePlayer.Id,
            Sabacc = dealer.Sabacc,
            BloodDeckCount = dealer.BloodCards.Count,
            SandDeckCount = dealer.SandCards.Count,
            FaceUpBloodCard = dealer.FaceUpBloodCards.TryPeek(out NumberCard? blood) ? blood : null,
            FaceUpSandCard = dealer.FaceUpSandCards.TryPeek(out NumberCard? sand) ? sand : null,
            You = new PlayerView
            {
                Id = self.Id,
                IsEliminated = eliminated,
                BloodCard = self.BloodCard,
                SandCard = self.SandCard,
                DrawnCard = self.DrawnCard,
                Chips = self.Chips,
                UsedChips = self.UsedChips,
                ShiftTokens = [.. self.ShiftTokens],
                CanUseToken = self.CanUseToken,
                CanDrawForFree = self.CanDrawForFree,
                MustStand = self.MustStand,
                Immune = self.Immune,
                StoodThisTurn = self.StoodThisTurn,
            },
            Opponents = dealer.Players
                .Where(p => p.Id != playerId)
                .Select(p => new OpponentView
                {
                    Id = p.Id,
                    Chips = p.Chips,
                    UsedChips = p.UsedChips,
                    ShiftTokenCount = p.ShiftTokens.Count,
                    StoodThisTurn = p.StoodThisTurn,
                })
                .ToList(),
        };
    }
}
