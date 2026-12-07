// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Server.Mind;
using Content.Shared._Dumont.Necromorph;
using Content.Shared._Dumont.Necromorph.Corruption;
using Content.Shared._Dumont.Necromorph.Marker;
using Content.Shared.Actions;
using Content.Shared.Mobs.Systems;
using Content.Shared.Popups;
using Content.Shared.Verbs;
using Robust.Server.GameObjects;
using Robust.Shared.Timing;
using Robust.Shared.Utility;

namespace Content.Server._Dumont.Necromorph;

/// <summary>
/// Handles signals: psy, possessing necromorphs and their menus.
/// </summary>
public sealed partial class MarkerSignalSystem : EntitySystem
{
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private MarkerSystem _marker = default!;
    [Dependency] private MindSystem _mind = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private SharedActionsSystem _actions = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private UserInterfaceSystem _ui = default!;

    private static readonly TimeSpan RegenDelay = TimeSpan.FromSeconds(1);

    [SubscribeLocalEvent]
    private void OnMapInit(Entity<MarkerSignalComponent> ent, ref MapInitEvent args)
    {
        ent.Comp.NextRegen = _timing.CurTime + RegenDelay;
    }

    [SubscribeLocalEvent]
    private void OnShutdown(Entity<MarkerSignalComponent> ent, ref ComponentShutdown args)
    {
        if (_marker.GetMarker(ent.Comp.Marker) is { } marker)
            _marker.RemoveSignal(marker, ent);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var now = _timing.CurTime;
        var query = EntityQueryEnumerator<MarkerSignalComponent>();
        while (query.MoveNext(out var uid, out var comp))
        {
            if (now < comp.NextRegen)
                continue;

            comp.NextRegen = now + RegenDelay;
            if (comp.Psy >= comp.MaxPsy)
                continue;

            comp.Psy = MathF.Min(comp.MaxPsy, comp.Psy + comp.PsyRegen * (float) RegenDelay.TotalSeconds);
            Dirty(uid, comp);
        }
    }

    /// <summary>
    /// Takes psy from a signal if it has enough, telling it otherwise.
    /// </summary>
    public bool TryUsePsy(Entity<MarkerSignalComponent> ent, float cost)
    {
        if (ent.Comp.Psy < cost)
        {
            _popup.PopupEntity(Loc.GetString("signal-not-enough-psy"), ent, ent);
            return false;
        }

        ent.Comp.Psy -= cost;
        Dirty(ent);
        return true;
    }

    public void AddPsy(Entity<MarkerSignalComponent> ent, float amount)
    {
        ent.Comp.Psy = Math.Clamp(ent.Comp.Psy + amount, 0f, ent.Comp.MaxPsy);
        Dirty(ent);
    }

    /// <summary>
    /// Checks if a signal can afford something, the master spends the marker's biomass and the rest share the signal pool.
    /// </summary>
    public bool HasBiomass(EntityUid signal, float cost, bool marker)
    {
        if (!TryComp<MarkerSignalComponent>(signal, out var comp) || _marker.GetMarker(comp.Marker) is not { } markerEnt)
            return false;

        var master = HasComp<MarkerMasterSignalComponent>(signal);
        if (marker && !master)
            return false;

        return (master ? markerEnt.Comp.Biomass : markerEnt.Comp.SignalBiomass) >= cost;
    }

    public void SpendBiomass(EntityUid signal, float cost)
    {
        if (!TryComp<MarkerSignalComponent>(signal, out var comp) || _marker.GetMarker(comp.Marker) is not { } marker)
            return;

        if (HasComp<MarkerMasterSignalComponent>(signal))
            _marker.AddBiomass(marker, -cost, 0f);
        else
            _marker.AddBiomass(marker, 0f, -cost);
    }

    /// <summary>
    /// Swaps the dormant or active actions depending on the marker's state.
    /// </summary>
    public void RefreshActions(EntityUid uid)
    {
        if (!TryComp<MarkerSignalComponent>(uid, out var comp))
            return;

        foreach (var action in comp.GrantedActions)
        {
            _actions.RemoveAction(uid, action);
        }
        comp.GrantedActions.Clear();

        var active = _marker.GetMarker(comp.Marker) is { } marker && marker.Comp.Active;
        foreach (var id in active ? comp.ActiveActions : comp.DormantActions)
        {
            if (_actions.AddAction(uid, id) is { } action)
                comp.GrantedActions.Add(action);
        }
    }

