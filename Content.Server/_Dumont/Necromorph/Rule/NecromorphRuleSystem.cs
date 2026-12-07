// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Server.Antag;
using Content.Server.GameTicking;
using Content.Server.GameTicking.Rules;
using Content.Server.RoundEnd;
using Content.Server.Station.Systems;
using Content.Shared._Dumont.Necromorph;
using Content.Shared._Dumont.Necromorph.Marker;
using Content.Shared.GameTicking.Components;
using Content.Shared.Mind;
using Robust.Shared.Map;
using Robust.Shared.Random;

namespace Content.Server._Dumont.Necromorph.Rule;

public sealed partial class NecromorphRuleSystem : GameRuleSystem<NecromorphRuleComponent>
{
    [Dependency] private MarkerSystem _marker = default!;
    [Dependency] private RoundEndSystem _roundEnd = default!;
    [Dependency] private SharedMindSystem _mind = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private StationSystem _station = default!;

    protected override void Started(EntityUid uid, NecromorphRuleComponent component, GameRuleComponent gameRule, GameRuleStartedEvent args)
    {
        base.Started(uid, component, gameRule, args);

        if (FindMarkerSpot() is not { } coords)
        {
            Log.Error($"{ToPrettyString(uid)} found nowhere to put the marker");
            ForceEndSelf(uid, gameRule);
            return;
        }

        component.Marker = Spawn(component.MarkerPrototype, coords);
        component.ActivateAt = Timing.CurTime + RobustRandom.Next(component.MinActivation, component.MaxActivation);
        component.NextCheck = Timing.CurTime + component.CheckDelay;
    }

    private EntityCoordinates? FindMarkerSpot()
    {
        var spots = new List<EntityCoordinates>();
        var query = EntityQueryEnumerator<NecromorphMarkerSpawnComponent, TransformComponent>();
        while (query.MoveNext(out _, out _, out var xform))
        {
            spots.Add(xform.Coordinates);
        }

        if (spots.Count > 0)
            return RobustRandom.Pick(spots);

        return TryFindRandomTile(out _, out _, out _, out var coords) ? coords : null;
    }

    [SubscribeLocalEvent]
    private void OnSelectEntity(Entity<NecromorphRuleComponent> ent, ref AntagSelectEntityEvent args)
    {
        if (!TryComp<NecromorphMarkerComponent>(ent.Comp.Marker, out var marker))
            return;

        var markerUid = ent.Comp.Marker.Value;
        var signal = Spawn(marker.SignalPrototype, _transform.GetMapCoordinates(markerUid));
        if (TryComp<MarkerSignalComponent>(signal, out var signalComp))
            _marker.AddSignal((markerUid, marker), (signal, signalComp));
        args.Entity = signal;
    }

    protected override void ActiveTick(EntityUid uid, NecromorphRuleComponent component, GameRuleComponent gameRule, float frameTime)
    {
        base.ActiveTick(uid, component, gameRule, frameTime);

        if (!TryComp<NecromorphMarkerComponent>(component.Marker, out var marker))
            return;

        var now = Timing.CurTime;
        if (component.ActivateAt is { } activateAt && now >= activateAt)
        {
            component.ActivateAt = null;
            _marker.Activate((component.Marker.Value, marker));
        }

        if (!marker.Active || component.CrewDead || now < component.NextCheck)
            return;

        component.NextCheck = now + component.CheckDelay;
        if (AnyCrewAlive())
            return;

        component.CrewDead = true;
        _roundEnd.EndRound();
    }

    private bool AnyCrewAlive()
    {
        foreach (var mind in _mind.GetAliveHumans())
        {
            if (mind.Comp.OwnedEntity is not { } body || HasComp<NecromorphComponent>(body))
                continue;

            if (_station.GetOwningStation(body) != null)
                return true;
        }

        return false;
    }

    protected override void AppendRoundEndText(EntityUid uid, NecromorphRuleComponent component, GameRuleComponent gameRule, ref RoundEndTextAppendEvent args)
    {
        base.AppendRoundEndText(uid, component, gameRule, ref args);

        if (!TryComp<NecromorphMarkerComponent>(component.Marker, out var marker))
        {
            args.AddLine(Loc.GetString("necromorph-round-end-no-marker"));
            return;
        }

        if (component.CrewDead)
            args.AddLine(Loc.GetString("necromorph-round-end-crew-dead"));
        else if (marker.Active)
            args.AddLine(Loc.GetString("necromorph-round-end-active"));
        else
            args.AddLine(Loc.GetString("necromorph-round-end-dormant"));

        args.AddLine(Loc.GetString("necromorph-round-end-stats",
            ("spent", MathF.Floor(marker.Invested)),
            ("necros", marker.Necromorphs.Count)));
    }
}
