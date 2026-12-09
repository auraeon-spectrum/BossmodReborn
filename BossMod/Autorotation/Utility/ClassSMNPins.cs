namespace BossMod.Autorotation;

// Cooldown Planner columns for Summoner actions that another rotation plugin executes.
// An entry placed on one of these tracks is attached to a state of the boss module like any other planner entry, so its timing follows the fight timeline.
// It is exported through the BossMod.Plan.GetUpcomingActions IPC (every non-default option maps to exactly one action, which is what that endpoint requires),
// and Rotation Solver Reborn, with "Let BossModReborn Cooldown Planner actions through" enabled, queues the action for the length of the entry.
// This module presses nothing itself.
public sealed class ClassSMNPins(RotationModuleManager manager, Actor player) : GenericUtility(manager, player)
{
    public enum Track { Primal, Demi, CrimsonCyclone, Slipstream, SearingLight }
    public enum PrimalOption { None, Titan, Garuda, Ifrit }
    public enum DemiOption { None, Bahamut, Phoenix, SolarBahamut }

    public static RotationModuleDefinition Definition()
    {
        var res = new RotationModuleDefinition("Pins: SMN (for Rotation Solver)", "Cooldown Planner columns for Summoner actions that Rotation Solver executes.\nPlace an entry where the action should be used; Rotation Solver queues it for the length of the entry. This module presses nothing itself.", "Utility for planner", "Aura Spectrum", RotationModuleQuality.Good, BitMask.Build((int)Class.SMN), 100);

        res.Define(Track.Primal).As<PrimalOption>("Primal", "Primal", 300)
            .AddOption(PrimalOption.None, "No pin")
            .AddOption(PrimalOption.Titan, "Summon Titan", 0, 0, ActionTargets.Hostile, 90)
            .AddOption(PrimalOption.Garuda, "Summon Garuda", 0, 0, ActionTargets.Hostile, 90)
            .AddOption(PrimalOption.Ifrit, "Summon Ifrit", 0, 0, ActionTargets.Hostile, 90)
            .AddAssociatedActions(SMN.AID.SummonTitan2, SMN.AID.SummonGaruda2, SMN.AID.SummonIfrit2);

        res.Define(Track.Demi).As<DemiOption>("Demi", "Demi", 290)
            .AddOption(DemiOption.None, "No pin")
            .AddOption(DemiOption.Bahamut, "Summon Bahamut", 60, 15, ActionTargets.Hostile, 70)
            .AddOption(DemiOption.Phoenix, "Summon Phoenix", 60, 15, ActionTargets.Hostile, 80)
            .AddOption(DemiOption.SolarBahamut, "Summon Solar Bahamut", 60, 15, ActionTargets.Hostile, 100)
            .AddAssociatedActions(SMN.AID.SummonBahamut, SMN.AID.SummonPhoenix, SMN.AID.SummonSolarBahamut);

        DefineSimpleConfig(res, Track.CrimsonCyclone, "CrimsonCyclone", "Cyclone", 280, SMN.AID.CrimsonCyclone);
        DefineSimpleConfig(res, Track.Slipstream, "Slipstream", "Slipstream", 270, SMN.AID.Slipstream);
        DefineSimpleConfig(res, Track.SearingLight, "SearingLight", "Searing L.", 260, SMN.AID.SearingLight, 20);

        return res;
    }

    public override void Execute(StrategyValues strategy, Actor? primaryTarget, float estimatedAnimLockDelay, bool isMoving) { }
}
