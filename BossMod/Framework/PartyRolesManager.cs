namespace BossMod;

// manager that handles automatic party role assignment when entering duties
public sealed class PartyRolesManager : IDisposable
{
    private readonly WorldState _ws;
    private readonly PartyRolesConfig _config;
    private readonly EventSubscriptions _subscriptions;
    private ushort _lastZone;
    private bool _pendingAutoAssign;
    private DateTime _autoAssignDeadline;

    public PartyRolesManager(WorldState ws)
    {
        _ws = ws;
        _config = Service.Config.Get<PartyRolesConfig>();
        _lastZone = ws.CurrentZone;

        _subscriptions = new(
            ws.CurrentZoneChanged.Subscribe(OnZoneChanged)
        );
    }

    public void Dispose()
    {
        _subscriptions.Dispose();
    }

    private DateTime _nextRepairCheck;

    // Auto-assign on entering a duty gives up after 5 seconds and assigns whoever has loaded by then. Anyone still loading (or who joins
    // later) stays unassigned, and with a single role missing every role-based mechanic is skipped without any sign of it: the character
    // then only steps out of casts. So while auto-assign is on, keep checking a full party of eight: once everyone is loaded and the
    // roles are not a valid set, assign again.
    private void RepairIfInvalid()
    {
        if (!_config.AutoAssignOnDutyEnter || _ws.CurrentTime < _nextRepairCheck)
        {
            return;
        }
        _nextRepairCheck = _ws.CurrentTime.AddSeconds(2d);
        for (var i = 0; i < PartyState.MaxPartySize; ++i)
        {
            ref var m = ref _ws.Party.Members[i];
            if (!m.IsValid() || m.ContentId == default || _ws.Party[i] == null)
            {
                return; // not a full party of eight players, or someone is still loading
            }
        }
        if (_config.AssignmentsPerSlot(_ws.Party).Length != 0)
        {
            return; // already a valid set
        }
        _config.AutoAssignRoles(_ws.Party);
        var roles = _config.AssignmentsPerSlot(_ws.Party);
        var ok = roles.Length != 0;
        try
        {
            Service.Logger?.Information($"[PartyRoles] roles were not a valid set for the full party; assigned again -> {(ok ? string.Join(",", roles) : "STILL INVALID")}");
            if (ok)
            {
                Service.ChatGui?.Print("[ABMR] Party roles were incomplete and have been assigned automatically.");
            }
        }
        catch
        {
        }
        if (!ok)
        {
            _nextRepairCheck = _ws.CurrentTime.AddSeconds(30d);
        }
    }

    public void Update()
    {
        if (!_pendingAutoAssign)
        {
            RepairIfInvalid();
            return;
        }

        // check if we've exceeded the deadline
        if (_ws.CurrentTime >= _autoAssignDeadline)
        {
            Service.Log($"[PartyRoles] Auto-assign timeout reached, assigning with current party state");
            _config.AutoAssignRoles(_ws.Party);
            _pendingAutoAssign = false;
            return;
        }

        // check if all party members have valid actors
        var allValid = true;
        for (var i = 0; i < PartyState.MaxPartySize; ++i)
        {
            ref var m = ref _ws.Party.Members[i];
            if (m.IsValid() && m.ContentId != default)
            {
                var actor = _ws.Party[i];
                if (actor == null)
                {
                    allValid = false;
                    break;
                }
            }
        }

        if (allValid)
        {
            Service.Log($"[PartyRoles] All party members valid, auto-assigning roles");
            _config.AutoAssignRoles(_ws.Party);
            _pendingAutoAssign = false;
        }
    }

    private void OnZoneChanged(WorldState.OpZoneChange op)
    {
        if (!_config.AutoAssignOnDutyEnter)
        {
            _lastZone = op.Zone;
            return;
        }

        if (_lastZone != op.Zone && _lastZone != 0)
        {
            Service.Log($"[PartyRoles] Entering duty, scheduling auto-assign roles");
            _pendingAutoAssign = true;
            _autoAssignDeadline = _ws.CurrentTime.AddSeconds(5d); // 5 second timeout
        }

        _lastZone = op.Zone;
    }
}
