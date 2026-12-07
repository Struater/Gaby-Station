// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.Audio;
using Robust.Shared.GameStates;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization.TypeSerializers.Implementations.Custom;

namespace Content.Shared._Dumont.Necromorph.Marker;

/// <summary>
/// A disembodied eye serving a marker. Spends psy on abilities and biomass on corruption.
/// </summary>
[RegisterComponent, NetworkedComponent]
[AutoGenerateComponentState, AutoGenerateComponentPause]
public sealed partial class MarkerSignalComponent : Component
{
    [DataField, AutoNetworkedField]
    public EntityUid? Marker;

    [DataField, AutoNetworkedField]
    public float Psy;

    [DataField, AutoNetworkedField]
    public float MaxPsy = 900f;

    /// <summary>
    /// Psy gained per second.
    /// </summary>
    [DataField, AutoNetworkedField]
    public float PsyRegen = 1.5f;

    /// <summary>
    /// Biomass this signal can spend, copied from the marker since it's usually out of pvs.
    /// </summary>
    [DataField, AutoNetworkedField]
    public float Biomass;

    [DataField, AutoNetworkedField]
    public float Income;

    /// <summary>
    /// Actions given while the marker is dormant.
    /// </summary>
    [DataField]
    public List<EntProtoId> DormantActions = new();

    /// <summary>
    /// Actions given once the marker activates.
    /// </summary>
    [DataField]
    public List<EntProtoId> ActiveActions = new();

    [DataField]
    public List<EntityUid> GrantedActions = new();

    /// <summary>
    /// Necromorph this signal is controlling right now.
    /// </summary>
    [DataField, AutoNetworkedField]
    public EntityUid? Possessing;

    [DataField(customTypeSerializer: typeof(TimeOffsetSerializer)), AutoPausedField]
    public TimeSpan NextRegen;

    /// <summary>
    /// Sounds false sound can pick from.
    /// </summary>
    [DataField]
    public List<SignalFalseSound> FalseSounds = new();

    /// <summary>
    /// Where false sound plays once a sound is picked, and what it cost.
    /// </summary>
    [ViewVariables]
    public (EntityCoordinates Coords, float Cost)? PendingFalseSound;
}

/// <summary>
/// The one signal speaking for the marker. Spends the marker's own biomass and spawns necromorphs.
/// </summary>
[RegisterComponent, NetworkedComponent]
[AutoGenerateComponentState]
public sealed partial class MarkerMasterSignalComponent : Component
{
    /// <summary>
    /// Class the spawn action will create, picked from the marker menu.
    /// </summary>
    [DataField, AutoNetworkedField]
    public ProtoId<NecromorphClassPrototype>? Spawning;
}

[DataDefinition]
public sealed partial class SignalFalseSound
{
    [DataField(required: true)]
    public ProtoId<SoundCollectionPrototype> Sound;

    [DataField(required: true)]
    public LocId Name;
}
