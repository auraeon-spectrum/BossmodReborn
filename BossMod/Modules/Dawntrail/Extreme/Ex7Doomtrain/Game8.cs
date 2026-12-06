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
sealed class DoomtrainGame8(BossModule module) : BossComponent(module)
{
    private static readonly Ex7DoomtrainConfig _config = Service.Config.Get<Ex7DoomtrainConfig>();
    private static readonly PartyRolesConfig _roles = Service.Config.Get<PartyRolesConfig>();

    public override bool KeepOnPhaseChange => true;

    private WPos? Spot(PartyRolesConfig.Assignment a)
    {
        if (!_config.Game8Assignments || a == PartyRolesConfig.Assignment.Unassigned)
        {
            return null;
        }
        var c = Arena.Center;
        var overdraught = Module.FindComponent<DeadMansOverdraught>();
        if (overdraught != null)
        {
            if (overdraught.Spreads.Count != 0)
            {
                return c + a switch
                {
                    PartyRolesConfig.Assignment.MT => new WDir(-4f, -13.5f),
                    PartyRolesConfig.Assignment.OT => new WDir(4f, -13.5f),
                    PartyRolesConfig.Assignment.M1 => new WDir(-5.5f, -4f),
                    PartyRolesConfig.Assignment.M2 => new WDir(5.5f, -4f),
                    PartyRolesConfig.Assignment.H1 => new WDir(-6f, 5.8f),
                    PartyRolesConfig.Assignment.H2 => new WDir(6f, 5.8f),
                    PartyRolesConfig.Assignment.R1 => new WDir(-6f, 14.2f),
                    _ => new WDir(5.3f, 14.4f)
                };
            }
            if (overdraught.Stacks.Count != 0)
            {
                return c + a switch
                {
                    PartyRolesConfig.Assignment.MT or PartyRolesConfig.Assignment.M1 => new WDir(-4.5f, -4.5f),
                    PartyRolesConfig.Assignment.OT or PartyRolesConfig.Assignment.M2 => new WDir(4.5f, -4.5f),
                    PartyRolesConfig.Assignment.H1 or PartyRolesConfig.Assignment.R1 => new WDir(-5f, 10f),
                    _ => new WDir(5f, 10f)
                };
            }
        }
        var intermission = Module.FindComponent<AetherocharAetherosote>();
        if (intermission != null && intermission.Stacks.Count != 0)
        {
            return a switch
            {
                PartyRolesConfig.Assignment.R1 or PartyRolesConfig.Assignment.R2 => c + new WDir(4.9f, -5.2f),
                PartyRolesConfig.Assignment.M1 or PartyRolesConfig.Assignment.M2 => c + new WDir(-1.1f, 2.2f),
                _ => null
            };
        }
        return null;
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
