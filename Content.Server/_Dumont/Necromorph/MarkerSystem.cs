// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using Content.Server.Administration.Managers;
using Content.Server.Chat.Managers;
using Content.Server.Ghost.Roles.Events;
using Content.Shared._Dumont.Necromorph;
using Content.Shared._Dumont.Necromorph.Corruption;
using Content.Shared._Dumont.Necromorph.Marker;
using Content.Shared.Administration;
using Content.Shared.Audio;
using Content.Shared.Examine;
using Content.Shared.Maps;
using Content.Shared.Physics;
using Content.Shared.Popups;
using Content.Shared.Verbs;
using Robust.Server.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;
using Robust.Shared.Timing;
using Robust.Shared.Utility;

namespace Content.Server._Dumont.Necromorph;

/// <summary>
/// Handles the marker's biomass, activation, signals and spawning necromorphs.
/// </summary>
public sealed partial class MarkerSystem : EntitySystem
{
    [Dependency] private IAdminManager _admin = default!;
    [Dependency] private IChatManager _chat = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private ISharedPlayerManager _player = default!;
    [Dependency] private CorruptionSystem _corruption = default!;
    [Dependency] private ExamineSystemShared _examine = default!;
    [Dependency] private MarkerSignalSystem _signal = default!;
    [Dependency] private SharedAmbientSoundSystem _ambient = default!;
    [Dependency] private SharedAppearanceSystem _appearance = default!;
    [Dependency] private SharedPointLightSystem _light = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private TurfSystem _turf = default!;
    [Dependency] private UserInterfaceSystem _ui = default!;
    [Dependency] private EntityQuery<HarvesterComponent> _harvesterQuery = default!;
    [Dependency] private EntityQuery<MawComponent> _mawQuery = default!;

    [SubscribeLocalEvent]
    private void OnMapInit(Entity<NecromorphMarkerComponent> ent, ref MapInitEvent args)
    {
        ent.Comp.NextUpdate = _timing.CurTime + ent.Comp.UpdateDelay;
        ent.Comp.SpawnPoints.Add(ent);
    }

    [SubscribeLocalEvent]
    private void OnGetVerbs(Entity<NecromorphMarkerComponent> ent, ref GetVerbsEvent<Verb> args)
    {
        if (ent.Comp.Active ||
            !TryComp<ActorComponent>(args.User, out var actor) ||
            !_admin.HasAdminFlag(actor.PlayerSession, AdminFlags.Fun))
        {
            return;
        }

        args.Verbs.Add(new Verb
        {
            Text = Loc.GetString("necro-marker-verb-activate"),
            Category = VerbCategory.Debug,
            Icon = new SpriteSpecifier.Texture(new ResPath("/Textures/Interface/VerbIcons/light.svg.192dpi.png")),
            Act = () => Activate(ent),
        });
    }

    [SubscribeLocalEvent]
    private void OnShutdown(Entity<NecromorphMarkerComponent> ent, ref ComponentShutdown args)
    {
        foreach (var signal in ent.Comp.Signals.ToList())
        {
            if (TryComp<ActorComponent>(signal, out var actor))
                _chat.DispatchServerMessage(actor.PlayerSession, Loc.GetString("marker-connection-lost"));
            QueueDel(signal);
        }
    }

    [SubscribeLocalEvent]
    private void OnExamined(Entity<NecromorphMarkerComponent> ent, ref ExaminedEvent args)
    {
        if (!HasComp<MarkerSignalComponent>(args.Examiner))
            return;

        args.PushMarkup(Loc.GetString("marker-examine-biomass",
            ("biomass", MathF.Floor(ent.Comp.Biomass)),
            ("signal", MathF.Floor(ent.Comp.SignalBiomass)),
            ("income", ent.Comp.Income)));
    }

