// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.Audio;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Serialization.TypeSerializers.Implementations.Custom;

namespace Content.Shared._Dumont.Necromorph.Marker;

/// <summary>
/// The marker, heart of the necromorph horde.
/// Stores biomass, owns every signal, necromorph and corruption node linked to it.
/// </summary>
[RegisterComponent, NetworkedComponent]
[AutoGenerateComponentState, AutoGenerateComponentPause]
public sealed partial class NecromorphMarkerComponent : Component
{
    [DataField, AutoNetworkedField]
    public bool Active;

    /// <summary>
    /// Biomass only the marker itself can spend.
    /// </summary>
    [DataField, AutoNetworkedField]
    public float Biomass;

    /// <summary>
    /// Biomass shared by every signal.
    /// </summary>
    [DataField, AutoNetworkedField]
    public float SignalBiomass;

    /// <summary>
    /// Total biomass spent on necromorphs, unlocks stronger classes.
    /// </summary>
    [DataField, AutoNetworkedField]
    public float Invested;

    /// <summary>
    /// Part of the income that goes to <see cref="SignalBiomass"/>.
    /// </summary>
    [DataField, AutoNetworkedField]
    public float SignalPercent = 0.1f;

    /// <summary>
    /// Income per second from the last update.
    /// </summary>
    [DataField, AutoNetworkedField]
    public float Income;

    /// <summary>
    /// Income the marker gets on its own once active.
    /// </summary>
    [DataField]
    public float BaseIncome = 0.3f;

    [DataField]
    public float ActivationBiomass = 250f;

    [DataField]
    public float ActivationSignalBiomass = 50f;

    [DataField(required: true)]
    public List<ProtoId<NecromorphClassPrototype>> Classes = new();

    [DataField, AutoNetworkedField]
    public Dictionary<ProtoId<NecromorphClassPrototype>, int> Spawned = new();

    /// <summary>
    /// When true, freshly spawned necromorphs are given to a random signal from <see cref="Necroqueue"/>.
    /// </summary>
    [DataField, AutoNetworkedField]
    public bool UseNecroqueue = true;

    [DataField]
    public List<EntityUid> Necroqueue = new();

    [DataField]
    public HashSet<EntityUid> Signals = new();

    [DataField]
    public HashSet<EntityUid> Necromorphs = new();

    [DataField]
    public HashSet<EntityUid> Nodes = new();

    /// <summary>
    /// Harvesters and maws feeding this marker.
    /// </summary>
    [DataField]
    public HashSet<EntityUid> Producers = new();

    /// <summary>
    /// Anything necromorphs can be spawned near, the marker itself and nests.
    /// </summary>
    [DataField]
    public HashSet<EntityUid> SpawnPoints = new();

    [DataField]
    public HashSet<EntityUid> Eyes = new();

    [DataField]
    public EntityUid? Master;

    /// <summary>
    /// How close to a spawn point necromorphs can be placed.
    /// </summary>
    [DataField]
    public float SpawnRange = 4f;

    [DataField]
    public EntProtoId SignalPrototype = "MobMarkerSignal";

    [DataField]
    public EntProtoId MasterPrototype = "MobMarkerMasterSignal";

    /// <summary>
    /// Added when it activates, the corruption node and the light.
    /// </summary>
    [DataField]
    public ComponentRegistry ActivationComponents = new();

    [DataField]
    public SoundSpecifier ActiveSound = new SoundPathSpecifier("/Audio/_Dumont/Necromorph/misc/markerthrob.ogg");

    [DataField]
    public EntityUid? SoundStream;

    [DataField(customTypeSerializer: typeof(TimeOffsetSerializer)), AutoPausedField]
    public TimeSpan NextUpdate;

    [DataField]
    public TimeSpan UpdateDelay = TimeSpan.FromSeconds(1);

    /// <summary>
    /// Last time a corruption eye pinged every signal.
    /// </summary>
    [DataField(customTypeSerializer: typeof(TimeOffsetSerializer)), AutoPausedField]
    public TimeSpan NextEyeNotify;

    [DataField]
    public TimeSpan EyeNotifyDelay = TimeSpan.FromMinutes(1);
}

[Serializable, NetSerializable]
public enum MarkerVisuals : byte
{
    Active
}
