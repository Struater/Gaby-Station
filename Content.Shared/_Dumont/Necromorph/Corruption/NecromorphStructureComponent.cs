// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Damage;
using Robust.Shared.GameStates;

namespace Content.Shared._Dumont.Necromorph.Corruption;

/// <summary>
/// Something signals grow on corruption. Heals while on corruption and rots away off it.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class NecromorphStructureComponent : Component
{
    [DataField]
    public EntityUid? Marker;

    /// <summary>
    /// Biomass it costs to grow.
    /// </summary>
    [DataField]
    public float Cost;

    /// <summary>
    /// Only the master signal can grow it, with the marker's biomass.
    /// </summary>
    [DataField]
    public bool MarkerOnly;

    /// <summary>
    /// If false, can't be grown where a conscious non-necromorph can see it.
    /// </summary>
    [DataField]
    public bool CanPlaceInSight;

    /// <summary>
    /// Needs a wall on the side opposite to where it faces.
    /// </summary>
    [DataField]
    public bool RequireWall;

    /// <summary>
    /// Can't be placed within this many tiles of another of the same structure.
    /// </summary>
    [DataField]
    public int SameDistance;

    /// <summary>
    /// Nodes die instantly instead of rotting when their corruption goes away.
    /// </summary>
    [DataField]
    public bool DieOffCorruption;

    [DataField]
    public DamageSpecifier Decay = new()
    {
        DamageDict =
        {
            { "Structural", 3 }
        }
    };

    [DataField]
    public float Growth = 3f;
}
