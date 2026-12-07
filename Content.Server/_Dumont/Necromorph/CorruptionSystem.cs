// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Server.Spreader;
using Content.Shared._Dumont.Necromorph.Corruption;
using Content.Shared._Dumont.Necromorph.Marker;
using Content.Shared.Damage;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Timing;

namespace Content.Server._Dumont.Necromorph;

/// <summary>
/// Spreads corruption from nodes, grows it and rots it away once nothing keeps it alive.
/// </summary>
public sealed partial class CorruptionSystem : EntitySystem
{
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private DamageableSystem _damageable = default!;
    [Dependency] private MarkerSystem _marker = default!;
    [Dependency] private SharedAppearanceSystem _appearance = default!;
    [Dependency] private SharedMapSystem _map = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private EntityQuery<CorruptionComponent> _corruptionQuery = default!;
    [Dependency] private EntityQuery<CorruptionNodeComponent> _nodeQuery = default!;
    [Dependency] private EntityQuery<DamageableComponent> _damageableQuery = default!;

    private static readonly TimeSpan TickDelay = TimeSpan.FromSeconds(1);

    private TimeSpan _nextTick;

    [SubscribeLocalEvent]
    private void OnMapInit(Entity<CorruptionComponent> ent, ref MapInitEvent args)
    {
        EnsureComp<ActiveCorruptionComponent>(ent);
        UpdateVisuals(ent);
    }

    [SubscribeLocalEvent]
    private void OnTerminating(Entity<CorruptionComponent> ent, ref EntityTerminatingEvent args)
    {
        if (!_nodeQuery.TryComp(ent.Comp.Node, out var node))
            return;

        node.Remaining++;
        node.Tiles.Remove(ent);

        if (node.RegrowDelay is not { } delay)
            return;

        // only regrows the tile under the node itself
        var pos = _transform.GetMapCoordinates(ent);
        var nodePos = _transform.GetMapCoordinates(ent.Comp.Node.Value);
        if (pos.MapId == nodePos.MapId && (pos.Position - nodePos.Position).LengthSquared() < 0.25f)
            node.NextRegrow = _timing.CurTime + delay;
    }

    [SubscribeLocalEvent]
    private void OnDamageChanged(Entity<CorruptionComponent> ent, ref DamageChangedEvent args)
    {
        if (args.DamageIncreased)
            EnsureComp<ActiveCorruptionComponent>(ent);
        UpdateVisuals(ent);
    }

    [SubscribeLocalEvent]
    private void OnSpread(Entity<CorruptionComponent> ent, ref SpreadNeighborsEvent args)
    {
        if (args.NeighborFreeTiles.Count == 0)
        {
            RemCompDeferred<ActiveEdgeSpreaderComponent>(ent);
            return;
        }

        // only spreads once fully grown
        if (ent.Comp.Node == null || HasComp<ActiveCorruptionComponent>(ent))
            return;

        foreach (var (grid, tile) in args.NeighborFreeTiles)
        {
            if (FindNode(ent.Comp.Node.Value, _nodeQuery.CompOrNull(ent.Comp.Node.Value)?.Marker, tile.GridUid, tile.GridIndices) is not { } node)
                continue;

            SpawnCorruption(node, tile.GridUid, grid, tile.GridIndices);
            if (--args.Updates <= 0)
                return;
        }
    }

    [SubscribeLocalEvent]
    private void OnNodeShutdown(Entity<CorruptionNodeComponent> ent, ref ComponentShutdown args)
    {
        if (_marker.GetMarker(ent.Comp.Marker) is { } marker)
            marker.Comp.Nodes.Remove(ent);

        foreach (var tile in ent.Comp.Tiles)
        {
            if (!_corruptionQuery.TryComp(tile, out var corruption))
                continue;

            corruption.Node = null;
            var xform = Transform(tile);
            if (xform.GridUid is { } grid &&
                TryComp<MapGridComponent>(grid, out var gridComp) &&
                FindNode(ent, ent.Comp.Marker, grid, _map.TileIndicesFor(grid, gridComp, xform.Coordinates)) is { } node)
            {
                SetNode((tile, corruption), node);
            }

            EnsureComp<ActiveCorruptionComponent>(tile);
        }

        ent.Comp.Tiles.Clear();
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var now = _timing.CurTime;
        if (now < _nextTick)
            return;

        _nextTick = now + TickDelay;
        var seconds = (float) TickDelay.TotalSeconds;

        var query = EntityQueryEnumerator<ActiveCorruptionComponent, CorruptionComponent>();
        while (query.MoveNext(out var uid, out _, out var comp))
        {
            if (comp.Node == null)
            {
                _damageable.TryChangeDamage(uid, comp.Decay * seconds, true, false);
                continue;
            }

            if (!Regenerate(uid, comp.Growth * seconds))
                continue;

            RemCompDeferred<ActiveCorruptionComponent>(uid);
            EnsureComp<ActiveEdgeSpreaderComponent>(uid);
        }

        var nodes = EntityQueryEnumerator<CorruptionNodeComponent>();
        while (nodes.MoveNext(out var uid, out var node))
        {
            if (node.NextRegrow is not { } regrow || now < regrow)
                continue;

            node.NextRegrow = null;
            ClaimTile((uid, node));
        }
    }

    /// <summary>
    /// Heals damage evenly across its types. Returns true once there's no damage left.
    /// </summary>
    public bool Regenerate(EntityUid uid, float amount)
    {
        if (!_damageableQuery.TryComp(uid, out var damageable))
            return true;

        var total = damageable.TotalDamage.Float();
        if (total <= 0f)
            return true;

        var heal = damageable.Damage * (-MathF.Min(amount, total) / total);
        _damageable.TryChangeDamage(uid, heal, true, false, damageable);
        return damageable.TotalDamage <= 0;
    }

