namespace BossMod.Dawntrail.Extreme.Ex7Doomtrain;

[ConfigDisplay(Order = 0x170, Parent = typeof(DawntrailConfig))]
public sealed class Ex7DoomtrainConfig : ConfigNode
{
    [PropertyDisplay("Game8 assignments (Japanese party finder)", tooltip: "Dead Man's Overdraught spread: two columns, MT group west and ST group east, rows from the front of the car: tanks, melee, healers, ranged. Partner stacks: tank with their melee at the front, healer with their ranged at the back (D3 back-left, D4 back-right). Intermission stacks: both ranged north-east, both melee south-west. Measured in 15 Japanese kills with one Summoner. Needs party roles to be assigned.")]
    public bool Game8Assignments = true;
}

// Game8 macro for Extreme Doomtrain (game8.jp/ff14/750586); spots measured in 15 Japanese kills with one Summoner, relative to the centre of the car.
//   spread (Plasma)                 tanks (+-4, -13.5), melee (+-5.5, -4), healers (+-6, +6), physical ranged (-6, +14) 27/30, Summoner (+5.3, +14.4) 24/30
//   partner stacks (Hyperexplosive) tank + melee in the front half 52/56, healer + physical ranged (-5, +10) 29/30, healer + Summoner (+5, +10) 27/30
//   intermission stacks (Aetherosote) Summoner and physical ranged with one healer at (+5, -5) 25/30, both melee with the other healer near (-1, +2)
// These are preferences only: knockbacks, beams and the stack/spread rules of the module still decide what is allowed.
// Own pull 2026-12-12 01:50 (Bard, R1), three deaths:
//   01:51:24 the spread spot (94, 114) was shown during the Dead Man's Windpipe cast; it is 1.2 west of the crate, so the pull took the
//            character to the front of the car, into the Blastpipe, and the spread finished it.
//   01:52:04 partner stacks in car 2: the soft spot lost to the stock "join any stack" logic, which led east; two stacks hit it.
//   01:53:48 three intermission spreads (no spot: the 50 kills below disagree on where the ranged stand there).
// 50 Japanese kills with one physical ranged, relative to the car centre:
//   just before the pull          car 1 (-3.4, +10.6) 48/50, car 2 about (-4.0, +8.9): right behind the crate, which stops the pull
//   spread                        car 1 (-5.5, +14.3) 24/28 after the push, (-4.4, +13.4) 20/22 after the pull; car 2 (-7.5, +14) 43/50
//   partner stack                 after the pull (-4.9, +9.9) 27/28 car 1, (-4.0, +9.1) car 2; after the push at the back wall (-5.1, +13.9)
sealed class DoomtrainGame8(BossModule module) : BossComponent(module)
{
    private static readonly Ex7DoomtrainConfig _config = Service.Config.Get<Ex7DoomtrainConfig>();
    private static readonly PartyRolesConfig _roles = Service.Config.Get<PartyRolesConfig>();
    private bool _afterPull; // the last knockback was the pull (Dead Man's Windpipe), not the push (Dead Man's Express)
    private DateTime _pullAt;

