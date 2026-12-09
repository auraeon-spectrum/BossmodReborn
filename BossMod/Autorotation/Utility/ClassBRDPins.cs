namespace BossMod.Autorotation;

// Cooldown Planner columns for Bard actions that another rotation plugin executes; see ClassSMNPins for how the entries reach Rotation Solver Reborn.
// This module presses nothing itself.
public sealed class ClassBRDPins(RotationModuleManager manager, Actor player) : GenericUtility(manager, player)
{
    public enum Track { Song, RagingStrikes, BattleVoice, RadiantFinale, Barrage }
    public enum SongOption { None, WanderersMinuet, MagesBallad, ArmysPaeon }

    public static RotationModuleDefinition Definition()
    {
        var res = new RotationModuleDefinition("Pins: BRD (for Rotation Solver)", "Cooldown Planner columns for Bard actions that Rotation Solver executes.\nPlace an entry where the action should be used; Rotation Solver queues it for the length of the entry. This module presses nothing itself.", "Utility for planner", "Aura Spectrum", RotationModuleQuality.Good, BitMask.Build((int)Class.BRD), 100);

        res.Define(Track.Song).As<SongOption>("Song", "Song", 300)
            .AddOption(SongOption.None, "No pin")
            .AddOption(SongOption.WanderersMinuet, "The Wanderer's Minuet", 120, 45, ActionTargets.Self, 52)
            .AddOption(SongOption.MagesBallad, "Mage's Ballad", 120, 45, ActionTargets.Self, 30)
            .AddOption(SongOption.ArmysPaeon, "Army's Paeon", 120, 45, ActionTargets.Self, 40)
            .AddAssociatedActions(BRD.AID.WanderersMinuet, BRD.AID.MagesBallad, BRD.AID.ArmysPaeon);

        DefineSimpleConfig(res, Track.RagingStrikes, "RagingStrikes", "Raging S.", 290, BRD.AID.RagingStrikes, 20);
        DefineSimpleConfig(res, Track.BattleVoice, "BattleVoice", "Battle V.", 280, BRD.AID.BattleVoice, 20);
        DefineSimpleConfig(res, Track.RadiantFinale, "RadiantFinale", "Radiant F.", 270, BRD.AID.RadiantFinale, 20);
        DefineSimpleConfig(res, Track.Barrage, "Barrage", "Barrage", 260, BRD.AID.Barrage);

        return res;
    }

    public override void Execute(StrategyValues strategy, Actor? primaryTarget, float estimatedAnimLockDelay, bool isMoving) { }
}
