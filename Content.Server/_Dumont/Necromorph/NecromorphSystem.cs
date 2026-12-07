// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared._Dumont.Necromorph;
using Content.Shared.Damage;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Systems;
using Robust.Shared.Timing;

namespace Content.Server._Dumont.Necromorph;

/// <summary>
/// Links necromorph bodies to their marker and heals them on corruption.
/// </summary>
public sealed partial class NecromorphSystem : EntitySystem
{
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private CorruptionSystem _corruption = default!;
    [Dependency] private DamageableSystem _damageable = default!;
    [Dependency] private MarkerSignalSystem _signal = default!;
    [Dependency] private MarkerSystem _marker = default!;
    [Dependency] private MobStateSystem _mobState = default!;

    private static readonly TimeSpan HealDelay = TimeSpan.FromSeconds(1);

    [SubscribeLocalEvent]
    private void OnMapInit(Entity<NecromorphComponent> ent, ref MapInitEvent args)
    {
        ent.Comp.NextHeal = _timing.CurTime + HealDelay;
        if (_marker.GetMarker(ent.Comp.Marker) is { } marker)
            _marker.AddNecromorph(marker, ent);
    }

    [SubscribeLocalEvent]
    private void OnTerminating(Entity<NecromorphComponent> ent, ref EntityTerminatingEvent args)
    {
        _signal.Evacuate(ent);
        if (_marker.GetMarker(ent.Comp.Marker) is { } marker)
            _marker.RemoveNecromorph(marker, ent);
    }

    [SubscribeLocalEvent]
    private void OnMobStateChanged(Entity<NecromorphComponent> ent, ref MobStateChangedEvent args)
    {
        if (_marker.GetMarker(ent.Comp.Marker) is not { } marker)
            return;

        if (args.NewMobState == MobState.Dead)
        {
            _signal.Evacuate(ent);
            _marker.RemoveNecromorph(marker, ent);
        }
        else if (args.OldMobState == MobState.Dead)
        {
            _marker.AddNecromorph(marker, ent);
        }
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var now = _timing.CurTime;
        var query = EntityQueryEnumerator<NecromorphComponent>();
        while (query.MoveNext(out var uid, out var comp))
        {
            if (now < comp.NextHeal)
                continue;

            comp.NextHeal = now + HealDelay;
            if (_mobState.IsDead(uid) || !_corruption.IsCorrupted(uid))
                continue;

            _damageable.TryChangeDamage(uid, comp.CorruptionHeal, true, false);
        }
    }
}
