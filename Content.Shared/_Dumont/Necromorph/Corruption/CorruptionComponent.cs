// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Damage;
using Robust.Shared.GameStates;
using Robust.Shared.Serialization;

namespace Content.Shared._Dumont.Necromorph.Corruption;

/// <summary>
/// Necromorph growth covering a tile. Grows while a node keeps it alive and decays without one.
/// Only spreads once fully grown.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class CorruptionComponent : Component
{
    [DataField]
    public EntityUid? Node;

    /// <summary>
    /// Damage dealt every second while it has no node.
    /// </summary>
    [DataField]
    public DamageSpecifier Decay = new()
    {
        DamageDict =
        {
            { "Structural", 3 }
        }
    };

    /// <summary>
    /// Damage healed every second while it has a node.
    /// </summary>
    [DataField]
    public float Growth = 3f;

    [DataField]
    public float MaxIntegrity = 20f;
}

[Serializable, NetSerializable]
public enum CorruptionVisuals : byte
{
    Integrity
}
