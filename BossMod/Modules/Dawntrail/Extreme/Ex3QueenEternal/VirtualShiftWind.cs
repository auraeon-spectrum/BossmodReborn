namespace BossMod.Dawntrail.Extreme.Ex3QueenEternal;

sealed class Aeroquell(BossModule module) : Components.StackWithCastTargets(module, (uint)AID.Aeroquell, 5f, 4)
{
    // Game8: the two healers are targeted; MT/H1/M1/R1 stack north-west, OT/H2/M2/R2 south-east (same in 7 of 7 Japanese kills)
    private WPos? Game8Spot(PartyRolesConfig.Assignment assignment)
    {
        if (!EarthGame8.Config.WindStacksGame8 || Stacks.Count == 0)
        {
            return null;
        }
        var side = EarthGame8.Side(assignment);
        return side < 0 ? new(95f, 88.5f) : side > 0 ? new(105f, 96.5f) : null;
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        if (Game8Spot(assignment) is WPos spot)
        {
            hints.AddForbiddenZone(new SDInvertedCircle(spot, 1f), Stacks[0].Activation);
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        base.DrawArenaForeground(pcSlot, pc);
        if (Game8Spot(EarthGame8.Roles[Raid.Members[pcSlot].ContentId]) is WPos spot)
        {
            Arena.ZoneCircleOutline(spot, 1f, Colors.Safe);
        }
    }
}
sealed class AeroquellTwister(BossModule module) : Components.Voidzone(module, 5f, GetTwister)
{
    private static List<Actor> GetTwister(BossModule module) => module.Enemies((uint)OID.Twister);
}
sealed class MissingLink(BossModule module) : Components.Chains(module, (uint)TetherID.MissingLink, default, 25f);

sealed class WindOfChange(BossModule module) : Components.GenericKnockback(module, (uint)AID.WindOfChange)
{
    private readonly Angle[] _directions = new Angle[PartyState.MaxPartySize];
    private DateTime _activation;

    public override ReadOnlySpan<Knockback> ActiveKnockbacks(int slot, Actor actor)
    {
        if (_directions[slot] != default)
        {
            return new Knockback[1] { new(actor.Position, 20f, _activation, null, _directions[slot], Kind.DirForward, ignoreImmunes: true) };
        }
        return [];
    }

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        var dir = status.ID switch
        {
            (uint)SID.WestWindOfChange => 90f.Degrees(),
            (uint)SID.EastWindOfChange => -90f.Degrees(),
            _ => default
        };
        if (dir != default && Raid.FindSlot(actor.InstanceID) is var slot && slot >= 0)
        {
            _directions[slot] = dir;
            _activation = status.ExpireAt;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == WatchedAction)
        {
            ++NumCasts;
            if (Raid.FindSlot(spell.MainTargetID) is var slot && slot >= 0)
            {
                _directions[slot] = default;
            }
        }
    }
}
