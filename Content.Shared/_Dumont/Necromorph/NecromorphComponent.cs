// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Damage;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization.TypeSerializers.Implementations.Custom;

namespace Content.Shared._Dumont.Necromorph;

/// <summary>
/// A necromorph body, empty until a signal possesses it.
/// </summary>
[RegisterComponent, NetworkedComponent]
[AutoGenerateComponentState, AutoGenerateComponentPause]
public sealed partial class NecromorphComponent : Component
{
    [DataField(required: true)]
    public ProtoId<NecromorphClassPrototype> Class;

    [DataField, AutoNetworkedField]
    public EntityUid? Marker;

    /// <summary>
    /// The signal possessing this body, it gets the mind back when evacuating or dying.
    /// </summary>
    [DataField, AutoNetworkedField]
    public EntityUid? Signal;

    /// <summary>
    /// Healed every second while standing on corruption.
    /// </summary>
    [DataField]
    public DamageSpecifier CorruptionHeal = new()
    {
        DamageDict =
        {
            { "Blunt", -0.07f },
            { "Slash", -0.07f },
            { "Piercing", -0.06f }
        }
    };

    [DataField(customTypeSerializer: typeof(TimeOffsetSerializer)), AutoPausedField]
    public TimeSpan NextHeal;
}
