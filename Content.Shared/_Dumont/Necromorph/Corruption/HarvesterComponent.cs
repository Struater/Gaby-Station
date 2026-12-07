// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.GameStates;
using Robust.Shared.Serialization;
using Robust.Shared.Serialization.TypeSerializers.Implementations.Custom;

namespace Content.Shared._Dumont.Necromorph.Corruption;

/// <summary>
/// Drains biomass from nearby <see cref="BiomassComponent"/> producers once it grows on corruption.
/// </summary>
[RegisterComponent, NetworkedComponent]
[AutoGenerateComponentPause]
public sealed partial class HarvesterComponent : Component
{
    [DataField]
    public float Range = 7f;

    /// <summary>
    /// Biomass per second from everything it's harvesting.
    /// </summary>
    [DataField]
    public float Rate;

    [DataField]
    public HashSet<EntityUid> Harvesting = new();

    [DataField]
    public TimeSpan ActivationDelay = TimeSpan.FromMinutes(1);

    /// <summary>
    /// When it starts harvesting, null while active or off corruption.
    /// </summary>
    [DataField(customTypeSerializer: typeof(TimeOffsetSerializer)), AutoPausedField]
    public TimeSpan? ActivateAt;

    [DataField]
    public bool Active;
}

[Serializable, NetSerializable]
public enum HarvesterVisuals : byte
{
    Active
}
