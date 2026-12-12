namespace BossMod.Endwalker.Extreme.Ex2Hydaelyn;

[ConfigDisplay(Order = 0x0E2, Parent = typeof(EndwalkerConfig))]
public sealed class Ex2HydaelynConfig : ConfigNode
{
    [PropertyDisplay("Crystallize: Game8 spots (Japanese party finder)", tooltip: "Ice: spread on the eight clock spots (MT N, ST S, H1 W, H2 E, D1 SW, D2 SE, D3 NW, D4 NE). Water: MT group (MT, H1, D1, D3) west, ST group east. Earth: everyone under the boss. Taken from the party macro only, not measured in logs. Needs party roles to be assigned.")]
    public bool CrystallizeGame8 = true;
}

// Game8 macro for Extreme Hydaelyn (game8.jp/ff14/417249). No logged kills could be read for this fight (the reports are archived),
// so the distances are chosen, not measured: the ice circles have radius 5, clock spots at 9 from the middle are 6.9 apart.
// The stock Crystallize component has no positions at all (text and drawing only), so this is the only spot given while an element is stored.
// Soft goals: the mechanics between the cast and the resolve (weapon change, Parhelic Circle, Aureole) still decide where it is safe.
sealed class CrystallizeGame8(BossModule module) : BossComponent(module)
{
    private static readonly Ex2HydaelynConfig _config = Service.Config.Get<Ex2HydaelynConfig>();
    private static readonly PartyRolesConfig _roles = Service.Config.Get<PartyRolesConfig>();

    private WPos? Spot(PartyRolesConfig.Assignment a)
    {
        if (!_config.CrystallizeGame8 || a == PartyRolesConfig.Assignment.Unassigned || Module.FindComponent<Crystallize>() is not { } crystallize)
        {
            return null;
        }
        var c = Arena.Center;
        switch (crystallize.CurElement)
        {
            case Crystallize.Element.Ice:
                var compass = a switch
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
                return c + 9f * (180f - compass).Degrees().ToDirection();
            case Crystallize.Element.Water:
                var west = a is PartyRolesConfig.Assignment.MT or PartyRolesConfig.Assignment.H1 or PartyRolesConfig.Assignment.M1 or PartyRolesConfig.Assignment.R1;
                return c + new WDir(west ? -8f : 8f, 0f);
            case Crystallize.Element.Earth:
                return Module.PrimaryActor.Position;
            default:
                return null;
        }
    }

    public override void AddAIHints(int slot, Actor actor, PartyRolesConfig.Assignment assignment, AIHints hints)
    {
        if (Spot(assignment) is WPos spot)
        {
            hints.GoalZones.Add(AIHints.GoalProximity(spot, 30f, 20f));
        }
    }

    public override void DrawArenaForeground(int pcSlot, Actor pc)
    {
        if (Spot(_roles[Raid.Members[pcSlot].ContentId]) is WPos spot)
        {
            Arena.ZoneCircleOutline(spot, 1f, Colors.Safe);
        }
    }
}
