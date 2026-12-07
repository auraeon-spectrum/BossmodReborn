using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;

namespace BossMod.Stormblood.Ultimate.UCOB;

[ConfigDisplay(Order = 0x200, Parent = typeof(StormbloodConfig))]
public sealed class UCOBConfig() : ConfigNode()
{
    [PropertyDisplay("P1 Fireball 1: add stack-avoid hints for tanks and healer")]
    public bool P1Fireball1LBHints = true;

    [PropertyDisplay("P3 Quickmarch/Heavensfall Trio: safespot assignments (assuming bahamut is relative north/up, group L goes left; L1/R1 closest to bosses)")]
    [GroupDetails(["L1", "L2", "L3", "L4", "R1", "R2", "R3", "R4"])]
    [GroupPreset("Hector: THMR", [0, 4, 1, 5, 2, 6, 3, 7])]
    [GroupPreset("LPDU: HTTH/RMMR", [1, 2, 0, 3, 5, 6, 4, 7])]
    public GroupAssignmentUnique P3QuickmarchTrioAssignments = new() { Assignments = [0, 4, 1, 5, 2, 6, 3, 7] };

    [PropertyDisplay("P3 Heavensfall Trio: tower priority, CW starting from nael")]
    [GroupDetails(["0", "1", "2", "3", "4", "5", "6", "7"])]
    [GroupPreset("Hector: THMR, G1 CCW, G2 CW", [7, 0, 6, 1, 5, 2, 4, 3])]
    public GroupAssignmentUnique P3HeavensfallTrioTowers = new() { Assignments = [7, 0, 6, 1, 5, 2, 4, 3] };

    [PropertyDisplay("Three-healer party (H3, Mintotto macro): use its assignments whenever the party has three healers", tooltip: "Japanese party finder runs this fight with 2 tanks, 3 healers and 3 DPS. While the party has exactly three healers, the trio settings above are replaced by the Mintotto H3 macro, checked against Japanese Summoner kills. Line-up (Quickmarch, Heavensfall safe spots, Tenstrike, Grand Octet): left H1, MT, ST, H2 and right D1, D2, D3, H3. Quickmarch: the three DPS stack on the right. Blackfire: DPS east and supports west of Nael, unmarked DPS takes the north-east tower, tank south-east, healers west. Heavensfall towers: clockwise from Nael H1, H3, D1, D2 and counterclockwise H2, MT, ST, D3. Tenstrike: first Earthshaker set spreads over the north half, second over the south half. Liquid Hell: H2 baits in phase 1, D3 in the adds phase. Party roles must be set by hand, because there is no third healer slot. The third healer takes the D4 spots, so put it in the R2 slot; the three DPS go in M1, M2 and R1 as D1, D2 and D3 (in most Japanese kills: melee D1, caster D2, physical ranged D3). H2 = the healer who baits Liquid Hell in phase 1 (usually the Scholar).")]
    public bool H3Mintotto = true;

    // slot convention for a three-healer party: the third healer takes the D4 spots, so it sits in the R2 slot; D1 = M1, D2 = M2, D3 = R1
    private static readonly GroupAssignmentUnique _h3Line = new() { Assignments = [1, 2, 0, 3, 4, 5, 6, 7] };   // left H1 MT ST H2, right D1 D2 D3 H3
    private static readonly GroupAssignmentUnique _h3Towers = new() { Assignments = [6, 5, 0, 7, 2, 3, 4, 1] }; // clockwise from Nael H1 H3 D1 D2 D3 ST MT H2

    public static bool ThreeHealers(PartyState party)
    {
        var healers = 0;
        foreach (var p in party.WithoutSlot(true, true, true))
        {
            if (p.Role == Role.Healer)
            {
                ++healers;
            }
        }
        return healers == 3;
    }

    public GroupAssignmentUnique EffectiveQuickmarch(PartyState party) => H3Mintotto && ThreeHealers(party) ? _h3Line : P3QuickmarchTrioAssignments;
    public bool H3Active(PartyState party) => H3Mintotto && ThreeHealers(party);

    // line-up position of every party slot in a three-healer party: 0-3 = H1, MT, ST, H2 (left), 4-7 = D1, D2, D3, H3 (right); -1 if roles are not set
    public int[] H3Order(PartyState party)
    {
        var order = Utils.MakeArray(PartyState.MaxPartySize, -1);
        var assignments = EffectiveQuickmarch(party).Resolve(party);
        var count = assignments.Count;
        for (var i = 0; i < count; ++i)
        {
            var (slot, group) = assignments[i];
            order[slot] = group;
        }
        return order;
    }

    public GroupAssignmentUnique EffectiveTowers(PartyState party) => H3Mintotto && ThreeHealers(party) ? _h3Towers : P3HeavensfallTrioTowers;

    [SectionStart("AI-only settings")]
    [PropertyDisplay("P1: players assigned to soak Plummet (for LB)", renderer: typeof(RolesRenderer))]
    public BitMask P1PlummetTargets = new();
}

public sealed class RolesRenderer : PropertyRenderer
{
    public override bool Draw(PropertyDisplayAttribute attrs, bool nested, ConfigNode node, object value, ConfigRoot root, UITree tree, WorldState ws)
    {
        var cfg = (UCOBConfig)node;

        ConfigUI.DrawHelp(attrs.Tooltip, nested);

        var modified = false;

        foreach (var _ in tree.Node(attrs.Label, false))
        {
            using (ImRaii.PushIndent())
            {
                for (var i = 2; i < 8; ++i)
                {
                    var assignment = (PartyRolesConfig.Assignment)i;
                    var isChecked = cfg.P1PlummetTargets[i];
                    if (ImGui.Checkbox($"{assignment}###plummet{i}", ref isChecked))
                    {
                        if (isChecked)
                        {
                            cfg.P1PlummetTargets.Set(i);
                        }
                        else
                        {
                            cfg.P1PlummetTargets.Clear(i);
                        }
                        modified = true;
                    }
                    if (i < 7)
                    {
                        ImGui.SameLine();
                    }
                }
            }
        }

        return modified;
    }
}
