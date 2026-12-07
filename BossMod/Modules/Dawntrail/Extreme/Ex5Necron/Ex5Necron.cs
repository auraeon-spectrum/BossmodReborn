namespace BossMod.Dawntrail.Extreme.Ex5Necron;

sealed class Intermission(BossModule module) : BossComponent(module)
{
    public bool Started;

    public override void OnEventDirectorUpdate(uint updateID, uint param1, uint param2, uint param3, uint param4)
    {
        if (param2 == default && updateID == 0x8000000C)
        {
            Started = true;
        }
    }
}

// The tanks carry the two cones to the north corners while everyone else stays in the middle. 50 Japanese Summoner kills (132 casts): the Summoner
// is 1.8 from the centre 4s into the cast and stays there, the tanks are 21 out by then, and a cone hit the Summoner 5 times.
// Avoiding the cone from the start of the cast runs from something that is about to be carried away (in the recorded pulls the character was
// 8-9 from the party two seconds in, alone). So a non-tank only avoids a cone during its last 1.5s, when it still points at the party only if
// the tank did not move.
sealed class BlueShockwave(BossModule module) : Components.TankSwap(module, (uint)AID.BlueShockwaveVisual1, (uint)AID.BlueShockwave, (uint)AID.BlueShockwave, 1.2d, 5.2d, new AOEShapeCone(100f, 50f.Degrees()))
{
    private const double LateDodge = 1.5d;

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Ex5Game8.Config.TankbusterLateGame8 && actor.Role != Role.Tank && CurrentBaits.Count != 0 && CurrentBaits.Ref(0).Activation > WorldState.FutureTime(LateDodge))
        {
            return;
        }
        base.AddAIHints(slot, actor, assignment, hints);
    }
}
sealed class ChokingGrasp(BossModule module) : Components.SimpleAOEGroups(module, [(uint)AID.ChokingGraspAOE1, (uint)AID.ChokingGraspAOE2], Rect)
{
    public static readonly AOEShapeRect Rect = new(24f, 3f);
}

sealed class CircleOfLives(BossModule module) : Components.SimpleAOEs(module, (uint)AID.CircleOfLives, new AOEShapeDonut(3f, 50f), 1);

[ModuleInfo(BossModuleInfo.Maturity.Verified, Contributors = "The Combat Reborn Team (Malediktus)", PrimaryActorOID = (uint)OID.Necron, GroupType = BossModuleInfo.GroupType.CFC, GroupID = 1062u, NameID = 14093u, PlanLevel = 100)]
public sealed class Ex5Necron(WorldState ws, Actor primary) : Trial.T05Necron.Necron(ws, primary);
