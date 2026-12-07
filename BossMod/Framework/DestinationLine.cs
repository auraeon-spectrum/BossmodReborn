using BossMod.Pathfinding;

namespace BossMod;

// Draws a line in the 3D world from the player to the spot the movement logic wants during a boss fight.
// It runs the same pathfinder the AI uses on the hints gathered this frame, so it also works while AI movement is off.
public sealed class DestinationLine(WorldState ws, BossModuleManager bossmod, AIHints hints)
{
    private readonly BossModuleConfig _config = Service.Config.Get<BossModuleConfig>();
    private readonly NavigationDecision.Context _ctx = new();
    private WPos? _destination;
    private DateTime _nextBuild;

    public void Update()
    {
        var player = ws.Party.Player();
        if (!_config.ShowDestinationLine || player == null || player.IsDeadOrDestroyed || bossmod.ActiveModule?.StateMachine.ActiveState == null)
        {
            _destination = null;
            return;
        }

        if (ws.CurrentTime >= _nextBuild)
        {
            // pathfinding costs a millisecond or two, five times a second is plenty for a guide line
            _nextBuild = ws.CurrentTime.AddSeconds(0.2d);
            try
            {
                _destination = NavigationDecision.Build(_ctx, ws.CurrentTime, hints, player, ws.Client.MoveSpeed).Destination;
            }
            catch (Exception)
            {
                _destination = null;
            }
        }

        if (_destination is not { } dest || Camera.Instance is not { } camera)
        {
            return;
        }

        var from = player.Position;
        if ((dest - from).LengthSq() < 1f)
        {
            return; // already there
        }

        var y = player.PosRot.Y;
        var end = new Vector3(dest.X, y, dest.Z);
        camera.DrawWorldLine(new(from.X, y, from.Z), end, Colors.Safe, 2f);
        camera.DrawWorldCircle(end, 0.6f, Colors.Safe, 2f);
    }
}
