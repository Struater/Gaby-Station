// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared._Dumont.Necromorph.Corruption;
using Robust.Client.GameObjects;

namespace Content.Client._Dumont.Necromorph;

/// <summary>
/// Corruption fades in as it grows.
/// </summary>
public sealed partial class CorruptionVisualizerSystem : VisualizerSystem<CorruptionComponent>
{
    private const float MinAlpha = 20f / 255f;
    private const float MaxAlpha = 185f / 255f;

    protected override void OnAppearanceChange(EntityUid uid, CorruptionComponent component, ref AppearanceChangeEvent args)
    {
        if (args.Sprite == null || !AppearanceSystem.TryGetData<float>(uid, CorruptionVisuals.Integrity, out var integrity, args.Component))
            return;

        var alpha = Math.Clamp(integrity, MinAlpha, MaxAlpha);
        SpriteSystem.SetColor((uid, args.Sprite), args.Sprite.Color.WithAlpha(alpha));
    }
}