    [SubscribeLocalEvent]
    private void OnSignalSpawned(Entity<MarkerSignalComponent> ent, ref GhostRoleSpawnerUsedEvent args)
    {
        if (TryComp<NecromorphMarkerComponent>(args.Spawner, out var marker))
            AddSignal((args.Spawner, marker), ent);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var now = _timing.CurTime;
        var query = EntityQueryEnumerator<NecromorphMarkerComponent>();
        while (query.MoveNext(out var uid, out var comp))
        {
            if (now < comp.NextUpdate)
                continue;

            var seconds = (float) comp.UpdateDelay.TotalSeconds;
            comp.NextUpdate = now + comp.UpdateDelay;
            if (!comp.Active)
                continue;

            var income = comp.BaseIncome * seconds;
            foreach (var structure in comp.Producers)
            {
                if (_harvesterQuery.TryComp(structure, out var harvester) && harvester.Active)
                    income += harvester.Rate * seconds;
                else if (_mawQuery.TryComp(structure, out var maw))
                    income += Digest(maw, seconds);
            }

            comp.Income = income / seconds;
            AddBiomass((uid, comp), income * (1f - comp.SignalPercent), income * comp.SignalPercent);
        }
    }

    private float Digest(MawComponent maw, float seconds)
    {
        var gained = Math.Clamp(MathF.Max(maw.MinDigest * seconds, maw.Processing * maw.DigestFraction * seconds), 0f, maw.Processing);
        maw.Processing -= gained;
        return gained;
    }

    /// <summary>
    /// Adds biomass to the marker and the signal pool, negative to take it.
    /// Never goes below zero.
    /// </summary>
    public void AddBiomass(Entity<NecromorphMarkerComponent> ent, float marker, float signals)
    {
        ent.Comp.Biomass = MathF.Max(0f, ent.Comp.Biomass + marker);
        ent.Comp.SignalBiomass = MathF.Max(0f, ent.Comp.SignalBiomass + signals);
        Dirty(ent);
        UpdateSignals(ent);
    }

    /// <summary>
    /// Copies the biomass a signal can spend onto it, the marker is rarely in its pvs.
    /// </summary>
    public void UpdateSignals(Entity<NecromorphMarkerComponent> ent)
    {
        foreach (var signal in ent.Comp.Signals)
        {
            if (!TryComp<MarkerSignalComponent>(signal, out var comp))
                continue;

            var isMaster = HasComp<MarkerMasterSignalComponent>(signal);
            comp.Biomass = isMaster ? ent.Comp.Biomass : ent.Comp.SignalBiomass;
            comp.Income = ent.Comp.Income * (isMaster ? 1f - ent.Comp.SignalPercent : ent.Comp.SignalPercent);
            Dirty(signal, comp);
        }

        if (ent.Comp.Master is { } master)
            UpdateUi(ent, master);
    }

    /// <summary>
    /// Wakes the marker up, the horde can start growing.
    /// </summary>
    public void Activate(Entity<NecromorphMarkerComponent> ent)
    {
        if (ent.Comp.Active)
            return;

        ent.Comp.Active = true;
        EntityManager.AddComponents(ent, ent.Comp.ActivationComponents, removeExisting: false);
        if (TryComp<CorruptionNodeComponent>(ent, out var node))
            _corruption.InitNode((ent.Owner, node), ent);
        _appearance.SetData(ent, MarkerVisuals.Active, true);
        _ambient.SetAmbience(ent, true);
        _light.SetEnabled(ent, true);
        AddBiomass(ent, ent.Comp.ActivationBiomass, ent.Comp.ActivationSignalBiomass);

        foreach (var signal in ent.Comp.Signals)
        {
            _signal.RefreshActions(signal);
            if (TryComp<ActorComponent>(signal, out var actor))
                _chat.DispatchServerMessage(actor.PlayerSession, Loc.GetString("marker-activated"));
        }
    }

    public void AddSignal(Entity<NecromorphMarkerComponent> ent, Entity<MarkerSignalComponent> signal)
    {
        signal.Comp.Marker = ent;
        ent.Comp.Signals.Add(signal);
        Dirty(signal);
        _signal.RefreshActions(signal);
        UpdateSignals(ent);
    }

