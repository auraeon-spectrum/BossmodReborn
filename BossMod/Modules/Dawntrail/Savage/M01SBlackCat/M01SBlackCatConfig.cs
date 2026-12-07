namespace BossMod.Dawntrail.Savage.M01SBlackCat;

[ConfigDisplay(Order = 0x111, Parent = typeof(DawntrailConfig))]
public sealed class M01SBlackCatConfig : ConfigNode
{
    [PropertyDisplay("Double / Quadruple Swipe (boss): Japanese macro spots", tooltip: "Uses your party role slot. Double Swipe: MT group (MT, H1, D1, D3) west of the boss, ST group east. Quadruple Swipe: MT + D3 north, ST + D2 south, H1 + D1 west, H2 + D4 east. Off: the stock logic, which joins whichever stack is nearest. The Soulshade versions are not covered.")]
    public bool SwipeSpotsJP = true;

    [PropertyDisplay("Quadruple Crossing (the first one): Japanese macro spots", tooltip: "Uses your party role slot. First cones: tanks and healers bait on the cardinals next to the boss (MT north, ST south, H1 west, H2 east) while the DPS wait on the diagonals (D3 north-west, D4 north-east, D1 south-west, D2 south-east). Second cones: the DPS step in one position clockwise to bait (D3 north, D4 east, D2 south, D1 west) and the tanks and healers step out one position counter-clockwise. Off: the stock logic. The leaping and Soulshade versions are not covered.")]
    public bool CrossingSpotsJP = true;
}
