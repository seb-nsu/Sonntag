namespace Sonntag.Core.Clues;

using Sonntag.Core.Items;
using Sonntag.Core.Plans;
using Sonntag.Core.Simulation;

public enum ClueKind
{
    Owner,
    Time,
    Place,
    Cause,
}

/// <param name="TextKey">Schlüssel in texts.csv.</param>
/// <param name="EventId">Ereignis, aus dem die Spur stammt.</param>
/// <param name="Card">Hinweiskarte, wenn die Spur eindeutig ist. Sonst ist sie nur eine Notiz.</param>
/// <param name="Terms">Begriffe, die der Spieler damit im Notizbuch einsetzen kann.</param>
public sealed record Clue(
    ClueKind Kind, string TextKey, IReadOnlyList<string> Args, int EventId, ClueCard? Card, IReadOnlyList<string> Terms);

/// <summary>Leitet Spuren aus dem Verlustereignis und seinen Ursachen ab. Behauptet nichts, was nicht im Protokoll steht.</summary>
public static class ClueBuilder
{
    public static IReadOnlyList<Clue> Build(DayResult day, Loss loss)
    {
        var town = day.Town;
        var kind = town.Kind(loss.Item.Item);
        var lost = day.Log[loss.EventId];
        var ancestry = day.Log.Ancestry(loss.EventId);
        var clues = new List<Clue>();
        if (town.Chains.Select(c => c.Own).OfType<Own>().FirstOrDefault(o => o.Slip.Id == loss.Item.Id || o.Ticket.Id == loss.Item.Id) is { } own)
        {
            return OwnClues(own, loss, lost.CauseIds[0]);
        }

        foreach (var (mark, value) in loss.Item.Marks.OrderBy(m => m.Key, StringComparer.Ordinal))
        {
            clues.Add(FromMark(ClueKind.Owner, $"{mark}:{value}", lost.Id));
        }

        var wet = day.Log.Events.FirstOrDefault(e =>
            e.RuleId == Rules.ItemState && e.ItemId == loss.Item.Id && e.State == Rules.Wet && e.Minute <= loss.Minute);
        if (wet is not null)
        {
            clues.Add(kind.StopsWhenWet
                ? AtTime($"spur.stehen.{kind.Key}", [Clock.Format(wet.Minute)], wet.Minute, wet.Id)
                : new Clue(ClueKind.Cause, "spur.nass", [], wet.Id, null, []));
        }

        var missed = ancestry.FirstOrDefault(e => e.RuleId == Rules.Missed);
        if (kind.Ticket && missed is not null)
        {
            var bus = day.Log.Events.First(e => missed.CauseIds.Contains(e.Id) && e.RuleId == Rules.BusDeparts);
            var line = town.Lines.First(l => l.Driver == bus.ActorId);
            clues.Add(AtTime("spur.abfahrt", [line.Number, Clock.Format(missed.Minute)], missed.Minute, missed.Id));
            clues.Add(new Clue(ClueKind.Cause, "spur.nicht_entwertet", [], missed.Id, null, []));
        }

        if (kind.Logs is not null && ancestry.FirstOrDefault(e => e.RuleId == kind.Logs) is { } logged)
        {
            // Ein Termin nennt seine eigene Uhrzeit, alles andere die Minute, in der es geschah.
            var minute = Clock.TryParse(logged.State ?? "", out var due) ? due : logged.Minute;
            clues.Add(AtTime($"spur.zeit.{kind.Key}", [Clock.Format(minute)], minute, logged.Id));
        }

        if (kind.Reason is not null && ancestry.FirstOrDefault(e => e.RuleId == kind.Reason) is { } reason)
        {
            var signer = kind.Signed ? new ClueCard(CardKind.Person, town.Resident(reason.ActorId).Key) : null;
            clues.Add(new Clue(ClueKind.Cause, $"spur.grund.{kind.Key}", [], reason.Id, signer, signer is null ? [] : [signer.Value]));
        }

        if (town.Place(lost.PlaceId).Spots.FirstOrDefault(s => s.Id == lost.SpotId)?.Residue is { } residue)
        {
            var where = town.WhereIsResidue(residue);
            clues.Add(where is [var only]
                ? new Clue(ClueKind.Place, $"spur.{residue}", [], lost.Id, new ClueCard(CardKind.Place, only.Place.Key), [only.Place.Key, only.Spot.Key])
                : new Clue(ClueKind.Place, $"spur.{residue}", [], lost.Id, null, []));
        }

        // Nur wer das Tier im Moment des Verlusts anfasst, trägt seine Haare. Das eigene Halsband verrät nichts Neues.
        foreach (var help in lost.CauseIds.Select(id => day.Log[id]).Where(e => e.RuleId == Rules.HelpEnd))
        {
            foreach (var animal in town.Animals.Where(a => help.OtherActorIds.Contains(a.Id)))
            {
                clues.AddRange(animal.Marks.Where(m => m.StartsWith("haare:", StringComparison.Ordinal))
                    .Select(m => FromMark(ClueKind.Cause, m, help.Id)));
            }
        }

        var torn = ancestry.FirstOrDefault(e => e.RuleId == Rules.ItemFails && e.State == kind.TiedTo);
        if (kind.TiedTo is not null && torn is not null)
        {
            clues.Add(new Clue(ClueKind.Cause, $"spur.rest.{kind.TiedTo}", [], torn.Id,
                new ClueCard(CardKind.Item, kind.TiedTo), [kind.TiedTo, $"{kind.TiedTo}_gerissen"]));
        }

        return Limit(clues, town.Balance.MaxClues);

        Clue FromMark(ClueKind clueKind, string mark, int eventId)
        {
            var parts = mark.Split(':', 2);
            var who = town.WhoHasMark(mark);
            var card = who.Count == 1 ? new ClueCard(CardKind.Person, who[0]) : null;
            return new Clue(clueKind, $"spur.{parts[0]}", [parts[1]], eventId, card, card is null ? [] : [card.Value]);
        }

        static Clue AtTime(string key, IReadOnlyList<string> args, int minute, int eventId) =>
            new(ClueKind.Time, key, args, eventId, new ClueCard(CardKind.Time, Clock.Format(minute)), [Clock.Format(minute)]);
    }

