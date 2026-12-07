// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.Serialization;

namespace Content.Shared._Dumont.Necromorph;

/// <summary>
/// Sent to clients to shake something a signal meddled with.
/// </summary>
[Serializable, NetSerializable]
public sealed class PsyMeddleShakeEvent(NetEntity target) : EntityEventArgs
{
    public readonly NetEntity Target = target;
}
