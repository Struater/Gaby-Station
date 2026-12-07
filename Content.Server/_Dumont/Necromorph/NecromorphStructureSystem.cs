// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Server.Chat.Managers;
using Content.Server.Pinpointer;
using Content.Shared._Dumont.Necromorph;
using Content.Shared._Dumont.Necromorph.Corruption;
using Content.Shared._Dumont.Necromorph.Marker;
using Content.Shared._Shitmed.Body;
using Content.Shared._Shitmed.Medical.Surgery.Wounds.Components;
using Content.Shared.Body.Components;
using Content.Shared.Body.Organ;
using Content.Shared.Body.Part;
using Content.Shared.Body.Systems;
using Content.Shared.Buckle;
using Content.Shared.Buckle.Components;
using Content.Shared.Coordinates.Helpers;
using Content.Shared.Damage;
using Content.Shared.Examine;
using Content.Shared.Humanoid;
using Content.Shared.Maps;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Content.Shared.Physics;
using Content.Shared.Popups;
using Content.Shared.Silicons.Borgs.Components;
using Content.Shared.Verbs;
using Content.Shared.Weapons.Ranged.Systems;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Physics.Components;
using Robust.Shared.Physics.Events;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;
using Robust.Shared.Timing;

namespace Content.Server._Dumont.Necromorph;

/// <summary>
/// Placing necromorph structures and what each of them does.
/// </summary>
public sealed partial class NecromorphStructureSystem : EntitySystem
{
    [Dependency] private IChatManager _chat = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private CorruptionSystem _corruption = default!;
    [Dependency] private DamageableSystem _damageable = default!;
    [Dependency] private EntityLookupSystem _lookup = default!;
    [Dependency] private ExamineSystemShared _examine = default!;
    [Dependency] private MarkerSignalSystem _signal = default!;
    [Dependency] private MarkerSystem _marker = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private NavMapSystem _navMap = default!;
    [Dependency] private SharedAppearanceSystem _appearance = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private SharedBodySystem _body = default!;
    [Dependency] private SharedBuckleSystem _buckle = default!;
    [Dependency] private SharedGunSystem _gun = default!;
    [Dependency] private SharedMapSystem _map = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private TurfSystem _turf = default!;
    [Dependency] private EntityQuery<BiomassComponent> _biomassQuery = default!;
    [Dependency] private EntityQuery<NecromorphStructureComponent> _structureQuery = default!;

    private static readonly TimeSpan TickDelay = TimeSpan.FromSeconds(1);

    private static readonly SoundSpecifier HissSound = new SoundPathSpecifier("/Audio/Animals/snake_hiss.ogg");

    /// <summary>
    /// How far a sentient creature has to be to not block placing hidden structures.
    /// </summary>
    private const float SightRange = 9f;

    private readonly HashSet<Entity<MobStateComponent>> _mobs = new();
    private readonly HashSet<Entity<BiomassComponent>> _producers = new();

    private TimeSpan _nextTick;

    #region Placing

    [SubscribeLocalEvent]
    private void OnPlace(Entity<MarkerSignalComponent> ent, ref PlaceNecromorphStructureEvent args)
    {
        if (_marker.GetMarker(ent.Comp.Marker) is not { } marker)
            return;

        if (!ProtoMan.TryIndex(args.Structure, out var proto) ||
            !proto.TryGetComponent<NecromorphStructureComponent>(out var structure, EntityManager.ComponentFactory))
        {
            Log.Error($"Tried to place {args.Structure} which isn't a necromorph structure");
            return;
        }

        if (structure.MarkerOnly && !HasComp<MarkerMasterSignalComponent>(ent))
        {
            _popup.PopupEntity(Loc.GetString("necro-structure-marker-only"), ent, ent);
            return;
        }

        if (!_signal.HasBiomass(ent, structure.Cost, structure.MarkerOnly))
        {
            _popup.PopupEntity(Loc.GetString("necro-structure-no-biomass"), ent, ent);
            return;
        }

        var coords = args.Target.SnapToGrid(EntityManager);
        if (CanPlace(args.Structure, structure, coords, out var facing) is { } reason)
        {
            _popup.PopupEntity(Loc.GetString(reason), ent, ent);
            return;
        }

        var spawned = Spawn(args.Structure, coords);
        _transform.SetLocalRotation(spawned, facing.ToAngle());
        _signal.SpendBiomass(ent, structure.Cost);
        args.Handled = true;
    }

