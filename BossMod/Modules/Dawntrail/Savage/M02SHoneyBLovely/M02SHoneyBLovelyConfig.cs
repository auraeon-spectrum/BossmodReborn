namespace BossMod.Dawntrail.Savage.M02SHoneyBLovely;

[ConfigDisplay(Order = 0x112, Parent = typeof(DawntrailConfig))]
public sealed class M02SHoneyBLovelyConfig : ConfigNode
{
    [PropertyDisplay("Venom / Love spreads and pairs: Japanese macro spots", tooltip: "Uses your party role slot. Spread after Tempting Twist: two players per diagonal pocket between the poison clouds, about 10 apart (north-west MT at the north end and D3 at the west end, north-east ST and D4, south-west D1 at the south end and H1 at the west end, south-east D2 and H2). Spread after Honey Beeline: two columns, D3 D4 / MT ST / D1 D2 / H1 H2 from north to south. Pairs: MT + D3 north-west, ST + D4 north-east, H1 + D1 south-west, D2 + H2 south-east, far out after Tempting Twist and close to the middle after Honey Beeline. Off: the stock logic, which spreads and stacks by where people stand.")]
    public bool VenomSpotsJP = true;
}
