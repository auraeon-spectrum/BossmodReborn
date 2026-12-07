namespace BossMod.Dawntrail.Extreme.Ex6GuardianArkveld;

// Party macro used on the Mana data center (Game8 / Nukemaru), checked against 15 Japanese kills with one Summoner on FFLogs.
// Light parties: MT H1 D1 D2 and ST H2 D3 D4.
static class Ex6Game8
{
    public static readonly Ex6GuardianArkveldConfig Config = Service.Config.Get<Ex6GuardianArkveldConfig>();
    public static readonly PartyRolesConfig Roles = Service.Config.Get<PartyRolesConfig>();

    public const float Reaction = 1f; // seconds between an indicator appearing and the character starting to move

    // 1 = MT group, 2 = ST group, 0 = no role assigned
    public static int LightParty(PartyRolesConfig.Assignment a) => a switch
    {
        PartyRolesConfig.Assignment.MT or PartyRolesConfig.Assignment.H1 or PartyRolesConfig.Assignment.M1 or PartyRolesConfig.Assignment.M2 => 1,
        PartyRolesConfig.Assignment.OT or PartyRolesConfig.Assignment.H2 or PartyRolesConfig.Assignment.R1 or PartyRolesConfig.Assignment.R2 => 2,
        _ => 0
    };

    private static int LightPartyOf(BossModule module, Actor actor)
    {
        var slot = module.Raid.FindSlot(actor.InstanceID);
        return slot < 0 ? 0 : LightParty(Roles[module.Raid.Members[slot].ContentId]);
    }

    // Two stack markers, one per light party (they were on the two healers in every kill checked): close each stack to the other group.
    // Does nothing unless all roles are assigned and the two targets belong to different groups.
    public static void AssignLightParties(BossModule module, Components.GenericStackSpread comp)
    {
        if (!Config.StacksGame8 || comp.Stacks.Count != 2)
        {
            return;
        }
        var a = LightPartyOf(module, comp.Stacks[0].Target);
        var b = LightPartyOf(module, comp.Stacks[1].Target);
        if (a == 0 || b == 0 || a == b)
        {
            return;
        }
        BitMask lp1 = default, lp2 = default;
        var party = module.Raid.WithSlot(true, true, true);
        for (var i = 0; i < party.Length; ++i)
        {
            var slot = party[i].Item1;
            var lp = LightParty(Roles[module.Raid.Members[slot].ContentId]);
            if (lp == 0)
            {
                return;
            }
            if (lp == 1)
            {
                lp1.Set(slot);
            }
            else
            {
                lp2.Set(slot);
            }
        }
        comp.Stacks.Ref(0).ForbiddenPlayers = a == 1 ? lp2 : lp1;
        comp.Stacks.Ref(1).ForbiddenPlayers = b == 1 ? lp2 : lp1;
    }

    // the player carrying the stack this slot belongs to, once the groups are assigned
    public static Actor? OwnStackTarget(BossModule module, int slot) => Find(module.FindComponent<WhiteFlash>(), slot) ?? Find(module.FindComponent<Dragonspark>(), slot);

    private static Actor? Find(Components.GenericStackSpread? comp, int slot)
    {
        if (comp == null)
        {
            return null;
        }
        for (var i = 0; i < comp.Stacks.Count; ++i)
        {
            var s = comp.Stacks[i];
            if (s.ForbiddenPlayers != default && !s.ForbiddenPlayers[slot])
            {
                return s.Target;
            }
        }
        return null;
    }
}