    /// <summary>
    /// Puts a signal's player into a necromorph, the signal waits in nullspace until they evacuate.
    /// </summary>
    public bool TryPossess(Entity<MarkerSignalComponent> signal, Entity<NecromorphComponent> necro)
    {
        if (!_mobState.IsAlive(necro))
        {
            _popup.PopupEntity(Loc.GetString("signal-possess-dead"), signal, signal);
            return false;
        }

        if (necro.Comp.Signal != null || _mind.TryGetMind(necro, out _, out _))
        {
            _popup.PopupEntity(Loc.GetString("signal-possess-taken"), signal, signal);
            return false;
        }

        if (!_mind.TryGetMind(signal, out var mindId, out var mind))
            return false;

        necro.Comp.Signal = signal;
        signal.Comp.Possessing = necro;
        Dirty(necro);
        Dirty(signal);
        signal.Comp.Marker ??= necro.Comp.Marker;
        if (_marker.GetMarker(signal.Comp.Marker) is { } marker)
            marker.Comp.Necroqueue.Remove(signal);

        _mind.TransferTo(mindId, necro, mind: mind);
        _transform.DetachEntity(signal);
        return true;
    }

    /// <summary>
    /// Gives the necromorph's player back to the signal that possessed it.
    /// </summary>
    public void Evacuate(Entity<NecromorphComponent> necro)
    {
        if (necro.Comp.Signal is not { } signal || TerminatingOrDeleted(signal) || !TryComp<MarkerSignalComponent>(signal, out var signalComp))
        {
            necro.Comp.Signal = null;
            return;
        }

        necro.Comp.Signal = null;
        signalComp.Possessing = null;
        Dirty(necro);
        Dirty(signal, signalComp);

        _transform.SetCoordinates(signal, _transform.GetMoverCoordinates(necro));
        _transform.AttachToGridOrMap(signal);
        if (_mind.TryGetMind(necro, out var mindId, out var mind))
            _mind.TransferTo(mindId, signal, mind: mind);
    }

    [SubscribeLocalEvent]
    private void OnGetVerbs(Entity<NecromorphComponent> ent, ref GetVerbsEvent<Verb> args)
    {
        if (!TryComp<MarkerSignalComponent>(args.User, out var signal))
            return;

        var user = args.User;
        args.Verbs.Add(new Verb
        {
            Text = Loc.GetString("signal-verb-possess"),
            Icon = new SpriteSpecifier.Texture(new("/Textures/Interface/VerbIcons/examine.svg.192dpi.png")),
            Act = () => TryPossess((user, signal), ent),
            Priority = 2
        });
    }

    [SubscribeLocalEvent]
    private void OnEvacuate(Entity<NecromorphComponent> ent, ref EvacuateNecromorphEvent args)
    {
        if (ent.Comp.Signal == null)
            return;

        Evacuate(ent);
        args.Handled = true;
    }

    [SubscribeLocalEvent]
    private void OnToggleNecroqueue(Entity<MarkerSignalComponent> ent, ref ToggleNecroqueueEvent args)
    {
        if (_marker.GetMarker(ent.Comp.Marker) is not { } marker)
            return;

        if (!marker.Comp.Active)
        {
            _popup.PopupEntity(Loc.GetString("signal-marker-dormant"), ent, ent);
            return;
        }

        if (marker.Comp.Necroqueue.Remove(ent))
        {
            _popup.PopupEntity(Loc.GetString("signal-necroqueue-left"), ent, ent);
        }
        else
        {
            marker.Comp.Necroqueue.Add(ent);
            _popup.PopupEntity(Loc.GetString("signal-necroqueue-joined"), ent, ent);
        }

        args.Handled = true;
    }

