// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.GameStates;

namespace Content.Shared._Dumont.Necromorph;

/// <summary>
/// Overrides how much biomass something gives when absorbed or chewed by a maw,
/// and lets harvesters drain it.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class BiomassComponent : Component
{
    [DataField]
    public float Biomass;

    /// <summary>
    /// Biomass per second a harvester gets from this.
    /// </summary>
    [DataField]
    public float Produce;
}
