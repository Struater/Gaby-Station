// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization.TypeSerializers.Implementations.Custom;

namespace Content.Shared._Dumont.Necromorph.Corruption;

/// <summary>
/// Slowly grows one class of necromorph for signals to possess, up to <see cref="Max"/> at a time.
/// </summary>
[RegisterComponent, NetworkedComponent]
[AutoGenerateComponentState, AutoGenerateComponentPause]
public sealed partial class NestComponent : Component
{
    [DataField, AutoNetworkedField]
    public ProtoId<NecromorphClassPrototype>? Class;

    /// <summary>
    /// Bodies ready to be possessed.
    /// </summary>
    [DataField, AutoNetworkedField]
    public int Available;

    [DataField]
    public HashSet<EntityUid> Alive = new();

    [DataField]
    public int Max = 2;

    [DataField]
    public TimeSpan Delay = TimeSpan.FromMinutes(5);

    [DataField(customTypeSerializer: typeof(TimeOffsetSerializer)), AutoPausedField, AutoNetworkedField]
    public TimeSpan? NextGrow;
}
