using BossMod.Pathfinding;
using Dalamud.Common;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using System.Reflection;

namespace BossMod;

// The fight logic without the rest of the plugin: no windows, commands, IPC, AI or autorotation, and nothing is ever executed.
// For a host that bundles this assembly as a library and only wants to know where the movement logic would go, to draw it itself.
// The host calls Update() once a frame and reads Destination / IdleSpot.
public sealed class EmbeddedEngine : IDisposable
{
    private readonly RotationSolverRebornModule _rsr;
    private readonly WorldState _ws;
    private readonly AIHints _hints = new();
    private readonly BossModuleManager _bossmod;
    private readonly ZoneModuleManager _zonemod;
    private readonly AIHintsBuilder _hintsBuilder;
    private readonly MovementOverride _movementOverride;
    private readonly ActionManagerEx _amex;
    private readonly WorldStateGameSync _wsSync;
    private readonly NavigationDecision.Context _ctx = new();
    private readonly PartyRolesConfig _roles;
    private TimeSpan _prevUpdateTime;
    private DateTime _nextBuild;
    private BossModule? _lastModule;

    // party slot of the player; the rest of the party is filled in by job
    public PartyRolesConfig.Assignment PreferredRole = PartyRolesConfig.Assignment.Unassigned;

    public WPos? Destination { get; private set; } // where the movement logic wants the player right now (mechanic spot or dodge)
    public WPos? IdleSpot { get; private set; }    // where the player's slot waits between mechanics, if the fight has a table
    public string? ActiveModule => _bossmod.ActiveModule?.GetType().Name;
    public string? ActiveState => _bossmod.ActiveModule?.StateMachine.ActiveState?.Name;
    public PartyRolesConfig.Assignment PlayerRole => _roles[_ws.Party.Members[PartyState.PlayerSlot].ContentId];

    public unsafe EmbeddedEngine(IDalamudPluginInterface dalamud, IDataManager dataManager)
    {
        var type = dalamud.GetType().Assembly;
        var dalamudRoot = type.GetType("Dalamud.Service`1", true)!.MakeGenericType(type.GetType("Dalamud.Dalamud", true)!).GetMethod("Get")!.Invoke(null, BindingFlags.Default, null, [], null);
        var startInfo = dalamudRoot?.GetType().GetProperty("StartInfo", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(dalamudRoot) as DalamudStartInfo;
        var gameVersion = startInfo?.GameVersion?.ToString() ?? "unknown";

        dalamud.Create<Service>();
        Service.LogHandlerDebug = static _ => { };
        Service.LogHandlerVerbose = static _ => { };
        Service.LuminaGameData = dataManager.GameData;
        Service.Config.Initialize(); // defaults only: the Japanese strategy options are on by default, nothing is read from or written to disk

        // nothing in here may act on the game: every tweak that changes input, targets or actions is switched off
        var tweaks = Service.Config.Get<ActionTweaksConfig>();
        tweaks.RedirectAttacksToLastEnemy = false;
        tweaks.PreventMovingWhileCasting = false;
        tweaks.PyreticThreshold = 0f;
        tweaks.DashSafety = false;
        tweaks.DashSafetyExtra = false;
        tweaks.AutoDismount = false;
        tweaks.PreventForbiddenTargets = false;
        tweaks.ActivateAnticheat = false;
        _roles = Service.Config.Get<PartyRolesConfig>();
        _ = ActionDefinitions.Instance;

        var qpf = (ulong)FFXIVClientStructs.FFXIV.Client.System.Framework.Framework.Instance()->PerformanceCounterFrequency;
        _rsr = new(dalamud);
        _ws = new(qpf, gameVersion);
        _bossmod = new(_ws);
        _zonemod = new(_ws);
        _hintsBuilder = new(_ws, _bossmod, _zonemod, _rsr);
        _movementOverride = new(dalamud);
        _amex = new(_ws, _hints, _movementOverride, _rsr);
        _wsSync = new(_ws, _amex);
    }

    public void Dispose()
    {
        _wsSync.Dispose();
        _amex.Dispose();
        _movementOverride.Dispose();
        _hintsBuilder.Dispose();
        (_zonemod as IDisposable)?.Dispose();
        _bossmod.Dispose();
        _rsr.Dispose();
    }

    public void AssignRoles()
    {
        _roles.PreferredAutoAssignedRole = PreferredRole;
        _roles.AutoAssignRoles(_ws.Party);
    }

    public void Update()
    {
        var start = DateTime.Now;
        _wsSync.Update(_prevUpdateTime);
        _bossmod.Update();
        _zonemod.ActiveModule?.Update();
        var module = _bossmod.ActiveModule;
        if (module != _lastModule)
        {
            _lastModule = module;
            if (module != null)
            {
                AssignRoles();
            }
        }
        _hintsBuilder.Update(_hints, PartyState.PlayerSlot, false);
        IdleSpot = _hints.IdleSpot;
        var player = _ws.Party.Player();
        if (player == null || player.IsDeadOrDestroyed || module?.StateMachine.ActiveState == null)
        {
            Destination = null;
            _nextBuild = default;
        }
        else if (_ws.CurrentTime >= _nextBuild)
        {
            _nextBuild = _ws.CurrentTime.AddSeconds(0.2d);
            try
            {
                Destination = NavigationDecision.Build(_ctx, _ws.CurrentTime, _hints, player, _ws.Client.MoveSpeed).Destination;
            }
            catch (Exception)
            {
                Destination = null;
            }
        }
        _prevUpdateTime = DateTime.Now - start;
    }
}
