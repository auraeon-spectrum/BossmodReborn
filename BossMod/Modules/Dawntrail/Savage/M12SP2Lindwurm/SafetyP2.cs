namespace BossMod.Dawntrail.Savage.M12S2Lindwurm;

// The arena is a disc of radius 20 with a death wall and nothing to stop a fall; during Idyllic Dream it is two discs of radius 10.
// Pathfinding treats the rim cells as ordinary floor. In another fight a character that was left with no safe cell took a rim cell,
// overshot it by 0.07 and fell. In 70 Japanese kills 0.35% of all position samples are within 0.5 of the rim, so that strip is
// always forbidden for the AI.
sealed class EdgeGuardP2(BossModule module) : BossComponent(module)
{
    private static readonly SDInvertedCircle _disc = new(new WPos(100f, 100f), 19.5f);
    private static readonly SDOutsideOfUnion _platforms = new([new SDInvertedCircle(new WPos(86f, 100f), 9.5f), new SDInvertedCircle(new WPos(114f, 100f), 9.5f)]);

    public override bool KeepOnPhaseChange => true;

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
        => hints.AddForbiddenZone(Module.FindComponent<IdyllicDreamArena>() is { State: 1 } ? _platforms : _disc);
}

// Inside a wind tower: every spot from which the 23.5 knock (away from the middle of the tower) does not land at least 1.5 inside one
// of the two platforms. Outside the tower this zone forbids nothing.
sealed class SDWindTowerUnsafe(WPos tower, float distance) : ShapeDistance
{
    private static readonly WPos _west = new(86f, 100f);
    private static readonly WPos _east = new(114f, 100f);
    private const float TowerRadius = 3f;
    private const float LandingRadius = 8.5f;

    public override float Distance(in WPos p)
    {
        var off = p - tower;
        var len = off.Length();
        if (len > TowerRadius)
        {
            return len - TowerRadius;
        }
        if (len < 0.5f)
        {
            return -0.5f; // the direction of the knock is undefined in the very middle
        }
        var landing = p + distance / len * off;
        var miss = MathF.Min((landing - _west).Length(), (landing - _east).Length()) - LandingRadius;
        return miss > 0f ? -MathF.Min(miss, 1f) : MathF.Min(-miss, TowerRadius - len + 0.1f);
    }
}
