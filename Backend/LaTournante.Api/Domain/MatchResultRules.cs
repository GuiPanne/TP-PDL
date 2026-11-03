using LaTournante.Api.Domain.Entities;

namespace LaTournante.Api.Domain;

public static class MatchResultRules
{
    public static int? WinnerSlot(TournamentMatch match)
    {
        if (match.PlayerOneWon == true && match.PlayerTwoWon != true)
        {
            return 1;
        }

        if (match.PlayerTwoWon == true && match.PlayerOneWon != true)
        {
            return 2;
        }

        return null;
    }

    public static bool HasTwoPlayers(IReadOnlyList<MatchPlayer> players)
    {
        return players.Count == 2 &&
               players[0].Slot == 1 &&
               players[1].Slot == 2 &&
               players[0].UserId != players[1].UserId;
    }

    public static int SlotNumber(string slot)
    {
        return slot switch
        {
            "slot_1" => 1,
            "slot_2" => 2,
            _ => throw new InvalidOperationException($"Slot de destination inconnu : {slot}.")
        };
    }
}
