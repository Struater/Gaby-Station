// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Shared._Dumont.Necromorph;
using Robust.Client.Animations;
using Robust.Client.GameObjects;
using Robust.Shared.Animations;

namespace Content.Client._Dumont.Necromorph;

/// <summary>
/// Shakes whatever a signal meddled with.
/// </summary>
public sealed partial class MeddleShakeSystem : EntitySystem
{
    [Dependency] private AnimationPlayerSystem _animation = default!;

    private const string AnimationKey = "psy-meddle";

    private static readonly Animation Shake = new()
    {
        Length = TimeSpan.FromSeconds(0.3),
        AnimationTracks =
        {
            new AnimationTrackComponentProperty
            {
                ComponentType = typeof(SpriteComponent),
                Property = nameof(SpriteComponent.Offset),
                InterpolationMode = AnimationInterpolationMode.Linear,
                KeyFrames =
                {
                    new AnimationTrackProperty.KeyFrame(Vector2.Zero, 0f),
                    new AnimationTrackProperty.KeyFrame(new Vector2(0.1f, 0f), 0.1f),
                    new AnimationTrackProperty.KeyFrame(new Vector2(-0.1f, 0f), 0.1f),
                    new AnimationTrackProperty.KeyFrame(Vector2.Zero, 0.1f)
                }
            }
        }
    };

    public override void Initialize()
    {
        base.Initialize();

        SubscribeNetworkEvent<PsyMeddleShakeEvent>(OnShake);
    }

    private void OnShake(PsyMeddleShakeEvent ev)
    {
        if (!TryGetEntity(ev.Target, out var target) || _animation.HasRunningAnimation(target.Value, AnimationKey))
            return;

        _animation.Play(target.Value, Shake, AnimationKey);
    }
}