    public void RemoveSignal(Entity<NecromorphMarkerComponent> ent, EntityUid signal)
    {
        ent.Comp.Signals.Remove(signal);
        ent.Comp.Necroqueue.Remove(signal);
        if (ent.Comp.Master == signal)
            ent.Comp.Master = null;
    }

    public void AddNecromorph(Entity<NecromorphMarkerComponent> ent, Entity<NecromorphComponent> necro)
    {
        necro.Comp.Marker = ent;
        ent.Comp.Necromorphs.Add(necro);
        Dirty(necro);
    }

    public void RemoveNecromorph(Entity<NecromorphMarkerComponent> ent, EntityUid necro)
    {
        ent.Comp.Necromorphs.Remove(necro);
    }

    /// <summary>
    /// Gets the marker an entity belongs to, falling back to any marker since there is normally only one.
    /// </summary>
    public Entity<NecromorphMarkerComponent>? GetMarker(EntityUid? uid)
    {
        if (TryComp<NecromorphMarkerComponent>(uid, out var comp))
            return (uid.Value, comp);

        var query = EntityQueryEnumerator<NecromorphMarkerComponent>();
        while (query.MoveNext(out var marker, out var markerComp))
        {
            return (marker, markerComp);
        }

        return null;
    }

    /// <summary>
    /// Checks every rule for the master signal spawning a class at some coords.
    /// Returns a loc id for the reason it can't, or null if it can.
    /// </summary>
    public LocId? CanSpawn(Entity<NecromorphMarkerComponent> ent, NecromorphClassPrototype proto, EntityCoordinates coords)
    {
        if (!ent.Comp.Classes.Contains(proto.ID))
            return "marker-spawn-invalid";

        if (ent.Comp.Invested < proto.SpentRequired)
            return "marker-spawn-not-unlocked";

        if (ent.Comp.Biomass < proto.Cost)
            return "marker-spawn-no-biomass";

        if (proto.SpawnLimit is { } limit && ent.Comp.Spawned.GetValueOrDefault(proto.ID) >= limit)
            return "marker-spawn-limit";

        if (_turf.GetTileRef(coords) is not { } tile || _turf.IsTileBlocked(tile, CollisionGroup.MobMask))
            return "marker-spawn-blocked";

        var map = _transform.ToMapCoordinates(coords);
        var blocked = false;
        foreach (var point in ent.Comp.SpawnPoints)
        {
            var pointCoords = _transform.GetMapCoordinates(point);
            if (pointCoords.MapId != map.MapId || (pointCoords.Position - map.Position).Length() > ent.Comp.SpawnRange)
                continue;

            if (_examine.InRangeUnOccluded(pointCoords, map, ent.Comp.SpawnRange, null))
                return null;

            blocked = true;
        }

        return blocked ? "marker-spawn-cant-see" : "marker-spawn-no-spawn-point";
    }

    /// <summary>
    /// Spawns a necromorph for the marker's biomass and gives it to a queued signal.
    /// </summary>
    public bool TrySpawn(Entity<NecromorphMarkerComponent> ent, EntityUid user, ProtoId<NecromorphClassPrototype> id, EntityCoordinates coords)
    {
        if (!ProtoMan.TryIndex(id, out var proto))
            return false;

        if (CanSpawn(ent, proto, coords) is { } reason)
        {
            _popup.PopupEntity(Loc.GetString(reason), user, user);
            return false;
        }

        var mob = Spawn(proto.Entity, coords);
        if (!TryComp<NecromorphComponent>(mob, out var necro))
        {
            Log.Error($"Necromorph class {proto.ID} spawned {ToPrettyString(mob)} which has no NecromorphComponent");
            Del(mob);
            return false;
        }

        AddNecromorph(ent, (mob, necro));
        ent.Comp.Spawned[id] = ent.Comp.Spawned.GetValueOrDefault(id) + 1;
        ent.Comp.Invested += proto.Cost;
        AddBiomass(ent, -proto.Cost, 0f);

        if (!ent.Comp.UseNecroqueue)
            return true;

        var queue = new List<EntityUid>(ent.Comp.Necroqueue);
        _random.Shuffle(queue);
        foreach (var signal in queue)
        {
            if (!TryComp<MarkerSignalComponent>(signal, out var signalComp) || signalComp.Possessing != null)
                continue;

            if (!_player.TryGetSessionByEntity(signal, out _))
                continue;

            if (_signal.TryPossess((signal, signalComp), (mob, necro)))
                break;
        }

        return true;
    }