    /// <summary>
    /// Returns a loc id for why the structure can't go there, or null if it can.
    /// </summary>
    private LocId? CanPlace(EntProtoId id, NecromorphStructureComponent structure, EntityCoordinates coords, out Direction facing)
    {
        facing = Direction.South;
        if (_transform.GetGrid(coords) is not { } grid || !TryComp<MapGridComponent>(grid, out var gridComp))
            return "necro-structure-no-tile";

        var indices = _map.TileIndicesFor(grid, gridComp, coords);
        if (!_map.TryGetTileRef(grid, gridComp, indices, out var tile) || _turf.IsTileBlocked(tile, CollisionGroup.Impassable))
            return "necro-structure-blocked";

        if (_corruption.GetCorruption(grid, gridComp, indices) == null)
            return "necro-structure-not-corrupted";

        var anchored = _map.GetAnchoredEntitiesEnumerator(grid, gridComp, indices);
        while (anchored.MoveNext(out var uid))
        {
            if (_structureQuery.HasComp(uid))
                return "necro-structure-occupied";
        }

        if (structure.SameDistance > 0)
        {
            foreach (var other in _lookup.GetEntitiesInRange<NecromorphStructureComponent>(coords, structure.SameDistance + 0.5f))
            {
                if (MetaData(other).EntityPrototype?.ID == id.Id)
                    return "necro-structure-too-close";
            }
        }

        if (!structure.CanPlaceInSight && IsSeen(coords))
            return "necro-structure-seen";

        if (structure.RequireWall)
        {
            if (FindWall(grid, gridComp, indices) is not { } wall)
                return "necro-structure-no-wall";

            facing = wall.GetOpposite();
        }

        return null;
    }

    private Direction? FindWall(EntityUid grid, MapGridComponent gridComp, Vector2i indices)
    {
        foreach (var dir in new[] { Direction.North, Direction.South, Direction.East, Direction.West })
        {
            var neighbor = indices + dir.ToIntVec();
            if (_map.TryGetTileRef(grid, gridComp, neighbor, out var tile) && _turf.IsTileBlocked(tile, CollisionGroup.Impassable))
                return dir;
        }

        return null;
    }

    /// <summary>
    /// True if a conscious player who isn't part of the horde can see the spot.
    /// </summary>
    private bool IsSeen(EntityCoordinates coords)
    {
        var map = _transform.ToMapCoordinates(coords);
        _mobs.Clear();
        _lookup.GetEntitiesInRange(coords, SightRange, _mobs);
        foreach (var mob in _mobs)
        {
            if (HasComp<NecromorphComponent>(mob) || !HasComp<ActorComponent>(mob) || !_mobState.IsAlive(mob, mob.Comp))
                continue;

            if (_examine.InRangeUnOccluded(_transform.GetMapCoordinates(mob), map, SightRange, null))
                return true;
        }

        return false;
    }

    /// <summary>
    /// Adds a structure to the marker's lists so it can be jumped to and produce biomass.
    /// </summary>
    private void Register(EntityUid uid, Entity<NecromorphMarkerComponent> marker)
    {
        if (TryComp<CorruptionNodeComponent>(uid, out var node))
            _corruption.InitNode((uid, node), marker);

        if (HasComp<NestComponent>(uid))
            marker.Comp.SpawnPoints.Add(uid);

        if (HasComp<CorruptionEyeComponent>(uid))
            marker.Comp.Eyes.Add(uid);

        if (HasComp<HarvesterComponent>(uid) || HasComp<MawComponent>(uid))
            marker.Comp.Producers.Add(uid);
    }

