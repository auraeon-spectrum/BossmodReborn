namespace BossMod.Dawntrail.Extreme.Ex5Necron;

sealed class MassMacabre(BossModule module) : Components.GenericTowers(module)
{
    private BitMask forbidden;
    private int numAdded;
    private DateTime _lineSeen;
    private DateTime _lineResolve;

    public override void Update()
    {
        // a route opens its next tower when the earlier one disappears, which happens outside the events that used to refresh the masks
        if (Towers.Count != 0 && Ex5Game8.MacabreAssignments(Module) != null)
        {
            UpdateTowers();
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        if (Ex5Game8.MacabreAssignments(Module) == null)
        {
            return;
        }
        if (_lineResolve != default && WorldState.CurrentTime >= _lineSeen.AddSeconds(1d) && Ex5Game8.MassMacabreWest(assignment) is bool west)
        {
            // forbid the other half by the time the line resolves and the arena splits
            hints.AddForbiddenZone(new SDHalfPlane(new(100f, 100f), new(west ? -1f : 1f, 0f)), _lineResolve);
        }

        // Each tower leaves a 4s vulnerability that ends just before the next wave can go off (2 at 6.5s -> gone 11.5s, wave two from 11.8s).
        // While it lasts the stock logic closes every tower to the player, but its "stay out" zones only start 23s after the towers appear, so
        // the character was free to drift into any of them: in a recorded pull it stood in tower 5 when that went off, was marked and made
        // vulnerable again, and tower 3 had to be covered by someone else. So a tower that is closed to the player is forbidden right away,
        // and while vulnerable the player waits beside the next tower on the route, as the Summoners in the logs do (4.4-4.7 from its centre
        // 2s before it goes off).
        var towers = CollectionsMarshal.AsSpan(Towers);
        var present = 0u;
        for (var i = 0; i < towers.Length; ++i)
        {
            if (towers[i].ActorID is >= 0x1Aul and <= 0x23ul)
            {
                present |= 1u << (int)(towers[i].ActorID - 0x1Aul);
            }
        }
        var next = Ex5Game8.NextMacabreTower(assignment, present);
        var soon = WorldState.FutureTime(1d);
        for (var i = 0; i < towers.Length; ++i)
        {
            ref readonly var t = ref towers[i];
            if (t.ForbiddenSoakers[slot])
            {
                hints.AddForbiddenZone(new SDCircle(t.Position, 3.3f), soon);
            }
            if (t.ActorID == next && forbidden[slot] && Ex5Game8.MacabreWaitSpot(next) is WPos wait)
            {
                hints.AddForbiddenZone(new SDInvertedCircle(t.Position, 6.5f), WorldState.FutureTime(3d));
                hints.GoalZones.Add(AIHints.GoalProximity(wait, 30f, 40f));
            }
        }
    }

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID is (uint)AID.MementoMori1 or (uint)AID.MementoMori2)
        {
            _lineSeen = WorldState.CurrentTime;
            _lineResolve = Module.CastFinishAt(spell);
        }
        if (spell.Action.ID == (uint)AID.MassMacabre)
        {
            AddTower(new(100f, 94f), 4, 0x1Cul, 6.1d);
            AddTower(new(100f, 106f), 4, 0x21ul, 6.1d);
            if (Service.Config.Get<Ex5NecronConfig>().MassMacabreGame8)
            {
                // Game8 / Japanese kills (6 of 6): tanks and melee take the north tower, healers and ranged the south one
                BitMask tanksAndMelee = default, healersAndRanged = default;
                foreach (var (slot, member) in Raid.WithSlot(true, true, true))
                {
                    if (member.Role is Role.Tank or Role.Melee)
                    {
                        tanksAndMelee.Set(slot);
                    }
                    else
                    {
                        healersAndRanged.Set(slot);
                    }
                }
                if (tanksAndMelee.NumSetBits() == 4 && healersAndRanged.NumSetBits() == 4)
                {
                    Towers.Ref(Towers.Count - 2).ForbiddenSoakers = healersAndRanged;
                    Towers.Ref(Towers.Count - 1).ForbiddenSoakers = tanksAndMelee;
                }
            }
        }
    }

    public override void OnCastFinished(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID is (uint)AID.MementoMori1 or (uint)AID.MementoMori2)
        {
            _lineResolve = default;
            var count = Towers.Count - 1;
            var max = count > 2 ? 2 : count;
            for (var i = max; i >= 0; --i)
            {
                ref var tower = ref Towers.Ref(i);
                if (tower.ActorID is 0x1Cul or 0x21ul)
                {
                    Towers.RemoveAt(i);
                }
            }
        }
    }

    private void AddTower(WPos pos, int soakers, ulong index, double delay) => Towers.Add(new(pos.Quantized(), 3f, soakers, soakers, activation: WorldState.FutureTime(delay), actorID: index));

    public override void OnMapEffect(byte index, uint state)
    {
        if (state == 0x00020001u && numAdded < 8) // if players leave a tower state 20001 triggers again, so we need a counter
        {
            (var pos, var minSoakers) = index switch
            {
                0x1A => (new WPos(91f, 88f), 3),
                0x1B => (new(109f, 88f), 3),
                0x1D => (new(85f, 97f), 2),
                0x1E => (new(115f, 97f), 2),
                0x1F => (new(85f, 103f), 2),
                0x20 => (new(115f, 103f), 2),
                0x22 => (new(91f, 112f), 3),
                0x23 => (new(109f, 112f), 3),
                _ => default
            };
            if (minSoakers != 0)
            {
                ++numAdded;
                AddTower(pos, minSoakers, index, 23d);
                UpdateTowers();
            }
        }
        else if (state == 0x00080004u)
        {
            var count = Towers.Count;
            var towers = CollectionsMarshal.AsSpan(Towers);
            var id = (ulong)index;
            for (var i = 0; i < count; ++i)
            {
                if (towers[i].ActorID == id)
                {
                    Towers.RemoveAt(i);
                    return;
                }
            }
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.MacabreMark)
        {
            var targets = CollectionsMarshal.AsSpan(spell.Targets);
            var len = targets.Length;

            for (var i = 0; i < len; ++i)
            {
                ref readonly var t = ref targets[i];
                forbidden.Set(Raid.FindSlot(t.ID));
            }

            UpdateTowers();

            var count = Towers.Count;
            var towers = CollectionsMarshal.AsSpan(Towers);
            var pos = caster.Position;
            for (var i = 0; i < count; ++i)
            {
                if (towers[i].Position.AlmostEqual(pos, 1f))
                {
                    Towers.RemoveAt(i);
                    return;
                }
            }
        }
    }

    public override void OnStatusLose(Actor actor, ref ActorStatus status)
    {
        if (status.ID == (uint)SID.MagicVulnerabilityUp && Raid.FindSlot(actor.InstanceID) is var slot)
        {
            forbidden.Clear(slot);
            UpdateTowers();
        }
    }

    private void UpdateTowers()
    {
        var count = Towers.Count;
        var towers = CollectionsMarshal.AsSpan(Towers);
        var assignments = Ex5Game8.MacabreAssignments(Module);
        var present = 0u;
        for (var i = 0; i < count; ++i)
        {
            if (towers[i].ActorID is >= 0x1Aul and <= 0x23ul)
            {
                present |= 1u << (int)(towers[i].ActorID - 0x1Aul);
            }
        }

        for (var i = 0; i < count; ++i)
        {
            ref var tower = ref towers[i];
            if (assignments == null && tower.ActorID is 0x1Cul or 0x21ul)
            {
                continue; // without party roles the first two towers keep their split by job
            }
            tower.ForbiddenSoakers = forbidden | Ex5Game8.MassMacabreRouteMask(assignments, tower.ActorID, present);
        }
    }
}