    public void UpdateUi(Entity<NecromorphMarkerComponent> ent, EntityUid master)
    {
        var state = new MarkerBuiState(ent.Comp.Biomass,
            ent.Comp.SignalBiomass,
            ent.Comp.Income,
            ent.Comp.Invested,
            ent.Comp.SignalPercent,
            ent.Comp.UseNecroqueue,
            ent.Comp.Spawned,
            ent.Comp.Classes);
        _ui.SetUiState(master, MarkerUiKey.Marker, state);
    }

    [SubscribeLocalEvent]
    private void OnOpenMenu(Entity<MarkerMasterSignalComponent> ent, ref OpenMarkerMenuEvent args)
    {
        if (GetSignalMarker(ent) is not { } marker)
            return;

        _ui.TryOpenUi(ent.Owner, MarkerUiKey.Marker, ent);
        UpdateUi(marker, ent);
        args.Handled = true;
    }

    [SubscribeLocalEvent]
    private void OnSelectClass(Entity<MarkerMasterSignalComponent> ent, ref MarkerSelectClassMessage args)
    {
        if (GetSignalMarker(ent) is not { } marker)
            return;

        if (!marker.Comp.Classes.Contains(args.Class))
            return; // malf

        ent.Comp.Spawning = args.Class;
        Dirty(ent);
        _popup.PopupEntity(Loc.GetString("marker-spawn-selected", ("name", ProtoMan.Index(ProtoMan.Index(args.Class).Entity).Name)), ent, ent);
    }

    [SubscribeLocalEvent]
    private void OnSignalPercent(Entity<MarkerMasterSignalComponent> ent, ref MarkerSignalPercentMessage args)
    {
        if (GetSignalMarker(ent) is not { } marker || !float.IsFinite(args.Percent))
            return;

        marker.Comp.SignalPercent = Math.Clamp(args.Percent, 0f, 1f);
        Dirty(marker);
        UpdateSignals(marker);
    }

    [SubscribeLocalEvent]
    private void OnTransferBiomass(Entity<MarkerMasterSignalComponent> ent, ref MarkerTransferBiomassMessage args)
    {
        if (GetSignalMarker(ent) is not { } marker || !float.IsFinite(args.Amount))
            return;

        var amount = Math.Clamp(args.Amount, -marker.Comp.SignalBiomass, marker.Comp.Biomass);
        AddBiomass(marker, -amount, amount);
    }

    [SubscribeLocalEvent]
    private void OnToggleNecroqueue(Entity<MarkerMasterSignalComponent> ent, ref MarkerToggleNecroqueueMessage args)
    {
        if (GetSignalMarker(ent) is not { } marker)
            return;

        marker.Comp.UseNecroqueue = !marker.Comp.UseNecroqueue;
        Dirty(marker);
        UpdateUi(marker, ent);
    }

    [SubscribeLocalEvent]
    private void OnSpawnAction(Entity<MarkerMasterSignalComponent> ent, ref SpawnNecromorphEvent args)
    {
        if (ent.Comp.Spawning is not { } id)
        {
            _popup.PopupEntity(Loc.GetString("marker-spawn-none-selected"), ent, ent);
            return;
        }

        if (GetSignalMarker(ent) is not { } marker)
            return;

        args.Handled = TrySpawn(marker, ent, id, args.Target);
    }

    private Entity<NecromorphMarkerComponent>? GetSignalMarker(EntityUid signal)
    {
        if (!TryComp<MarkerSignalComponent>(signal, out var comp) || !TryComp<NecromorphMarkerComponent>(comp.Marker, out var marker))
            return null;

        return (comp.Marker.Value, marker);
    }
}