    [SubscribeLocalEvent]
    private void OnStructureMapInit(Entity<NecromorphStructureComponent> ent, ref MapInitEvent args)
    {
        // there is only ever one marker in practice
        if (_marker.GetMarker(ent.Comp.Marker) is not { } marker)
            return;

        ent.Comp.Marker = marker;
        Register(ent, marker);
    }

    [SubscribeLocalEvent]
    private void OnStructureShutdown(Entity<NecromorphStructureComponent> ent, ref ComponentShutdown args)
    {
        if (_marker.GetMarker(ent.Comp.Marker) is not { } marker)
            return;

        marker.Comp.SpawnPoints.Remove(ent);
        marker.Comp.Eyes.Remove(ent);
        marker.Comp.Producers.Remove(ent);
    }

    #endregion

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var now = _timing.CurTime;
        UpdateCysts(now);
        UpdateMaws(now);

        if (now < _nextTick)
            return;

        _nextTick = now + TickDelay;
        var seconds = (float) TickDelay.TotalSeconds;

        var query = EntityQueryEnumerator<NecromorphStructureComponent>();
        while (query.MoveNext(out var uid, out var comp))
        {
            if (_corruption.IsCorrupted(uid))
            {
                _corruption.Regenerate(uid, comp.Growth * seconds);
                continue;
            }

            if (comp.DieOffCorruption)
                QueueDel(uid);
            else
                _damageable.TryChangeDamage(uid, comp.Decay * seconds, true, false);
        }

        var maws = EntityQueryEnumerator<MawComponent, StrapComponent>();
        while (maws.MoveNext(out var uid, out var maw, out var strap))
        {
            Chew((uid, maw, strap));
        }

