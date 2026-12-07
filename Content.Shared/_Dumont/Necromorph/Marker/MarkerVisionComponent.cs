// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.GameStates;
using Robust.Shared.Serialization.TypeSerializers.Implementations.Custom;

namespace Content.Shared._Dumont.Necromorph.Marker;

/// <summary>
/// Lets signals see around this entity, everything else is static to them.
/// </summary>
[RegisterComponent, NetworkedComponent]
[AutoGenerateComponentState, AutoGenerateComponentPause]
public sealed partial class MarkerVisionComponent : Component
{
    [DataField, AutoNetworkedField]
    public float Range = 7f;

    /// <summary>
    /// Removed at this time, for psychic tracers.
    /// </summary>
    [DataField(customTypeSerializer: typeof(TimeOffsetSerializer)), AutoPausedField, AutoNetworkedField]
    public TimeSpan? EndTime;
}