    [SubscribeLocalEvent]
    private void OnBecomeMaster(Entity<MarkerSignalComponent> ent, ref BecomeMasterSignalEvent args)
    {
        if (_marker.GetMarker(ent.Comp.Marker) is not { } marker)
            return;

        if (!marker.Comp.Active)
        {
            _popup.PopupEntity(Loc.GetString("signal-marker-dormant"), ent, ent);
            return;
        }

        if (marker.Comp.Master != null)
        {
            _popup.PopupEntity(Loc.GetString("signal-master-taken"), ent, ent);
            return;
        }

        if (Swap(ent, marker.Comp.MasterPrototype) is not { } master)
            return;

        marker.Comp.Master = master;
        _marker.UpdateSignals(marker);
        args.Handled = true;
    }

    [SubscribeLocalEvent]
    private void OnDowngrade(Entity<MarkerSignalComponent> ent, ref DowngradeMasterSignalEvent args)
    {
        if (_marker.GetMarker(ent.Comp.Marker) is not { } marker)
            return;

        if (marker.Comp.Master == ent.Owner)
            marker.Comp.Master = null;

        args.Handled = Swap(ent, marker.Comp.SignalPrototype) != null;
    }

    /// <summary>
    /// Replaces a signal with another kind of signal, keeping its psy and player.
    /// </summary>
    private EntityUid? Swap(Entity<MarkerSignalComponent> ent, string proto)
    {
        if (_marker.GetMarker(ent.Comp.Marker) is not { } marker ||
            !_mind.TryGetMind(ent, out var mindId, out var mind))
            return null;

        var signal = Spawn(proto, _transform.GetMapCoordinates(ent));
        if (!TryComp<MarkerSignalComponent>(signal, out var signalComp))
        {
            Del(signal);
            return null;
        }

        signalComp.Psy = MathF.Min(ent.Comp.Psy, signalComp.MaxPsy);
        _marker.AddSignal(marker, (signal, signalComp));
        _mind.TransferTo(mindId, signal, mind: mind);
        QueueDel(ent);
        return signal;
    }

    [SubscribeLocalEvent]
    private void OnOpenJump(Entity<MarkerSignalComponent> ent, ref OpenSignalJumpMenuEvent args)
    {
        if (_marker.GetMarker(ent.Comp.Marker) is not { } marker)
            return;

        var entries = new List<SignalJumpEntry>();
        entries.Add(new SignalJumpEntry(GetNetEntity(marker), Name(marker), SignalJumpKind.Marker, null));
        foreach (var point in marker.Comp.SpawnPoints)
        {
            if (point != marker.Owner)
                entries.Add(new SignalJumpEntry(GetNetEntity(point), Name(point), SignalJumpKind.Nest, null));
        }

        foreach (var eye in marker.Comp.Eyes)
        {
            if (TryComp<CorruptionEyeComponent>(eye, out var eyeComp))
                entries.Add(new SignalJumpEntry(GetNetEntity(eye), Name(eye), SignalJumpKind.Eye, eyeComp.LastSighting));
        }

        foreach (var necro in marker.Comp.Necromorphs)
        {
            entries.Add(new SignalJumpEntry(GetNetEntity(necro), Name(necro), SignalJumpKind.Necromorph, null));
        }

        _ui.TryOpenUi(ent.Owner, MarkerUiKey.Jump, ent);
        _ui.SetUiState(ent.Owner, MarkerUiKey.Jump, new SignalJumpBuiState(entries));
        args.Handled = true;
    }

    [SubscribeLocalEvent]
    private void OnJump(Entity<MarkerSignalComponent> ent, ref SignalJumpMessage args)
    {
        if (_marker.GetMarker(ent.Comp.Marker) is not { } marker ||
            !TryGetEntity(args.Target, out var target))
            return;

        var comp = marker.Comp;
        var uid = target.Value;
        if (uid != marker.Owner && !comp.SpawnPoints.Contains(uid) && !comp.Eyes.Contains(uid) && !comp.Necromorphs.Contains(uid))
            return; // malf

        _transform.SetCoordinates(ent, _transform.GetMoverCoordinates(uid));
        _transform.AttachToGridOrMap(ent);
    }
}
