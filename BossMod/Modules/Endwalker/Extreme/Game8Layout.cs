namespace BossMod.Endwalker.Extreme;

// Shared pieces of the Game8 party macros for the Endwalker extremes. The same "basic spread" is used by Hydaelyn, Barbariccia,
// Rubicante and Golbez:   D3 MT D4 / H1 . H2 / D1 ST D2   (D1 = M1, D2 = M2, D3 = R1, D4 = R2).
// None of this could be measured: the kills of that era are archived on FF Logs. Distances are chosen so that the circles stay apart.
static class Game8Layout
{
    // direction for a compass bearing (0 north, 90 east)
    public static WDir Bearing(float compass) => (180f - compass).Degrees().ToDirection();

    public static float ClockBearing(PartyRolesConfig.Assignment a) => a switch
    {
        PartyRolesConfig.Assignment.MT => 0f,
        PartyRolesConfig.Assignment.R2 => 45f,
        PartyRolesConfig.Assignment.H2 => 90f,
        PartyRolesConfig.Assignment.M2 => 135f,
        PartyRolesConfig.Assignment.OT => 180f,
        PartyRolesConfig.Assignment.M1 => 225f,
        PartyRolesConfig.Assignment.H1 => 270f,
        _ => 315f
    };

    public static WPos Clock(WPos center, PartyRolesConfig.Assignment a, float radius) => center + radius * Bearing(ClockBearing(a));

    // MT group: MT, H1, D1, D3; ST group: ST, H2, D2, D4
    public static bool MTGroup(PartyRolesConfig.Assignment a) => a is PartyRolesConfig.Assignment.MT or PartyRolesConfig.Assignment.H1 or PartyRolesConfig.Assignment.M1 or PartyRolesConfig.Assignment.R1;

    public static bool SameGroup(PartyRolesConfig.Assignment a, PartyRolesConfig.Assignment b) => MTGroup(a) == MTGroup(b);

    // "cross" pairs: MT+D3 north, H1+D1 west, H2+D4 east, ST+D2 south
    public static float CrossPairBearing(PartyRolesConfig.Assignment a) => a switch
    {
        PartyRolesConfig.Assignment.MT or PartyRolesConfig.Assignment.R1 => 0f,
        PartyRolesConfig.Assignment.H2 or PartyRolesConfig.Assignment.R2 => 90f,
        PartyRolesConfig.Assignment.OT or PartyRolesConfig.Assignment.M2 => 180f,
        _ => 270f
    };

    public static bool CrossPair(PartyRolesConfig.Assignment a, PartyRolesConfig.Assignment b) => CrossPairBearing(a) == CrossPairBearing(b);

    // "melee and ranged" pairs: MT+D1, ST+D2, H1+D3, H2+D4
    public static int RolePair(PartyRolesConfig.Assignment a) => a switch
    {
        PartyRolesConfig.Assignment.MT or PartyRolesConfig.Assignment.M1 => 0,
        PartyRolesConfig.Assignment.OT or PartyRolesConfig.Assignment.M2 => 1,
        PartyRolesConfig.Assignment.H1 or PartyRolesConfig.Assignment.R1 => 2,
        _ => 3
    };

    public static bool SameRolePair(PartyRolesConfig.Assignment a, PartyRolesConfig.Assignment b) => RolePair(a) == RolePair(b);

    // Keeps every player out of the stacks that are not theirs: a stack stays open to a player only if allowed(target's role, player's role).
    // Does nothing unless all eight roles are assigned, or if the rule would leave someone who carries no stack without any stack to join
    // (for example when both players of a pair were targeted): the stock "join any stack" logic is better than a marker on no stack at all.
    public static void RestrictStacks(BossModule module, List<Components.GenericStackSpread.Stack> list, PartyRolesConfig roles, Func<PartyRolesConfig.Assignment, PartyRolesConfig.Assignment, bool> allowed)
    {
        var stacks = CollectionsMarshal.AsSpan(list);
        if (stacks.Length == 0)
        {
            return;
        }
        var assignments = roles.AssignmentsPerSlot(module.WorldState.Party);
        if (assignments.Length != PartyState.MaxPartySize)
        {
            return;
        }
        Span<BitMask> masks = stackalloc BitMask[stacks.Length];
        BitMask targets = default;
        BitMask placed = default;
        for (var i = 0; i < stacks.Length; ++i)
        {
            var targetSlot = module.Raid.FindSlot(stacks[i].Target.InstanceID);
            if (targetSlot < 0 || targetSlot >= assignments.Length)
            {
                return;
            }
            targets.Set(targetSlot);
            for (var slot = 0; slot < assignments.Length; ++slot)
            {
                if (slot == targetSlot)
                {
                    continue;
                }
                if (allowed(assignments[targetSlot], assignments[slot]))
                {
                    placed.Set(slot);
                }
                else
                {
                    masks[i].Set(slot);
                }
            }
        }
        for (var slot = 0; slot < assignments.Length; ++slot)
        {
            if (module.Raid[slot] != null && !targets[slot] && !placed[slot])
            {
                for (var i = 0; i < stacks.Length; ++i)
                {
                    stacks[i].ForbiddenPlayers = default;
                }
                return;
            }
        }
        for (var i = 0; i < stacks.Length; ++i)
        {
            stacks[i].ForbiddenPlayers = masks[i];
        }
    }
}
