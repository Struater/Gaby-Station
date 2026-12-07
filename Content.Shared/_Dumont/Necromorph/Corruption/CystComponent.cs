// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.Audio;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Serialization.TypeSerializers.Implementations.Custom;

namespace Content.Shared._Dumont.Necromorph.Corruption;

/// <summary>
/// Wall-mounted pod that lobs a bio bomb at anyone walking in front of it.
/// </summary>
[RegisterComponent, NetworkedComponent]
[AutoGenerateComponentPause]
public sealed partial class CystComponent : Component
{
    [DataField(required: true)]
    public EntProtoId Projectile;

    [DataField]
    public float Range = 4f;

    /// <summary>
    /// Full width of the cone in front of it, in degrees.
    /// </summary>
    [DataField]
    public float Angle = 90f;

    [DataField]
    public float ProjectileSpeed = 15f;

    [DataField]
    public TimeSpan Cooldown = TimeSpan.FromSeconds(8);

    [DataField(customTypeSerializer: typeof(TimeOffsetSerializer)), AutoPausedField]
    public TimeSpan NextFire;

    [DataField]
    public SoundSpecifier FireSound = new SoundCollectionSpecifier("NecromorphCystFire");
}

[Serializable, NetSerializable]
public enum CystVisuals : byte
{
    Ready
}
