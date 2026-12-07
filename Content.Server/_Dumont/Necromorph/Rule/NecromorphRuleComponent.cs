// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.Prototypes;
using Robust.Shared.Serialization.TypeSerializers.Implementations.Custom;

namespace Content.Server._Dumont.Necromorph.Rule;

/// <summary>
/// Containment: a dormant marker is hidden on the station and wakes up some time into the round.
/// </summary>
[RegisterComponent, Access(typeof(NecromorphRuleSystem)), AutoGenerateComponentPause]
public sealed partial class NecromorphRuleComponent : Component
{
    [DataField]
    public EntProtoId MarkerPrototype = "NecromorphMarker";

    [DataField]
    public EntityUid? Marker;

    [DataField]
    public TimeSpan MinActivation = TimeSpan.FromMinutes(25);

    [DataField]
    public TimeSpan MaxActivation = TimeSpan.FromMinutes(40);

    [DataField(customTypeSerializer: typeof(TimeOffsetSerializer)), AutoPausedField]
    public TimeSpan? ActivateAt;

    /// <summary>
    /// Set once every crewmember on the station is dead after the marker woke up.
    /// </summary>
    [DataField]
    public bool CrewDead;

    [DataField(customTypeSerializer: typeof(TimeOffsetSerializer)), AutoPausedField]
    public TimeSpan NextCheck;

    [DataField]
    public TimeSpan CheckDelay = TimeSpan.FromSeconds(10);
}

/// <summary>
/// Mapping helper, the marker spawns on one of these if any exist.
/// </summary>
[RegisterComponent]
public sealed partial class NecromorphMarkerSpawnComponent : Component;
