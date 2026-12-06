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

    [PropertyDisplay("Three-healer party (H3, Mintotto macro): use its assignments whenever the party has three healers", tooltip: "Japanese party finder runs this fight with 2 tanks, 3 healers and 3 DPS. While the party has exactly three healers, the trio settings above are replaced by the Mintotto H3 macro, checked against Japanese Summoner kills. Line-up (Quickmarch, Heavensfall safe spots, Tenstrike, Grand Octet): left H1, MT, ST, H2 and right D1, D2, D3, H3. Quickmarch: the three DPS stack on the right. Blackfire: DPS east and supports west of Nael, unmarked DPS takes the north-east tower, tank south-east, healers west. Heavensfall towers: clockwise from Nael H1, H3, D1, D2 and counterclockwise H2, MT, ST, D3. Tenstrike: first Earthshaker set spreads over the north half, second over the south half. Liquid Hell: H2 baits in phase 1, D3 in the adds phase. Party roles must be set by hand, because there is no third healer slot: H2 = the healer who baits Liquid Hell (usually the Scholar), third healer in the M2 slot, melee DPS in M1, physical ranged in R1, caster in R2.")]
    public bool H3Mintotto = true;

    [PropertyDisplay("Three-healer party: the caster is D3 (off: the caster is D2 and the physical ranged is D3)", tooltip: "In 10 of 12 Japanese kills checked the Summoner stood as D2 and the physical ranged as D3. D3 baits Liquid Hell in the adds phase and is last in the DPS line-up. Turn this on if you joined as D3.")]
    public bool H3CasterIsD3;

    // slot convention for a three-healer party: MT, ST(OT), H1, H2, D1 = M1, H3 = M2, physical ranged = R1, caster = R2
    private static readonly GroupAssignmentUnique _h3Line = new() { Assignments = [1, 2, 0, 3, 4, 7, 6, 5] };       // caster D2 (R2), physical ranged D3 (R3)
    private static readonly GroupAssignmentUnique _h3LineD3 = new() { Assignments = [1, 2, 0, 3, 4, 7, 5, 6] };     // caster D3
    private static readonly GroupAssignmentUnique _h3Towers = new() { Assignments = [6, 5, 0, 7, 2, 1, 4, 3] };     // caster D2: fourth clockwise from Nael
    private static readonly GroupAssignmentUnique _h3TowersD3 = new() { Assignments = [6, 5, 0, 7, 2, 1, 3, 4] };   // caster D3: fourth counterclockwise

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

    public GroupAssignmentUnique EffectiveQuickmarch(PartyState party) => H3Mintotto && ThreeHealers(party) ? (H3CasterIsD3 ? _h3LineD3 : _h3Line) : P3QuickmarchTrioAssignments;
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

    public GroupAssignmentUnique EffectiveTowers(PartyState party) => H3Mintotto && ThreeHealers(party) ? (H3CasterIsD3 ? _h3TowersD3 : _h3Towers) : P3HeavensfallTrioTowers;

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
