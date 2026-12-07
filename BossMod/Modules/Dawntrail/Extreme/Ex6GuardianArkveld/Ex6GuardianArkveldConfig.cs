namespace BossMod.Dawntrail.Extreme.Ex6GuardianArkveld;

[ConfigDisplay(Order = 0x150, Parent = typeof(DawntrailConfig))]
public class Ex6GuardianArkveldConfig : ConfigNode
{
    public enum LimitCutStrategy
    {
        [PropertyDisplay("Take turns at cardinals (1 W/E)")]
        Circle,
        [PropertyDisplay("Even numbers north, odd numbers south")]
        EvenNorth,
    }

    [PropertyDisplay("Limit cut positioning hints")]
    public LimitCutStrategy LimitCutHints = LimitCutStrategy.Circle;

    [PropertyDisplay("Clamorous Chase: follow the party macro (cardinals; 1 west or east by the raised arm, 2 south, 4 north)", tooltip: "Overrides the option above with 'Take turns at cardinals'. 15 Japanese kills: every number stood on its cardinal about 18.5 from the middle, the others within 2 of the middle.")]
    public bool LimitCutGame8 = true;

    [PropertyDisplay("4:4 stacks: Game8 light parties and spots", tooltip: "MT/H1/D1/D2 take the stack at the boss's end of the dash, ST/H2/D3/D4 the one in the middle. Middle hit after the dash: both on the boss's right (the left as you face the boss before the dash). Sides hit: both in the lane. If the healer carrying your stack stands somewhere else, the AI goes with the healer. Needs party roles.")]
    public bool StacksGame8 = true;

    [PropertyDisplay("Towers: Game8 assignments", tooltip: "Small towers: D3 north-west, D4 north-east, D2 south-east, D1 south-west, each at that spot or the first one clockwise from it. Tank towers: MT north or west, ST south or east. Healers take none. The AI waits in the middle for the first puddles, then next to its own tower. Needs party roles; otherwise towers stay open as before.")]
    public bool TowersGame8 = true;

    [PropertyDisplay("Wyvern's Weal: beam bait east, west, east", tooltip: "Beam 1: marked player east of the boss, everyone else west. Beam 2 starts west while both light parties stack in the east (ST group) and north-east (MT group). Beam 3 starts east and everyone runs west ahead of it. If the others gather east for beam 1 instead, the AI mirrors the whole sequence.")]
    public bool WealGame8 = true;
}