    /// <summary>
    /// Links a node to its marker and covers its own tile with corruption.
    /// </summary>
    public void InitNode(Entity<CorruptionNodeComponent> ent, Entity<NecromorphMarkerComponent> marker)
    {
        ent.Comp.Marker = marker;
        marker.Comp.Nodes.Add(ent);
        ClaimTile(ent);
    }

    private void ClaimTile(Entity<CorruptionNodeComponent> ent)
    {
        var xform = Transform(ent);
        if (xform.GridUid is not { } grid || !TryComp<MapGridComponent>(grid, out var gridComp))
            return;

        var indices = _map.TileIndicesFor(grid, gridComp, xform.Coordinates);
        if (GetCorruption(grid, gridComp, indices) is { } existing)
        {
            SetNode((existing, _corruptionQuery.Comp(existing)), ent);
            return;
        }

        SpawnCorruption(ent, grid, gridComp, indices);
    }

    private void SpawnCorruption(Entity<CorruptionNodeComponent> node, EntityUid grid, MapGridComponent gridComp, Vector2i indices)
    {
        var uid = Spawn(node.Comp.Corruption, _map.GridTileToLocal(grid, gridComp, indices));
        if (!_corruptionQuery.TryComp(uid, out var comp))
        {
            Log.Error($"{ToPrettyString(node)} spawned {ToPrettyString(uid)} which isn't corruption");
            Del(uid);
            return;
        }

        SetNode((uid, comp), node);
    }

    private void SetNode(Entity<CorruptionComponent> ent, Entity<CorruptionNodeComponent> node)
    {
        if (_nodeQuery.TryComp(ent.Comp.Node, out var old))
        {
            old.Remaining++;
            old.Tiles.Remove(ent);
        }

        ent.Comp.Node = node;
        node.Comp.Remaining--;
        node.Comp.Tiles.Add(ent);
        EnsureComp<ActiveCorruptionComponent>(ent);
    }

    /// <summary>
    /// Finds a node that can keep a tile alive, preferring the one that spread to it.
    /// </summary>
    private Entity<CorruptionNodeComponent>? FindNode(EntityUid preferred, EntityUid? marker, EntityUid grid, Vector2i indices)
    {
        if (_nodeQuery.TryComp(preferred, out var preferredComp) && CanSupport((preferred, preferredComp), grid, indices))
            return (preferred, preferredComp);

        if (_marker.GetMarker(marker) is not { } markerEnt)
            return null;

        foreach (var node in markerEnt.Comp.Nodes)
        {
            if (node != preferred && _nodeQuery.TryComp(node, out var nodeComp) && CanSupport((node, nodeComp), grid, indices))
                return (node, nodeComp);
        }

        return null;
    }

    private bool CanSupport(Entity<CorruptionNodeComponent> node, EntityUid grid, Vector2i indices)
    {
        if (node.Comp.Remaining <= 0 || TerminatingOrDeleted(node))
            return false;

        var xform = Transform(node);
        if (xform.GridUid != grid || !TryComp<MapGridComponent>(grid, out var gridComp))
            return false;

        var delta = _map.TileIndicesFor(grid, gridComp, xform.Coordinates) - indices;
        return Math.Max(Math.Abs(delta.X), Math.Abs(delta.Y)) <= node.Comp.Range;
    }

    public EntityUid? GetCorruption(EntityUid grid, MapGridComponent gridComp, Vector2i indices)
    {
        var anchored = _map.GetAnchoredEntitiesEnumerator(grid, gridComp, indices);
        while (anchored.MoveNext(out var uid))
        {
            if (_corruptionQuery.HasComp(uid))
                return uid;
        }

        return null;
    }

    public EntityUid? GetCorruption(EntityCoordinates coords)
    {
        if (_transform.GetGrid(coords) is not { } grid || !TryComp<MapGridComponent>(grid, out var gridComp))
            return null;

        return GetCorruption(grid, gridComp, _map.TileIndicesFor(grid, gridComp, coords));
    }

    public bool IsCorrupted(EntityCoordinates coords)
    {
        return GetCorruption(coords) != null;
    }

    public bool IsCorrupted(EntityUid uid)
    {
        return IsCorrupted(Transform(uid).Coordinates);
    }

    /// <summary>
    /// True if the tile or any around it in a range is corrupted.
    /// </summary>
    public bool IsNearCorruption(EntityCoordinates coords, int range)
    {
        if (_transform.GetGrid(coords) is not { } grid || !TryComp<MapGridComponent>(grid, out var gridComp))
            return false;

        var center = _map.TileIndicesFor(grid, gridComp, coords);
        for (var x = -range; x <= range; x++)
        {
            for (var y = -range; y <= range; y++)
            {
                if (GetCorruption(grid, gridComp, center + new Vector2i(x, y)) != null)
                    return true;
            }
        }

        return false;
    }

    private void UpdateVisuals(Entity<CorruptionComponent> ent)
    {
        if (!_damageableQuery.TryComp(ent, out var damageable))
            return;

        var integrity = Math.Clamp(1f - damageable.TotalDamage.Float() / ent.Comp.MaxIntegrity, 0f, 1f);
        _appearance.SetData(ent, CorruptionVisuals.Integrity, integrity);
    }
}

/// <summary>
/// Corruption that is still growing or rotting away.
/// </summary>
[RegisterComponent]
public sealed partial class ActiveCorruptionComponent : Component;
