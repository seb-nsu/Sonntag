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
    public const string BridgeCollapse = "bridge.collapse";

    public const string Defect = "defekt";
    public const string Wet = "nass";

    public static IReadOnlyList<string> All { get; } =
    [
        DayStart, CallApplies, Depart, Enter, Leave, Arrive, SkipPlan, BusDeparts, Board, Missed, ItemFails, ItemState,
        ItemLost, PetLoose, PetWater, PetSelfRescue, OwnerSearch, HelpStart, HelpEnd,
        BusArrives, Stranded, SelfRepair, PickUp, SendBack, TooLate, BridgeCollapse,
    ];
}
