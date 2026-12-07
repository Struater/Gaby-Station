// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization.TypeSerializers.Implementations.Custom;

namespace Content.Shared._Dumont.Necromorph.Corruption;

/// <summary>
/// Keeps corruption alive in a range, up to a limited amount of tiles.
/// </summary>
[RegisterComponent, NetworkedComponent]
[AutoGenerateComponentPause]
public sealed partial class CorruptionNodeComponent : Component
{
    [DataField]
    public EntityUid? Marker;

    /// <summary>
    /// How many more tiles this node can keep alive.
    /// </summary>
    [DataField]
    public int Remaining = 25;

    /// <summary>
    /// Max distance in tiles from the node its corruption can be.
    /// </summary>
    [DataField]
    public int Range = 5;

    [DataField]
    public HashSet<EntityUid> Tiles = new();

    [DataField]
    public EntProtoId Corruption = "NecromorphCorruption";

    /// <summary>
    /// If set, the tile under the node grows back this long after being destroyed.
    /// </summary>
    [DataField]
    public TimeSpan? RegrowDelay;

    [DataField(customTypeSerializer: typeof(TimeOffsetSerializer)), AutoPausedField]
    public TimeSpan? NextRegrow;
}
