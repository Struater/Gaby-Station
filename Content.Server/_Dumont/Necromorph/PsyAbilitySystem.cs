// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using Content.Server.Administration;
using Content.Server.Atmos.Monitor.Components;
using Content.Server.Atmos.Monitor.Systems;
using Content.Server.Chat.Managers;
using Content.Server.Ghost;
using Content.Server.Light.Components;
using Content.Server.Light.EntitySystems;
using Content.Shared._Dumont.Necromorph;
using Content.Shared._Dumont.Necromorph.Marker;
using Content.Shared.Atmos.Monitor;
using Content.Shared.Body.Organ;
using Content.Shared.Body.Part;
using Content.Shared.Chemistry.EntitySystems;
using Content.Shared.Chemistry.Reagent;
using Content.Shared.Doors.Components;
using Content.Shared.Doors.Systems;
using Content.Shared.Examine;
using Content.Shared.Fluids.Components;
using Content.Shared.Maps;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Content.Shared.Nutrition.Components;
using Content.Shared.Physics;
using Content.Shared.Popups;
using Content.Trauma.Shared.Areas;
using Robust.Server.GameObjects;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Map;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization.TypeSerializers.Implementations.Custom;
using Robust.Shared.Timing;
using Robust.Shared.Utility;

namespace Content.Server._Dumont.Necromorph;

/// <summary>
/// Psy abilities used by signals.
/// </summary>
public sealed partial class PsyAbilitySystem : EntitySystem
{
    [Dependency] private IChatManager _chat = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private AreaSystem _area = default!;
    [Dependency] private AtmosAlarmableSystem _alarm = default!;
    [Dependency] private CorruptionSystem _corruption = default!;
    [Dependency] private EntityLookupSystem _lookup = default!;
    [Dependency] private ExamineSystemShared _examine = default!;
    [Dependency] private MarkerSignalSystem _signal = default!;
    [Dependency] private MarkerSystem _marker = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private NecromorphStructureSystem _structure = default!;
    [Dependency] private PoweredLightSystem _light = default!;
    [Dependency] private QuickDialogSystem _dialog = default!;
    [Dependency] private SharedAirlockSystem _airlock = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private SharedDoorSystem _door = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private SharedSolutionContainerSystem _solution = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private TurfSystem _turf = default!;
    [Dependency] private UserInterfaceSystem _ui = default!;

    private static readonly EntProtoId ScryProto = "NecromorphScry";
    private static readonly EntProtoId RuneProto = "NecromorphRune";
    private static readonly EntProtoId WritingProto = "NecromorphWriting";
    private static readonly ProtoId<ReagentPrototype> Blood = "Blood";

    private const float AbsorbRange = 2f;
    private const int AbsorbCorruptionRange = 2;
    private const float AbsorbMarkerRange = 5f;
    private const float FoodBiomass = 0.25f;
    private const float BloodBiomass = 0.01f;
    private const float DecalSpacing = 3f;
    private const float LockdownRange = 10f;
    private const float MassFlickerRange = 7f;

    private static readonly TimeSpan TracerDuration = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan LockDuration = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan LockdownDuration = TimeSpan.FromMinutes(2);
    private static readonly TimeSpan LockdownNecroDuration = TimeSpan.FromMinutes(4);

    private static readonly SoundSpecifier LockdownAlarm = new SoundPathSpecifier("/Audio/_Dumont/Necromorph/misc/biohazard_alarm.ogg");

    private readonly HashSet<EntityUid> _ents = new();
    private readonly HashSet<Entity<PoweredLightComponent>> _lights = new();
    private readonly HashSet<Entity<AirlockComponent>> _airlocks = new();
    private readonly HashSet<Entity<FireAlarmComponent>> _alarms = new();
    private readonly HashSet<Entity<MobStateComponent>> _mobs = new();

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var now = _timing.CurTime;
        var locks = EntityQueryEnumerator<PsyLockedComponent>();
        while (locks.MoveNext(out var uid, out var locked))
        {
            if (now < locked.EndTime)
                continue;

            if (TryComp<DoorBoltComponent>(uid, out var bolts))
                _door.SetBoltsDown((uid, bolts), false);

            if (TryComp<AirlockComponent>(uid, out var airlock))
                _airlock.SetSafety(airlock, locked.Safety);

            RemCompDeferred<PsyLockedComponent>(uid);
        }

