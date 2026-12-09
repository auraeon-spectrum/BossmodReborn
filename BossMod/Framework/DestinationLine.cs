using BossMod.Pathfinding;

namespace BossMod;

// Draws a line in the 3D world from the player to the spot the movement logic wants during a boss fight.
// It runs the same pathfinder the AI uses on the hints gathered this frame, so it also works while AI movement is off.
public sealed class DestinationLine(WorldState ws, BossModuleManager bossmod, AIHints hints)
{
    private readonly BossModuleConfig _config = Service.Config.Get<BossModuleConfig>();
    private readonly Components.IdleSpotsConfig _idleConfig = Service.Config.Get<Components.IdleSpotsConfig>();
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

        if (Camera.Instance is not { } camera)
        {
            return;
        }

        var from = player.Position;
        var y = player.PosRot.Y;
        if (_destination is { } dest && (dest - from).LengthSq() >= 1f)
        {
            var end = new Vector3(dest.X, y, dest.Z);
            camera.DrawWorldLine(new(from.X, y, from.Z), end, Colors.Safe, 2f);
            camera.DrawWorldCircle(end, 0.6f, Colors.Safe, 2f);
            return;
        }

        // nothing to resolve right now: point at the idle position between mechanics, thinner and fainter, and never into a danger zone
        if (!_idleConfig.Enabled || !_idleConfig.Line || hints.IdleSpot is not { } idle || (idle - from).LengthSq() < 4f)
        {
            return;
        }
        var zones = hints.ForbiddenZones;
        for (var i = 0; i < zones.Count; ++i)
        {
            if (zones[i].shapeDistance.Distance(idle) <= 0f)
            {
                return;
            }
        }
        var faint = (Colors.Safe & 0x00FFFFFFu) | 0x90000000u;
        var idleEnd = new Vector3(idle.X, y, idle.Z);
        camera.DrawWorldLine(new(from.X, y, from.Z), idleEnd, faint, 1f);
        camera.DrawWorldCircle(idleEnd, 0.6f, faint, 1.5f);
    }
}
