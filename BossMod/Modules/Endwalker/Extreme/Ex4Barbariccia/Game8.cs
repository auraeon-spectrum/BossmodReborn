namespace BossMod.Endwalker.Extreme.Ex4Barbariccia;

[ConfigDisplay(Order = 0x0E4, Parent = typeof(EndwalkerConfig))]
public sealed class Ex4BarbaricciaConfig : ConfigNode
{
    [PropertyDisplay("Game8 spots (Japanese party finder)", tooltip: "Pair stacks (Upbraid): MT+D3 north, H1+D1 west, H2+D4 east, ST+D2 south, and nobody joins another pair's stack. Hair Flay circles and Hair Spray (boss in the middle): the eight clock spots. Bold Boulder: MT north-west, ST north-east, everyone else stacks south of the middle. Taken from the party macro only, not measured in logs. Needs party roles to be assigned.")]
    public bool Game8Assignments = true;
}

// Game8 macro for Extreme Barbariccia (game8.jp/ff14/477950, Hamukatsu with changes). Distances are chosen, not measured.
// Not covered: the line-up at the wall for Hair Raid (boss-relative), the Playstation markers, both Curling Irons, the four puddles.
sealed class BarbaricciaGame8(BossModule module) : BossComponent(module)
{
    private static readonly Ex4BarbaricciaConfig _config = Service.Config.Get<Ex4BarbaricciaConfig>();
    private static readonly PartyRolesConfig _roles = Service.Config.Get<PartyRolesConfig>();

    public override void Update()
    {
        if (_config.Game8Assignments && Module.FindComponent<HairFlayUpbraid>() is { } pairs)
        {
            Game8Layout.RestrictStacks(Module, pairs.Stacks, _roles, Game8Layout.CrossPair);
        }
    }

    private static bool Spreading(List<Components.GenericStackSpread.Spread> spreads, Actor actor)
    {
        foreach (var s in spreads)
        {
            if (s.Target == actor)
            {
                return true;
            }
        }
        return false;
    }

    private WPos? Spot(Actor actor, PartyRolesConfig.Assignment a)
    {
        if (!_config.Game8Assignments || a == PartyRolesConfig.Assignment.Unassigned)
        {
            return null;
        }
        var c = Arena.Center;
        if (Module.FindComponent<HairFlayUpbraid>() is { } flay)
        {
            if (Spreading(flay.Spreads, actor))
            {
                return Game8Layout.Clock(c, a, 15f); // radius 10 circles: clock spots at 15 are 11.5 apart
            }
            if (flay.Stacks.Count != 0)
            {
                return c + 12f * Game8Layout.Bearing(Game8Layout.CrossPairBearing(a));
            }
        }
        if (Module.FindComponent<BoldBoulderTrample>() is { } boulder && (boulder.Spreads.Count != 0 || boulder.Stacks.Count != 0))
        {
            if (Spreading(boulder.Spreads, actor))
            {
                return a switch
                {
                    PartyRolesConfig.Assignment.MT => c + 17.5f * Game8Layout.Bearing(315f),
                    PartyRolesConfig.Assignment.OT => c + 17.5f * Game8Layout.Bearing(45f),
                    _ => null
                };
            }
            return c + new WDir(0f, 8f);
        }
        if (Module.FindComponent<HairSprayDeadlyTwist>() is { } spray && spray.Spreads.Count != 0 && (Module.PrimaryActor.Position - c).LengthSq() < 36f)
        {
            return Game8Layout.Clock(c, a, 9f); // radius 5 circles, boss in the middle; at the wall the macro lines up boss-relative instead
        }
        return null;
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Spot(actor, assignment) is WPos spot)
        {
            hints.GoalZones.Add(AIHints.GoalProximity(spot, 30f, 20f));
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (Spot(pc, _roles[Raid.Members[pcSlot].ContentId]) is WPos spot)
        {
            Arena.ZoneCircleOutline(spot, 1f, Colors.Safe);
        }
    }
}