        var alarms = EntityQueryEnumerator<PsyAlarmedComponent>();
        while (alarms.MoveNext(out var uid, out var alarmed))
        {
            if (now < alarmed.EndTime)
                continue;

            _alarm.ResetAllOnNetwork(uid);
            RemCompDeferred<PsyAlarmedComponent>(uid);
        }

        var visions = EntityQueryEnumerator<MarkerVisionComponent>();
        while (visions.MoveNext(out var uid, out var vision))
        {
            if (vision.EndTime is { } end && now >= end)
                RemCompDeferred<MarkerVisionComponent>(uid);
        }
    }

    private bool TryPay(EntityUid uid, float cost)
    {
        return TryComp<MarkerSignalComponent>(uid, out var signal) && _signal.TryUsePsy((uid, signal), cost);
    }

    private void Fail(EntityUid uid, LocId reason)
    {
        _popup.PopupEntity(Loc.GetString(reason), uid, uid);
    }

    [SubscribeLocalEvent]
    private void OnScry(Entity<MarkerSignalComponent> ent, ref PsyScryEvent args)
    {
        if (!TryPay(ent, args.Cost))
            return;

        Spawn(ScryProto, args.Target);
        args.Handled = true;
    }

    [SubscribeLocalEvent]
    private void OnAbsorb(Entity<MarkerSignalComponent> ent, ref PsyAbsorbEvent args)
    {
        if (_marker.GetMarker(ent.Comp.Marker) is not { } marker)
            return;

        var target = _transform.ToMapCoordinates(args.Target);
        var markerPos = _transform.GetMapCoordinates(marker);
        var nearMarker = markerPos.MapId == target.MapId &&
            _examine.InRangeUnOccluded(markerPos, target, AbsorbMarkerRange, null);
        if (!nearMarker && !_corruption.IsNearCorruption(args.Target, AbsorbCorruptionRange))
        {
            Fail(ent, "psy-absorb-far");
            return;
        }

        var biomass = 0f;
        var absorbed = new List<EntityUid>();
        _ents.Clear();
        _lookup.GetEntitiesInRange(args.Target, AbsorbRange, _ents);
        foreach (var uid in _ents)
        {
            if (!_examine.InRangeUnOccluded(target, _transform.GetMapCoordinates(uid), AbsorbRange + 0.5f, null))
                continue;

            if (HasComp<BodyPartComponent>(uid) || HasComp<OrganComponent>(uid) || TryComp<BiomassComponent>(uid, out var biomassComp) && biomassComp.Biomass > 0f)
            {
                if (HasComp<MobStateComponent>(uid))
                    continue;

                biomass += _structure.GetBiomass(uid);
                absorbed.Add(uid);
                continue;
            }

            if (TryComp<PuddleComponent>(uid, out var puddle) && _solution.TryGetSolution(uid, puddle.SolutionName, out var puddleSoln, out var puddleSolution))
            {
                var blood = _solution.RemoveReagent(puddleSoln.Value, Blood, puddleSolution.GetTotalPrototypeQuantity(Blood));
                biomass += blood.Float() * BloodBiomass;
                continue;
            }

            if (TryComp<EdibleComponent>(uid, out var edible) && _solution.TryGetSolution(uid, edible.Solution, out _, out var food))
            {
                foreach (var reagent in food.Contents)
                {
                    if (ProtoMan.TryIndex<ReagentPrototype>(reagent.Reagent.Prototype, out var proto) && proto.Group == "Foods")
                        biomass += reagent.Quantity.Float() * FoodBiomass;
                }
                absorbed.Add(uid);
            }
        }

        if (biomass <= 0f)
        {
            Fail(ent, "psy-absorb-nothing");
            return;
        }

        if (!TryPay(ent, args.Cost))
            return;

        foreach (var uid in absorbed)
        {
            QueueDel(uid);
        }

        _marker.AddBiomass(marker, biomass * 0.4f, biomass * 0.6f);
        _popup.PopupEntity(Loc.GetString("psy-absorb-success", ("biomass", MathF.Round(biomass, 1)), ("count", absorbed.Count)), ent, ent);
        args.Handled = true;
    }

    [SubscribeLocalEvent]
    private void OnFalseSound(Entity<MarkerSignalComponent> ent, ref PsyFalseSoundEvent args)
    {
        if (ent.Comp.Psy < args.Cost)
        {
            Fail(ent, "signal-not-enough-psy");
            return;
        }

        ent.Comp.PendingFalseSound = (args.Target, args.Cost);
        _ui.TryOpenUi(ent.Owner, MarkerUiKey.FalseSound, ent);
        args.Handled = true;
    }

    [SubscribeLocalEvent]
    private void OnFalseSoundPicked(Entity<MarkerSignalComponent> ent, ref SignalFalseSoundMessage args)
    {
        if (ent.Comp.PendingFalseSound is not { } pending)
            return;

        var picked = args.Sound;
        if (!ent.Comp.FalseSounds.Any(sound => sound.Sound == picked))
            return; // malf

        if (!TryPay(ent, pending.Cost))
            return;

        ent.Comp.PendingFalseSound = null;
        _ui.CloseUi(ent.Owner, MarkerUiKey.FalseSound, ent.Owner);
        _audio.PlayPvs(new SoundCollectionSpecifier(args.Sound), pending.Coords, AudioParams.Default.WithMaxDistance(15f));
    }

    [SubscribeLocalEvent]
    private void OnFlicker(Entity<MarkerSignalComponent> ent, ref PsyFlickerEvent args)
    {
        if (!HasComp<PoweredLightComponent>(args.Target))
        {
            Fail(ent, "psy-not-a-light");
            return;
        }

        if (!TryPay(ent, args.Cost))
            return;

        RaiseLocalEvent(args.Target, new GhostBooEvent());
        args.Handled = true;
    }

    [SubscribeLocalEvent]
    private void OnMassFlicker(Entity<MarkerSignalComponent> ent, ref PsyMassFlickerEvent args)
    {
        if (!TryPay(ent, args.Cost))
            return;

        var area = _area.GetArea(args.Target);
        var target = _transform.ToMapCoordinates(args.Target);
        _lights.Clear();
        _lookup.GetEntitiesInRange(args.Target, MassFlickerRange, _lights);
        foreach (var light in _lights)
        {
            var pos = _transform.GetMapCoordinates(light);
            if (_examine.InRangeUnOccluded(target, pos, MassFlickerRange, null) || area != null && _area.GetArea(light.Owner) == area)
                RaiseLocalEvent(light, new GhostBooEvent());
        }

        args.Handled = true;
    }

    [SubscribeLocalEvent]
    private void OnBlowout(Entity<MarkerSignalComponent> ent, ref PsyBlowoutEvent args)
    {
        if (!TryComp<PoweredLightComponent>(args.Target, out var light))
        {
            Fail(ent, "psy-not-a-light");
            return;
        }

        if (!TryPay(ent, args.Cost))
            return;

        _light.TryDestroyBulb(args.Target, light);
        args.Handled = true;
    }

    [SubscribeLocalEvent]
    private void OnTracer(Entity<MarkerSignalComponent> ent, ref PsyTracerEvent args)
    {
        if (!HasComp<MobStateComponent>(args.Target))
            return;

        if (HasComp<NecromorphComponent>(args.Target))
        {
            Fail(ent, "psy-tracer-necromorph");
            return;
        }

        if (!TryPay(ent, args.Cost))
            return;

        var vision = EnsureComp<MarkerVisionComponent>(args.Target);
        vision.EndTime = _timing.CurTime + TracerDuration;
        Dirty(args.Target, vision);
        args.Handled = true;
    }

    [SubscribeLocalEvent]
    private void OnWhisper(Entity<MarkerSignalComponent> ent, ref PsyWhisperEvent args)
    {
        if (!TryComp<ActorComponent>(ent, out var actor))
            return;

        if (!TryComp<ActorComponent>(args.Target, out var targetActor))
        {
            Fail(ent, "psy-whisper-no-mind");
            return;
        }

        var target = args.Target;
        var cost = args.Cost;
        var signal = ent.Owner;
        _dialog.OpenDialog<string>(actor.PlayerSession, Loc.GetString("psy-whisper-title"), Loc.GetString("psy-whisper-prompt", ("target", target)), message =>
        {
            if (string.IsNullOrWhiteSpace(message) || TerminatingOrDeleted(signal) || TerminatingOrDeleted(target) || !TryPay(signal, cost))
                return;

            message = FormattedMessage.EscapeText(message);
            _chat.DispatchServerMessage(targetActor.PlayerSession, Loc.GetString("psy-whisper-received", ("message", message)));
            if (_marker.GetMarker(ent.Comp.Marker) is not { } marker)
                return;

            var log = Loc.GetString("psy-whisper-log", ("signal", signal), ("target", target), ("message", message));
            foreach (var other in marker.Comp.Signals)
            {
                if (TryComp<ActorComponent>(other, out var otherActor))
                    _chat.DispatchServerMessage(otherActor.PlayerSession, log);
            }
        });

        args.Handled = true;
    }

    [SubscribeLocalEvent]
    private void OnMeddle(Entity<MarkerSignalComponent> ent, ref PsyMeddleEvent args)
    {
        if (HasComp<MobStateComponent>(args.Target) || !TryPay(ent, args.Cost))
            return;

        RaiseNetworkEvent(new PsyMeddleShakeEvent(GetNetEntity(args.Target)), Filter.Pvs(args.Target));
        args.Handled = true;
    }

    [SubscribeLocalEvent]
    private void OnRune(Entity<MarkerSignalComponent> ent, ref PsyRuneEvent args)
    {
        if (!CanDecal(ent, args.Target, RuneProto))
            return;

        if (!TryPay(ent, args.Cost))
            return;

        Spawn(RuneProto, args.Target);
        args.Handled = true;
    }

    [SubscribeLocalEvent]
    private void OnScrawl(Entity<MarkerSignalComponent> ent, ref PsyScrawlEvent args)
    {
        if (!TryComp<ActorComponent>(ent, out var actor) || !CanDecal(ent, args.Target, WritingProto))
            return;

        var coords = args.Target;
        var cost = args.Cost;
        var signal = ent.Owner;
        _dialog.OpenDialog<string>(actor.PlayerSession, Loc.GetString("psy-scrawl-title"), Loc.GetString("psy-scrawl-prompt"), message =>
        {
            if (string.IsNullOrWhiteSpace(message) || TerminatingOrDeleted(signal) || !TryPay(signal, cost))
                return;

            var writing = Spawn(WritingProto, coords);
            EnsureComp<NecromorphWritingComponent>(writing).Message = message;
            _popup.PopupCoordinates(Loc.GetString("psy-scrawl-visible"), coords, PopupType.MediumCaution);
        });

        args.Handled = true;
    }

    private bool CanDecal(EntityUid user, EntityCoordinates coords, EntProtoId proto)
    {
        if (_turf.GetTileRef(coords) is not { } tile || tile.Tile.IsEmpty || _turf.IsTileBlocked(tile, CollisionGroup.Impassable))
        {
            Fail(user, "psy-decal-no-space");
            return false;
        }

        foreach (var other in _lookup.GetEntitiesInRange(coords, DecalSpacing))
        {
            if (MetaData(other).EntityPrototype?.ID == proto.Id)
            {
                Fail(user, "psy-decal-too-close");
                return false;
            }
        }

        return true;
    }

    [SubscribeLocalEvent]
    private void OnLock(Entity<MarkerSignalComponent> ent, ref PsyLockEvent args)
    {
        if (!TryComp<AirlockComponent>(args.Target, out var airlock) || !TryComp<DoorBoltComponent>(args.Target, out var bolts))
            return;

        if (!airlock.Powered)
        {
            Fail(ent, "psy-lock-unpowered");
            return;
        }

        if (!TryPay(ent, args.Cost))
            return;

        LockDoor((args.Target, airlock, bolts), LockDuration);
        args.Handled = true;
    }

    /// <summary>
    /// Slams an airlock shut, crushing anything in the way, and bolts it for a while.
    /// </summary>
    private void LockDoor(Entity<AirlockComponent, DoorBoltComponent> door, TimeSpan duration)
    {
        var locked = EnsureComp<PsyLockedComponent>(door);
        if (locked.EndTime == TimeSpan.Zero)
            locked.Safety = door.Comp1.Safety;
        locked.EndTime = _timing.CurTime + duration;

        _airlock.SetSafety(door.Comp1, false);
        if (TryComp<DoorComponent>(door, out var doorComp) && doorComp.State == DoorState.Open)
            _door.StartClosing(door, doorComp);
        _door.SetBoltsDown((door.Owner, door.Comp2), true);
    }

    [SubscribeLocalEvent]
    private void OnRepossess(Entity<MarkerSignalComponent> ent, ref PsyRepossessEvent args)
    {
        if (!TryComp<NecromorphComponent>(args.Target, out var necro))
        {
            Fail(ent, "psy-repossess-not-necromorph");
            return;
        }

        if (necro.Signal == null)
        {
            Fail(ent, "psy-repossess-empty");
            return;
        }

        if (!TryPay(ent, args.Cost))
            return;

        if (TryComp<ActorComponent>(args.Target, out var actor))
            _chat.DispatchServerMessage(actor.PlayerSession, Loc.GetString("psy-repossess-kicked", ("signal", ent.Owner)));
        _signal.Evacuate((args.Target, necro));
        args.Handled = true;
    }

    [SubscribeLocalEvent]
    private void OnBiohazardLockdown(Entity<MarkerSignalComponent> ent, ref PsyBiohazardLockdownEvent args)
    {
        if (!TryPay(ent, args.Cost))
            return;

        var area = _area.GetArea(args.Target);
        var necros = false;
        _mobs.Clear();
        _lookup.GetEntitiesInRange(args.Target, LockdownRange, _mobs);
        foreach (var mob in _mobs)
        {
            if (!InLockdown(mob, area))
                continue;

            if (HasComp<NecromorphComponent>(mob) && _mobState.IsAlive(mob, mob.Comp))
                necros = true;

            if (TryComp<ActorComponent>(mob, out var actor))
                _audio.PlayGlobal(LockdownAlarm, actor.PlayerSession);
        }

        var duration = necros ? LockdownNecroDuration : LockdownDuration;
        _airlocks.Clear();
        _lookup.GetEntitiesInRange(args.Target, LockdownRange, _airlocks);
        foreach (var airlock in _airlocks)
        {
            if (InLockdown(airlock, area) && TryComp<DoorBoltComponent>(airlock, out var bolts))
                LockDoor((airlock.Owner, airlock.Comp, bolts), duration);
        }

        _alarms.Clear();
        _lookup.GetEntitiesInRange(args.Target, LockdownRange, _alarms);
        foreach (var alarm in _alarms)
        {
            if (!InLockdown(alarm, area))
                continue;

            _alarm.ForceAlert(alarm, AtmosAlarmType.Danger);
            EnsureComp<PsyAlarmedComponent>(alarm).EndTime = _timing.CurTime + duration;
        }

        args.Handled = true;
    }

    /// <summary>
    /// Lockdown hits the target's area if the map has areas, otherwise everything nearby.
    /// </summary>
    private bool InLockdown(EntityUid uid, EntityUid? area)
    {
        return area == null || _area.GetArea(uid) == area;
    }
}

/// <summary>
/// An airlock bolted by a psy ability, unbolted and given its safety back at <see cref="EndTime"/>.
/// </summary>
[RegisterComponent, AutoGenerateComponentPause]
public sealed partial class PsyLockedComponent : Component
{
    [DataField(customTypeSerializer: typeof(TimeOffsetSerializer)), AutoPausedField]
    public TimeSpan EndTime;

    [DataField]
    public bool Safety = true;
}

/// <summary>
/// A fire alarm set off by biohazard lockdown.
/// </summary>
[RegisterComponent, AutoGenerateComponentPause]
public sealed partial class PsyAlarmedComponent : Component
{
    [DataField(customTypeSerializer: typeof(TimeOffsetSerializer)), AutoPausedField]
    public TimeSpan EndTime;
}
