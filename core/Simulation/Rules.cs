namespace Sonntag.Core.Simulation;

/// <summary>Kennungen aller Regeln, die ein Ereignis erzeugen können. Zu jeder gibt es einen Text „ereignis.kennung“.</summary>
public static class Rules
{
    public const string DayStart = "day.start";
    public const string CallApplies = "call.apply";
    public const string Depart = "move.depart";
    public const string Enter = "move.enter";
    public const string Leave = "move.leave";
    public const string Arrive = "move.arrive";
    public const string SkipPlan = "plan.skip";
    public const string BusDeparts = "transit.depart";
    public const string Board = "transit.board";
    public const string Missed = "transit.missed";
    public const string ItemFails = "item.fail";
    public const string ItemState = "item.state";
    public const string ItemLost = "item.lose";
    public const string PetLoose = "pet.loose";
    public const string PetWater = "pet.water";
    public const string PetSelfRescue = "pet.selfrescue";
    public const string OwnerSearch = "owner.search";
    public const string HelpStart = "help.start";
    public const string HelpEnd = "help.end";
    public const string BusArrives = "transit.arrive";
    public const string Stranded = "owner.stranded";
    public const string SelfRepair = "owner.selfrepair";
    public const string PickUp = "delivery.pickup";
    public const string SendBack = "delivery.return";
    public const string TooLate = "appointment.missed";
    public const string WillWait = "appointment.wait";
    public const string ReportSearch = "report.search";
    public const string BagSwapped = "bag.swap";
    public const string BagOpened = "bag.open";
    public const string Meet = "meet.talk";
    public const string BagReturned = "bag.return";
    public const string ReportHanded = "report.handed";
    public const string ReportMissing = "report.missing";
    public const string RoadBlocked = "road.block";
    public const string Unloads = "road.unload";
    public const string BridgeClosed = "bridge.close";
    public const string BridgeRepaired = "bridge.repair";
    public const string ParadeStreet = "parade.street";
    public const string ParadeBridge = "parade.bridge";
    public const string ParadeCancelled = "parade.cancel";
    public const string BridgeHolds = "bridge.hold";
    public const string ChildPaints = "child.paint";
    public const string RehearsalFails = "rehearsal.fail";
    public const string RehearsalWorks = "rehearsal.good";
    public const string LetterArrives = "letter.deliver";
    public const string FestivalMoves = "festival.move";
    public const string ParadeMarket = "parade.market";
    public const string StallBreaks = "market.break";
    public const string OwnSlip = "own.slip";
    public const string OwnTicket = "own.ticket";
    public const string SupplyMissing = "supply.missing";
    public const string SupplyArranged = "supply.arranged";
    public const string SupplyArrives = "supply.good";
    public const string TrainWaits = "train.wait";
    public const string Detour = "bridge.detour";
    public const string PromiseArranged = "promise.arranged";
    public const string PromiseKept = "promise.kept";
    public const string PromiseMissed = "promise.missed";
    public const string RepairMissing = "repair.missing";
    public const string RepairDone = "repair.done";
    public const string BridgeCollapse = "bridge.collapse";

    public const string Defect = "defekt";
    public const string Wet = "nass";

    public static IReadOnlyList<string> All { get; } =
    [
        DayStart, CallApplies, Depart, Enter, Leave, Arrive, SkipPlan, BusDeparts, Board, Missed, ItemFails, ItemState,
        ItemLost, PetLoose, PetWater, PetSelfRescue, OwnerSearch, HelpStart, HelpEnd,
        BusArrives, Stranded, SelfRepair, PickUp, SendBack, TooLate, BridgeCollapse,
        BagSwapped, BagOpened, Meet, BagReturned, ReportHanded, ReportMissing, RoadBlocked, Unloads,
        BridgeClosed, BridgeRepaired, ParadeStreet, ParadeBridge, ParadeCancelled, BridgeHolds, ChildPaints,
        RehearsalFails, RehearsalWorks, LetterArrives, FestivalMoves, ParadeMarket, StallBreaks, OwnSlip, OwnTicket,
        SupplyMissing, SupplyArranged, SupplyArrives, TrainWaits, Detour, PromiseArranged, PromiseKept, PromiseMissed,
        RepairMissing, RepairDone, WillWait, ReportSearch,
    ];
}
