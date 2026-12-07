// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Damage;
using Robust.Shared.GameStates;
using Robust.Shared.Serialization;

namespace Content.Shared._Dumont.Necromorph.Corruption;

/// <summary>
/// Grabs whatever lies on it and slowly chews it into biomass for the marker.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class MawComponent : Component
{
    /// <summary>
    /// Biomass eaten but not given to the marker yet.
    /// </summary>
    [DataField]
    public float Processing;

    [DataField]
    public TimeSpan GrabDelay = TimeSpan.FromSeconds(3);

    [ViewVariables]
    public Dictionary<EntityUid, TimeSpan> PendingGrabs = new();

    [DataField]
    public DamageSpecifier Bite = new()
    {
        DamageDict =
        {
            { "Slash", 0.75f },
            { "Piercing", 0.75f }
        }
    };

    /// <summary>
    /// Biomass gained per bite of a non-humanoid, multiplied by its mass.
    /// </summary>
    [DataField]
    public float AnimalBiteBiomass = 0.005f;

    /// <summary>
    /// The least biomass the maw hands over per second while it has something to digest.
    /// </summary>
    [DataField]
    public float MinDigest = 1f;

    /// <summary>
    /// Fraction of the stored biomass handed over per second, if more than <see cref="MinDigest"/>.
    /// </summary>
    [DataField]
    public float DigestFraction = 0.05f;
}

[Serializable, NetSerializable]
public enum MawVisuals : byte
{
    Eating
}