    /// <summary>Der eigene Zettel nennt keinen Namen. Wer am Ziel wartet, steht erst auf der Fahrkarte.</summary>
    private static IReadOnlyList<Clue> OwnClues(Own own, Loss loss, int eventId)
    {
        var time = Clock.Format(own.TrainAt);
        var train = new Clue(ClueKind.Time, "spur.eigen.zug", [time], eventId, new ClueCard(CardKind.Time, time), [time]);
        return loss.Item.Id == own.Slip.Id
            ?
            [
                new(ClueKind.Owner, "spur.eigen.schrift", [], eventId, null, ["selbst"]),
                train,
                new(ClueKind.Time, "spur.eigen.datum", [], eventId, null, []),
                new(ClueKind.Place, "spur.eigen.schalter", [], eventId, new ClueCard(CardKind.Place, own.Place), [own.Place]),
                new(ClueKind.Cause, "spur.eigen.fahrt", [], eventId, new ClueCard(CardKind.Item, own.Ticket.Item), [own.Ticket.Item]),
            ]
            :
            [
                new(ClueKind.Owner, "spur.eigen.tochter", [], eventId, null, ["tochter"]),
                train,
                new(ClueKind.Cause, "spur.eigen.finder", [], eventId, null, []),
            ];
    }

    /// <summary>Je eine Spur jeder Art zuerst, dann Ursache vor Ort vor Zeit vor Besitz.</summary>
    private static IReadOnlyList<Clue> Limit(List<Clue> clues, int max)
    {
        var first = clues.GroupBy(c => c.Kind).Select(g => g.First()).ToList();
        var keep = first.Concat(clues.Except(first).OrderByDescending(c => c.Kind).ThenBy(c => c.EventId)).Take(max).ToHashSet();
        return [.. clues.Where(keep.Contains).OrderBy(c => c.Kind)];
    }
}
