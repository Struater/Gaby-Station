// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.Audio;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._Dumont.Necromorph.Marker;

[Serializable, NetSerializable]
public enum MarkerUiKey : byte
{
    Marker,
    Jump,
    FalseSound
}

/// <summary>
/// Marker menu for the master signal. Class data comes from the prototypes on the client.
/// </summary>
[Serializable, NetSerializable]
public sealed class MarkerBuiState(
    float biomass,
    float signalBiomass,
    float income,
    float invested,
    float signalPercent,
    bool useNecroqueue,
    Dictionary<ProtoId<NecromorphClassPrototype>, int> spawned,
    List<ProtoId<NecromorphClassPrototype>> classes) : BoundUserInterfaceState
{
    public readonly float Biomass = biomass;
    public readonly float SignalBiomass = signalBiomass;
    public readonly float Income = income;
    public readonly float Invested = invested;
    public readonly float SignalPercent = signalPercent;
    public readonly bool UseNecroqueue = useNecroqueue;
    public readonly Dictionary<ProtoId<NecromorphClassPrototype>, int> Spawned = spawned;
    public readonly List<ProtoId<NecromorphClassPrototype>> Classes = classes;
}

[Serializable, NetSerializable]
public sealed class MarkerSelectClassMessage(ProtoId<NecromorphClassPrototype> id) : BoundUserInterfaceMessage
{
    public readonly ProtoId<NecromorphClassPrototype> Class = id;
}

[Serializable, NetSerializable]
public sealed class MarkerSignalPercentMessage(float percent) : BoundUserInterfaceMessage
{
    public readonly float Percent = percent;
}

/// <summary>
/// Moves biomass from the marker to the signals, negative moves it back.
/// </summary>
[Serializable, NetSerializable]
public sealed class MarkerTransferBiomassMessage(float amount) : BoundUserInterfaceMessage
{
    public readonly float Amount = amount;
}

[Serializable, NetSerializable]
public sealed class MarkerToggleNecroqueueMessage : BoundUserInterfaceMessage;

[Serializable, NetSerializable]
public enum SignalJumpKind : byte
{
    Marker,
    Nest,
    Eye,
    Necromorph
}

[Serializable, NetSerializable]
public readonly record struct SignalJumpEntry(NetEntity Target, string Name, SignalJumpKind Kind, TimeSpan? LastSighting);

[Serializable, NetSerializable]
public sealed class SignalJumpBuiState(List<SignalJumpEntry> entries) : BoundUserInterfaceState
{
    public readonly List<SignalJumpEntry> Entries = entries;
}

[Serializable, NetSerializable]
public sealed class SignalJumpMessage(NetEntity target) : BoundUserInterfaceMessage
{
    public readonly NetEntity Target = target;
}

[Serializable, NetSerializable]
public sealed class SignalFalseSoundMessage(ProtoId<SoundCollectionPrototype> sound) : BoundUserInterfaceMessage
{
    public readonly ProtoId<SoundCollectionPrototype> Sound = sound;
}
