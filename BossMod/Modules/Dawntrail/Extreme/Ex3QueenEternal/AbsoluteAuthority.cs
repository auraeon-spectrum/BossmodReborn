namespace BossMod.Dawntrail.Extreme.Ex3QueenEternal;

sealed class AbsoluteAuthorityPuddles(BossModule module) : Components.SimpleAOEs(module, (uint)AID.AbsoluteAuthorityPuddlesAOE, 8f);

sealed class AbsoluteAuthorityExpansionBoot(BossModule module) : Components.UniformStackSpread(module, 6f, 15f, 4) // TODO: verify falloff
{
    public int NumCasts;
    private readonly Ex3QueenEternalConfig _config = Service.Config.Get<Ex3QueenEternalConfig>();

    public override void OnStatusGain(Actor actor, ref ActorStatus status)
    {
        switch (status.ID)
        {
            case (uint)SID.AuthoritysExpansion:
                if (!_config.AbsoluteAuthorityIgnoreFlares || _config.AbsoluteAuthorityGame8)
                    AddSpread(actor, status.ExpireAt);
                break;
            case (uint)SID.AuthoritysBoot:
                AddStack(actor, status.ExpireAt);
                break;
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is (uint)AID.AbsoluteAuthorityExpansion or (uint)AID.AbsoluteAuthorityBoot)
        {
            ++NumCasts;
            Spreads.Clear();
            Stacks.Clear();
        }
    }

    // macro: D1/MT north-west, D2/ST north-east, D3/H1 south-west, D4/H2 south-east
    public static WPos PairCorner(PartyRolesConfig.Assignment a) => a switch
    {
        PartyRolesConfig.Assignment.M1 or PartyRolesConfig.Assignment.MT => new(87f, 87f),
        PartyRolesConfig.Assignment.M2 or PartyRolesConfig.Assignment.OT => new(113f, 87f),
        PartyRolesConfig.Assignment.R1 or PartyRolesConfig.Assignment.H1 => new(87f, 113f),
        PartyRolesConfig.Assignment.R2 or PartyRolesConfig.Assignment.H2 => new(113f, 113f),
        _ => default
    };

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        base.AddAIHints(slot, actor, assignment, hints);
        if (!_config.AbsoluteAuthorityGame8)
        {
            return;
        }
        // The spread zones already push a flare away from everyone; this only picks the direction (own pair's corner).
        // Soft and late (last 5s), so the puddles before it are still dropped with the party.
        var corner = PairCorner(assignment);
        if (corner == default)
        {
            return;
        }
        var count = Spreads.Count;
        for (var i = 0; i < count; ++i)
        {
            if (Spreads[i].Target == actor && Spreads[i].Activation <= WorldState.FutureTime(5d))
            {
                hints.GoalZones.Add(AIHints.GoalProximity(corner, 30f, 30f));
                return;
            }
        }
    }
}

sealed class AbsoluteAuthorityHeel(BossModule module) : Components.GenericStackSpread(module)
{
    public int NumCasts;

    public override void OnEventIcon(Actor actor, uint iconID, ulong targetID)
    {
        if (iconID == (uint)IconID.AuthoritysHeel && Stacks.Count == 0)
            Stacks.Add(new(actor, 1.5f, 8, 8, activation: WorldState.FutureTime(5.1d)));
    }

    public override void Update()
    {
        if (Stacks.Count != 0 && Raid.Player() is Actor player)
        {
            var party = Raid.WithoutSlot(false, true, true);
            var len = party.Length;

            Actor? closestActor = null;
            var closestDistance = float.MaxValue;

            for (var i = 0; i < len; ++i)
            {
                var p = party[i];
                if (p == player)
                {
                    continue;
                }

                var dx = player.Position - p.Position;
                var dist = dx.LengthSq();

                if (dist < closestDistance)
                {
                    closestDistance = dist;
                    closestActor = p;
                }
            }
            Stacks.Ref(0).Target = (EarthGame8.Config.AbsoluteAuthorityGame8 ? Partner(player) : null) ?? closestActor ?? player;
        }
    }

    // macro pairs: D1/MT, D2/ST, D3/H1, D4/H2; null unless both are alive and have their party role assigned
    private Actor? Partner(Actor player)
    {
        var slot = Raid.FindSlot(player.InstanceID);
        if (slot < 0)
        {
            return null;
        }
        var want = EarthGame8.Roles[Raid.Members[slot].ContentId] switch
        {
            PartyRolesConfig.Assignment.M1 => PartyRolesConfig.Assignment.MT,
            PartyRolesConfig.Assignment.MT => PartyRolesConfig.Assignment.M1,
            PartyRolesConfig.Assignment.M2 => PartyRolesConfig.Assignment.OT,
            PartyRolesConfig.Assignment.OT => PartyRolesConfig.Assignment.M2,
            PartyRolesConfig.Assignment.R1 => PartyRolesConfig.Assignment.H1,
            PartyRolesConfig.Assignment.H1 => PartyRolesConfig.Assignment.R1,
            PartyRolesConfig.Assignment.R2 => PartyRolesConfig.Assignment.H2,
            PartyRolesConfig.Assignment.H2 => PartyRolesConfig.Assignment.R2,
            _ => PartyRolesConfig.Assignment.Unassigned
        };
        if (want == PartyRolesConfig.Assignment.Unassigned)
        {
            return null;
        }
        var party = Raid.WithSlot(false, true, true);
        for (var i = 0; i < party.Length; ++i)
        {
            if (EarthGame8.Roles[Raid.Members[party[i].Item1].ContentId] == want)
            {
                return party[i].Item2;
            }
        }
        return null;
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        // macro: the pairs form after the flares and the four-player stack have gone off, so do not walk to the partner before that
        if (EarthGame8.Config.AbsoluteAuthorityGame8 && Module.FindComponent<AbsoluteAuthorityExpansionBoot>() is { NumCasts: 0 })
        {
            return;
        }
        base.AddAIHints(slot, actor, assignment, hints);
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID is (uint)AID.AbsoluteAuthorityHeel or (uint)AID.AbsoluteAuthorityHeelFail)
        {
            Stacks.Clear();
            ++NumCasts;
        }
    }
}

sealed class AbsoluteAuthorityKnockback(BossModule module) : Components.SimpleKnockbacks(module, (uint)AID.AbsoluteAuthorityKnockback, 30f, kind: Kind.DirForward);
