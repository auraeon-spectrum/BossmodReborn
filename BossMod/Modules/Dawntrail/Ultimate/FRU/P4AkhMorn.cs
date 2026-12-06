namespace BossMod.Dawntrail.Ultimate.FRU;

// TODO: can target change if boss is provoked mid cast?
sealed class P4AkhMorn(BossModule module) : Components.UniformStackSpread(module, 4f, default, 4)
{
    public int NumCasts;
    private readonly int _occurrence = module is FRU fru ? fru.P4AkhMornCount++ : 0;
    private static readonly FRUConfig _config = Service.Config.Get<FRUConfig>();

    public override void OnCastStarted(Actor caster, ActorCastInfo spell)
    {
        if (spell.Action.ID is (uint)AID.AkhMornOracle or (uint)AID.AkhMornUsurper && WorldState.Actors.Find(caster.TargetID) is var target && target != null)
        {
            AddStack(target, Module.CastFinishAt(spell, 0.9d));
            AssignSoloTank();
        }
    }

    // Japanese parties take these 1:7 - the main tank takes the first Akh Morn alone and the off tank the second, while everyone else shares the other tank's.
    // In 24 kills the party stood with the off tank 22 times on the first one and with the main tank 20 times on the second; the solo tank is only about 10 away,
    // so without this the nearest stack could be the wrong one.
    private void AssignSoloTank()
    {
        if (!_config.JapaneseOverrides)
        {
            return;
        }
        var solo = _occurrence == 0 ? PartyRolesConfig.Assignment.MT : PartyRolesConfig.Assignment.OT;
        var roles = Service.Config.Get<PartyRolesConfig>();
        var stacks = Stacks.AsSpan();
        var soloSlot = -1;
        for (var i = 0; i < stacks.Length; ++i)
        {
            var slot = Raid.FindSlot(stacks[i].Target.InstanceID);
            if (slot >= 0 && roles[Raid.Members[slot].ContentId] == solo)
            {
                soloSlot = slot;
            }
        }
        if (soloSlot < 0 || stacks.Length < 2)
        {
            return;
        }
        for (var i = 0; i < stacks.Length; ++i)
        {
            var isSolo = Raid.FindSlot(stacks[i].Target.InstanceID) == soloSlot;
            stacks[i].ForbiddenPlayers = isSolo ? new BitMask(0xFF).WithoutBit(soloSlot) : default(BitMask).WithBit(soloSlot);
        }
    }

    public override void OnEventCast(Actor caster, ActorCastEvent spell)
    {
        if (spell.Action.ID == (uint)AID.AkhMornAOEOracle)
            ++NumCasts;
    }
}