        UpdateEyes(now);
        UpdateNests(now);
        UpdateHarvesters(now);
    }

    #region Eye

    private void UpdateEyes(TimeSpan now)
    {
        var query = EntityQueryEnumerator<CorruptionEyeComponent, NecromorphStructureComponent>();
        while (query.MoveNext(out var uid, out var eye, out var structure))
        {
            if (FindPrey(uid, eye.Range) is not { } prey)
                continue;

            eye.LastSighting = now;
            Dirty(uid, eye);

            if (_marker.GetMarker(structure.Marker) is not { } marker || now < marker.Comp.NextEyeNotify)
                continue;

            marker.Comp.NextEyeNotify = now + marker.Comp.EyeNotifyDelay;
            _popup.PopupEntity(Loc.GetString("necro-eye-watched"), prey, prey, PopupType.MediumCaution);
            _audio.PlayEntity(HissSound, prey, prey);

            var message = Loc.GetString("necro-eye-sighting", ("location", _navMap.GetNearestBeaconString(uid)));
            foreach (var signal in marker.Comp.Signals)
            {
                if (TryComp<ActorComponent>(signal, out var actor))
                    _chat.DispatchServerMessage(actor.PlayerSession, message);
            }
        }
    }

    private EntityUid? FindPrey(EntityUid uid, float range)
    {
        var coords = Transform(uid).Coordinates;
        _mobs.Clear();
        _lookup.GetEntitiesInRange(coords, range, _mobs);
        foreach (var mob in _mobs)
        {
            if (!HasComp<HumanoidAppearanceComponent>(mob) || HasComp<NecromorphComponent>(mob) || !_mobState.IsAlive(mob, mob.Comp))
                continue;

            if (_examine.InRangeUnOccluded(uid, mob, range))
                return mob;
        }

        return null;
    }

    #endregion

    #region Cyst

    private void UpdateCysts(TimeSpan now)
    {
        var query = EntityQueryEnumerator<CystComponent>();
        while (query.MoveNext(out var uid, out var cyst))
        {
            if (now < cyst.NextFire)
                continue;

            _appearance.SetData(uid, CystVisuals.Ready, true);
            if (FindCystTarget((uid, cyst)) is not { } target)
                continue;

            cyst.NextFire = now + cyst.Cooldown;
            _appearance.SetData(uid, CystVisuals.Ready, false);

            var xform = Transform(uid);
            var from = _transform.GetMapCoordinates(uid, xform);
            var to = _transform.GetMapCoordinates(target);
            var projectile = Spawn(cyst.Projectile, from);
            _gun.ShootProjectile(projectile, to.Position - from.Position, Vector2.Zero, uid, uid, cyst.ProjectileSpeed);
            _audio.PlayPvs(cyst.FireSound, uid);
        }
    }

    private EntityUid? FindCystTarget(Entity<CystComponent> ent)
    {
        var xform = Transform(ent);
        var pos = _transform.GetWorldPosition(xform);
        var forward = _transform.GetWorldRotation(xform).ToWorldVec();
        var halfAngle = MathHelper.DegreesToRadians(ent.Comp.Angle / 2f);

        _mobs.Clear();
        _lookup.GetEntitiesInRange(xform.Coordinates, ent.Comp.Range, _mobs);
        foreach (var mob in _mobs)
        {
            if (HasComp<NecromorphComponent>(mob) || !_mobState.IsAlive(mob, mob.Comp))
                continue;

            var dir = _transform.GetWorldPosition(mob) - pos;
            if (dir.LengthSquared() < 0.01f)
                continue;

            var angle = MathF.Acos(Math.Clamp(Vector2.Dot(Vector2.Normalize(dir), forward), -1f, 1f));
            if (angle > halfAngle)
                continue;

            if (_examine.InRangeUnOccluded(ent, mob, ent.Comp.Range))
                return mob;
        }

        return null;
    }

    #endregion

    #region Maw

    private void UpdateMaws(TimeSpan now)
    {
        var query = EntityQueryEnumerator<MawComponent>();
        while (query.MoveNext(out var uid, out var maw))
        {
            foreach (var (victim, grabAt) in maw.PendingGrabs)
            {
                if (now < grabAt)
                    continue;

                maw.PendingGrabs.Remove(victim);
                if (!TerminatingOrDeleted(victim) && OnTile(uid, victim) && CanGrab(victim))
                {
                    _popup.PopupEntity(Loc.GetString("necro-maw-dragged", ("maw", uid), ("victim", victim)), victim, PopupType.LargeCaution);
                    _buckle.TryBuckle(victim, null, uid, popup: false);
                }
                break; // modified the dictionary
            }
        }
    }

    [SubscribeLocalEvent]
    private void OnMawStartCollide(Entity<MawComponent> ent, ref StartCollideEvent args)
    {
        var victim = args.OtherEntity;
        if (ent.Comp.PendingGrabs.ContainsKey(victim) || !CanGrab(victim))
            return;

        ent.Comp.PendingGrabs[victim] = _timing.CurTime + ent.Comp.GrabDelay;
        _popup.PopupEntity(Loc.GetString("necro-maw-reach", ("maw", ent.Owner), ("victim", victim)), victim, PopupType.MediumCaution);
    }

    private bool CanGrab(EntityUid victim)
    {
        if (!TryComp<MobStateComponent>(victim, out var mobState) || HasComp<BorgChassisComponent>(victim))
            return false;

        if (HasComp<NecromorphComponent>(victim) && !_mobState.IsDead(victim, mobState))
            return false;

        return !TryComp<BuckleComponent>(victim, out var buckle) || !buckle.Buckled;
    }

    private bool OnTile(EntityUid uid, EntityUid other)
    {
        var a = _transform.GetMapCoordinates(uid);
        var b = _transform.GetMapCoordinates(other);
        return a.MapId == b.MapId && (a.Position - b.Position).LengthSquared() < 0.5f;
    }

    /// <summary>
    /// Chews on everything buckled to the maw, called every second.
    /// </summary>
    private void Chew(Entity<MawComponent, StrapComponent> ent)
    {
        foreach (var victim in new List<EntityUid>(ent.Comp2.BuckledEntities))
        {
            if (TryComp<BodyComponent>(victim, out var body) && body.BodyType == BodyType.Complex)
                ChewBody(ent, (victim, body));
            else
                ChewAnimal(ent, victim);
        }

        _appearance.SetData(ent, MawVisuals.Eating, ent.Comp2.BuckledEntities.Count > 0);
    }

    private void ChewBody(Entity<MawComponent, StrapComponent> ent, Entity<BodyComponent> victim)
    {
        var necro = HasComp<NecromorphComponent>(victim);
        var multiplier = necro ? 1f : 1.1f;

        EntityUid? torso = null;
        var limbs = new List<EntityUid>();
        foreach (var part in _body.GetBodyChildren(victim, victim.Comp))
        {
            if (part.Component.PartType == BodyPartType.Chest)
                torso = part.Id;
            else
                limbs.Add(part.Id);
        }

        if (limbs.Count == 0)
        {
            if (torso is { } chest)
                ent.Comp1.Processing += GetBiomass(chest) * multiplier;

            if (necro)
                QueueDel(victim);
            else
                _body.GibBody(victim, body: victim.Comp);
            return;
        }

        var partId = _random.Pick(limbs);
        if (!TryComp<DamageableComponent>(partId, out var partDamage))
            return;

        // dismember once the limb is almost destroyed, otherwise keep gnawing
        if (IsMangled(partId))
        {
            ent.Comp1.Processing += GetBiomass(partId) * multiplier;
            _body.TryDetachPart(partId);
            if (necro)
                QueueDel(partId);
            return;
        }

        if (!necro)
            ent.Comp1.Processing += 0.02f;
        _damageable.TryChangeDamage(partId, ent.Comp1.Bite, true, false, partDamage);
    }

    private void ChewAnimal(Entity<MawComponent, StrapComponent> ent, EntityUid victim)
    {
        var mass = TryComp<PhysicsComponent>(victim, out var physics) ? physics.FixturesMass : 10f;
        if (!_mobState.IsDead(victim))
        {
            _damageable.TryChangeDamage(victim, ent.Comp1.Bite * 2f, true, false);
            ent.Comp1.Processing += mass * ent.Comp1.AnimalBiteBiomass;
            return;
        }

        ent.Comp1.Processing += mass * ent.Comp1.AnimalBiteBiomass * 10f;
        QueueDel(victim);
    }

    /// <summary>
    /// A limb counts as mangled once it lost 80% of its integrity, the maw tears it off then.
    /// </summary>
    private bool IsMangled(EntityUid part)
    {
        return TryComp<WoundableComponent>(part, out var woundable) &&
            woundable.WoundableIntegrity <= woundable.IntegrityCap * 0.2f;
    }

    #endregion

    /// <summary>
    /// How much biomass something gives when eaten or absorbed.
    /// </summary>
    public float GetBiomass(EntityUid uid)
    {
        if (_biomassQuery.TryComp(uid, out var biomass))
            return biomass.Biomass;

        if (TryComp<BodyPartComponent>(uid, out var part))
        {
            return part.PartType switch
            {
                BodyPartType.Chest => 16f,
                BodyPartType.Head => 8f,
                BodyPartType.Arm or BodyPartType.Leg => 6f,
                _ => 5f
            };
        }

        return HasComp<OrganComponent>(uid) ? 1f : 0f;
    }

    #region Nest

    private void UpdateNests(TimeSpan now)
    {
        var query = EntityQueryEnumerator<NestComponent>();
        while (query.MoveNext(out var uid, out var nest))
        {
            if (nest.NextGrow is not { } grow || now < grow)
                continue;

            nest.Available++;
            nest.NextGrow = nest.Available + nest.Alive.Count < nest.Max ? now + nest.Delay : null;
            Dirty(uid, nest);
        }
    }

    [SubscribeLocalEvent]
    private void OnNestVerbs(Entity<NestComponent> ent, ref GetVerbsEvent<Verb> args)
    {
        if (!TryComp<MarkerSignalComponent>(args.User, out var signal) || _marker.GetMarker(signal.Marker) is not { } marker)
            return;

        var user = args.User;
        if (ent.Comp.Class == null && HasComp<MarkerMasterSignalComponent>(user))
        {
            foreach (var id in marker.Comp.Classes)
            {
                var proto = ProtoMan.Index(id);
                if (!proto.NestAllowed)
                    continue;

                args.Verbs.Add(new Verb
                {
                    Text = Loc.GetString("necro-nest-verb-grow", ("name", ProtoMan.Index(proto.Entity).Name), ("cost", proto.Cost)),
                    Category = VerbCategory.SelectType,
                    Act = () => SetNestClass(ent, marker, user, id)
                });
            }
        }

        if (ent.Comp.Class == null)
            return;

        args.Verbs.Add(new Verb
        {
            Text = Loc.GetString("necro-nest-verb-possess"),
            Act = () => PossessFromNest(ent, marker, (user, signal)),
            Priority = 2
        });
    }

    private void SetNestClass(Entity<NestComponent> ent, Entity<NecromorphMarkerComponent> marker, EntityUid user, ProtoId<NecromorphClassPrototype> id)
    {
        if (ent.Comp.Class != null || !ProtoMan.TryIndex(id, out var proto) || !proto.NestAllowed)
            return;

        if (marker.Comp.Biomass < proto.Cost)
        {
            _popup.PopupEntity(Loc.GetString("necro-structure-no-biomass"), user, user);
            return;
        }

        ent.Comp.Class = id;
        ent.Comp.NextGrow = _timing.CurTime + ent.Comp.Delay;
        Dirty(ent);
    }

    private void PossessFromNest(Entity<NestComponent> ent, Entity<NecromorphMarkerComponent> marker, Entity<MarkerSignalComponent> signal)
    {
        if (ent.Comp.Class is not { } id || !ProtoMan.TryIndex(id, out var proto))
            return;

        if (ent.Comp.Alive.Count >= ent.Comp.Max)
        {
            _popup.PopupEntity(Loc.GetString("necro-nest-all-possessed"), signal, signal);
            return;
        }

        if (ent.Comp.Available <= 0)
        {
            _popup.PopupEntity(Loc.GetString("necro-nest-empty"), signal, signal);
            return;
        }

        var mob = Spawn(proto.Entity, Transform(ent).Coordinates);
        if (!TryComp<NecromorphComponent>(mob, out var necro))
        {
            Del(mob);
            return;
        }

        _marker.AddNecromorph(marker, (mob, necro));
        if (!_signal.TryPossess(signal, (mob, necro)))
        {
            Del(mob);
            return;
        }

        ent.Comp.Available--;
        ent.Comp.Alive.Add(mob);
        if (ent.Comp.NextGrow == null && ent.Comp.Available + ent.Comp.Alive.Count < ent.Comp.Max)
            ent.Comp.NextGrow = _timing.CurTime + ent.Comp.Delay;
        Dirty(ent);
        EnsureComp<NestSpawnedComponent>(mob).Nest = ent;
    }

    [SubscribeLocalEvent]
    private void OnNestSpawnDied(Entity<NestSpawnedComponent> ent, ref MobStateChangedEvent args)
    {
        if (args.NewMobState == MobState.Dead)
            ReleaseNestSpawn(ent);
    }

    [SubscribeLocalEvent]
    private void OnNestSpawnTerminating(Entity<NestSpawnedComponent> ent, ref EntityTerminatingEvent args)
    {
        ReleaseNestSpawn(ent);
    }

    private void ReleaseNestSpawn(Entity<NestSpawnedComponent> ent)
    {
        if (!TryComp<NestComponent>(ent.Comp.Nest, out var nest) || !nest.Alive.Remove(ent))
            return;

        if (nest.NextGrow == null && nest.Available + nest.Alive.Count < nest.Max)
            nest.NextGrow = _timing.CurTime + nest.Delay;
        Dirty(ent.Comp.Nest.Value, nest);
    }

    [SubscribeLocalEvent]
    private void OnNestExamined(Entity<NestComponent> ent, ref ExaminedEvent args)
    {
        if (!HasComp<MarkerSignalComponent>(args.Examiner))
            return;

        if (ent.Comp.Class is not { } id)
        {
            args.PushMarkup(Loc.GetString("necro-nest-examine-empty"));
            return;
        }

        var name = ProtoMan.Index(ProtoMan.Index(id).Entity).Name;
        args.PushMarkup(Loc.GetString("necro-nest-examine", ("name", name), ("count", ent.Comp.Available)));
        if (ent.Comp.NextGrow is { } grow)
            args.PushMarkup(Loc.GetString("necro-nest-examine-next", ("seconds", (int) (grow - _timing.CurTime).TotalSeconds)));
        else
            args.PushMarkup(Loc.GetString("necro-nest-examine-full"));
    }

    #endregion

    #region Harvester

    private void UpdateHarvesters(TimeSpan now)
    {
        var query = EntityQueryEnumerator<HarvesterComponent>();
        while (query.MoveNext(out var uid, out var harvester))
        {
            var corrupted = _corruption.IsCorrupted(uid);
            if (!corrupted)
            {
                if (harvester.Active || harvester.ActivateAt != null)
                    Deactivate((uid, harvester));
                continue;
            }

            if (harvester.Active)
                continue;

            if (harvester.ActivateAt is not { } at)
            {
                harvester.ActivateAt = now + harvester.ActivationDelay;
                continue;
            }

            if (now < at)
                continue;

            harvester.ActivateAt = null;
            harvester.Active = true;
            harvester.Rate = 0f;

            _producers.Clear();
            _lookup.GetEntitiesInRange(Transform(uid).Coordinates, harvester.Range, _producers);
            foreach (var producer in _producers)
            {
                if (producer.Comp.Produce <= 0f || HasComp<HarvestedComponent>(producer))
                    continue;

                if (!_examine.InRangeUnOccluded(uid, producer, harvester.Range))
                    continue;

                EnsureComp<HarvestedComponent>(producer).Harvester = uid;
                harvester.Harvesting.Add(producer);
                harvester.Rate += producer.Comp.Produce;
            }

            _appearance.SetData(uid, HarvesterVisuals.Active, true);
        }
    }

    private void Deactivate(Entity<HarvesterComponent> ent)
    {
        ent.Comp.Active = false;
        ent.Comp.ActivateAt = null;
        ent.Comp.Rate = 0f;
        foreach (var producer in ent.Comp.Harvesting)
        {
            RemComp<HarvestedComponent>(producer);
        }
        ent.Comp.Harvesting.Clear();
        _appearance.SetData(ent, HarvesterVisuals.Active, false);
    }

    [SubscribeLocalEvent]
    private void OnHarvesterShutdown(Entity<HarvesterComponent> ent, ref ComponentShutdown args)
    {
        Deactivate(ent);
    }

    [SubscribeLocalEvent]
    private void OnHarvestedShutdown(Entity<HarvestedComponent> ent, ref ComponentShutdown args)
    {
        if (!TryComp<HarvesterComponent>(ent.Comp.Harvester, out var harvester) || !harvester.Harvesting.Remove(ent))
            return;

        if (_biomassQuery.TryComp(ent, out var biomass))
            harvester.Rate -= biomass.Produce;
    }

    #endregion
}

/// <summary>
/// A necromorph grown by a nest, frees up a slot when it dies.
/// </summary>
[RegisterComponent]
public sealed partial class NestSpawnedComponent : Component
{
    [DataField]
    public EntityUid? Nest;
}

/// <summary>
/// Being drained by a harvester, so no other harvester can drain it.
/// </summary>
[RegisterComponent]
public sealed partial class HarvestedComponent : Component
{
    [DataField]
    public EntityUid? Harvester;
}