    public override bool KeepOnPhaseChange => true;

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        switch (spell.Action.ID)
        {
            case (uint)AID.DeadMansExpress:
                _afterPull = false;
                break;
            case (uint)AID.DeadMansWindpipeVisual:
                // the boss's own cast starts 2s before the helper's; the spread/stack is announced then, and its spot is not behind the crate
                _afterPull = true;
                _pullAt = WorldState.FutureTime(9.1d);
                break;
            case (uint)AID.DeadMansWindpipe:
                _afterPull = true;
                _pullAt = Module.CastFinishAt(spell);
                break;
        }
    }

    private uint Car => Module.FindComponent<ArenaChanges>()?.Car ?? 0u;

    private WDir SpreadOffset(PartyRolesConfig.Assignment a, uint car) => a switch
    {
        PartyRolesConfig.Assignment.MT => new(-4f, -13.5f),
        PartyRolesConfig.Assignment.OT => new(4f, -13.5f),
        PartyRolesConfig.Assignment.M1 => new(-5.5f, -4f),
        PartyRolesConfig.Assignment.M2 => new(5.5f, -4f),
        PartyRolesConfig.Assignment.H1 => new(-6f, 5.8f),
        PartyRolesConfig.Assignment.H2 => new(6f, 5.8f),
        PartyRolesConfig.Assignment.R1 => car == 2u ? new(-7.5f, 14f) : car == 1u ? (_afterPull ? new(-4.4f, 13.4f) : new(-5.5f, 14.3f)) : new(-6f, 14.2f),
        _ => new(5.3f, 14.4f)
    };

    private WDir StackOffset(PartyRolesConfig.Assignment a, uint car) => a switch
    {
        PartyRolesConfig.Assignment.MT or PartyRolesConfig.Assignment.M1 => new(-4.5f, -4.5f),
        PartyRolesConfig.Assignment.OT or PartyRolesConfig.Assignment.M2 => new(4.5f, -4.5f),
        PartyRolesConfig.Assignment.R1 => _afterPull ? (car == 2u ? new(-4f, 9.1f) : new(-4.9f, 9.9f)) : (car == 2u ? new(-4.5f, 13f) : new(-5.1f, 13.9f)),
        PartyRolesConfig.Assignment.H1 => new(-5f, 10f),
        _ => new(5f, 10f)
    };

    private (WPos pos, bool hard)? Spot(PartyRolesConfig.Assignment a)
    {
        if (!_config.Game8Assignments || a == PartyRolesConfig.Assignment.Unassigned)
        {
            return null;
        }
        var c = Arena.Center;
        var car = Car;
        if (WorldState.CurrentTime < _pullAt)
        {
            // the pull is coming: only the crate matters. Everyone else is left to the knockback logic, which knows the crates.
            return a == PartyRolesConfig.Assignment.R1 && car is 1u or 2u ? (c + (car == 1u ? new WDir(-3.4f, 10.6f) : new WDir(-4f, 8.9f)), true) : null;
        }
        var overdraught = Module.FindComponent<DeadMansOverdraught>();
        if (overdraught != null)
        {
            if (overdraught.Spreads.Count != 0)
            {
                return (c + SpreadOffset(a, car), false);
            }
            if (overdraught.Stacks.Count != 0)
            {
                return (c + StackOffset(a, car), false);
            }
        }
        var intermission = Module.FindComponent<AetherocharAetherosote>();
        if (intermission != null && intermission.Stacks.Count != 0)
        {
            return a switch
            {
                PartyRolesConfig.Assignment.R1 or PartyRolesConfig.Assignment.R2 => (c + new WDir(4.9f, -5.2f), false),
                PartyRolesConfig.Assignment.M1 or PartyRolesConfig.Assignment.M2 => (c + new WDir(-1.1f, 2.2f), false),
                _ => null
            };
        }
        return null;
    }

    // which of the partner stacks belongs to this DPS: the tank (melee) or healer (ranged) standing nearest to the DPS's own stack spot
    private int OwnStack(Span<Components.GenericStackSpread.Stack> stacks, PartyRolesConfig.Assignment a, uint car)
    {
        var melee = a is PartyRolesConfig.Assignment.M1 or PartyRolesConfig.Assignment.M2;
        var spot = Arena.Center + StackOffset(a, car);
        var best = -1;
        var bestDist = float.MaxValue;
        for (var i = 0; i < stacks.Length; ++i)
        {
            var t = stacks[i].Target;
            if ((t.Role == Role.Tank) != melee)
            {
                continue;
            }
            var d = (t.Position - spot).LengthSq();
            if (d < bestDist)
            {
                bestDist = d;
                best = i;
            }
        }
        return best;
    }

    public override void Update()
    {
        var overdraught = Module.FindComponent<DeadMansOverdraught>();
        if (!_config.Game8Assignments || overdraught == null || overdraught.Stacks.Count == 0)
        {
            return;
        }
        var assignments = _roles.AssignmentsPerSlot(WorldState.Party);
        if (assignments.Length != PartyState.MaxPartySize)
        {
            return;
        }
        var car = Car;
        var stacks = CollectionsMarshal.AsSpan(overdraught.Stacks);
        for (var i = 0; i < stacks.Length; ++i)
        {
            BitMask forbidden = default;
            for (var slot = 0; slot < assignments.Length; ++slot)
            {
                var p = Raid[slot];
                if (p == null || p == stacks[i].Target)
                {
                    continue;
                }
                var a = assignments[slot];
                var dps = a is PartyRolesConfig.Assignment.M1 or PartyRolesConfig.Assignment.M2 or PartyRolesConfig.Assignment.R1 or PartyRolesConfig.Assignment.R2;
                if (!dps)
                {
                    forbidden.Set(slot); // tanks and healers each carry their own stack
                }
                else if (OwnStack(stacks, a, car) is var own && own >= 0 && own != i)
                {
                    forbidden.Set(slot);
                }
            }
            stacks[i].ForbiddenPlayers = forbidden;
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Spot(assignment) is not { } spot)
        {
            return;
        }
        if (spot.hard)
        {
            hints.AddGoalSpot(spot.pos, 1f, _pullAt);
        }
        else
        {
            hints.GoalZones.Add(AIHints.GoalProximity(spot.pos, 30f, 20f));
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (Spot(_roles[Raid.Members[pcSlot].ContentId]) is { } spot)
        {
            Arena.ZoneCircleOutline(spot.pos, 1f, Colors.Safe);
        }
    }
}
