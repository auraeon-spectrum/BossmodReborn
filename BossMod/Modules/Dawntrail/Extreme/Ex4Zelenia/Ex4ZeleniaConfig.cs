namespace BossMod.Dawntrail.Extreme.Ex4Zelenia;

[ConfigDisplay(Order = 0x140, Parent = typeof(DawntrailConfig))]
public sealed class Ex4ZeleniaConfig() : ConfigNode()
{
    [PropertyDisplay("Dangerous rose tile color:")]
    public Color RoseTileColor = new(0x80008080);

    [PropertyDisplay("Game8 assignments (Japanese party finder)", tooltip: "First towers: NW D3+MT, NE D4+ST, SW D1+H1, SE D2+H2. Escelons' Fall: fixed direction per role (MT NNW, ST NNE, H1 WNW, H2 ENE, D3 WSW, D4 ESE, D1 SSW, D2 SSE), tanks/healers start inside and the two groups alternate. Add phase: towers on the west half for tanks/healers, east half for DPS. Checked against 15 Japanese kills. Needs party roles to be assigned.")]
    public bool Game8Assignments = true;
}
