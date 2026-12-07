// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.Prototypes;

namespace Content.Shared._Dumont.Necromorph;

/// <summary>
/// A necromorph the marker can spawn for biomass.
/// Name and description come from the spawned entity.
/// </summary>
[Prototype]
public sealed partial class NecromorphClassPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField(required: true)]
    public EntProtoId Entity;

    /// <summary>
    /// Enhanced classes are tier 2 and up, some abilities check it.
    /// </summary>
    [DataField]
    public int Tier;

    /// <summary>
    /// Biomass taken from the marker to spawn one.
    /// </summary>
    [DataField]
    public float Cost;

    /// <summary>
    /// The marker needs to have spent this much biomass in total before it can spawn this class.
    /// </summary>
    [DataField]
    public float SpentRequired;

    /// <summary>
    /// Whether nests can be set up to grow this class.
    /// </summary>
    [DataField]
    public bool NestAllowed;

    /// <summary>
    /// How many the marker can ever spawn, null for no limit.
    /// </summary>
    [DataField]
    public int? SpawnLimit;
}
