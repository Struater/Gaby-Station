// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Shared._Dumont.Necromorph.Marker;
using Robust.Client.Graphics;
using Robust.Shared.Enums;
using Robust.Shared.Prototypes;

namespace Content.Client._Dumont.Necromorph;

/// <summary>
/// Covers everything necrovision can't see with camera static.
/// </summary>
public sealed partial class MarkerVisionOverlay : Overlay
{
    [Dependency] private IClyde _clyde = default!;
    [Dependency] private IEntityManager _entMan = default!;
    [Dependency] private IPrototypeManager _proto = default!;

    private static readonly ProtoId<ShaderPrototype> StaticShader = "CameraStatic";
    private static readonly ProtoId<ShaderPrototype> StencilMaskShader = "StencilMask";
    private static readonly ProtoId<ShaderPrototype> StencilDrawShader = "StencilDraw";

    private readonly EntityLookupSystem _lookup;
    private readonly SharedTransformSystem _transform;
    private readonly HashSet<Entity<MarkerVisionComponent>> _sources = new();

    private IRenderTexture? _staticTexture;
    private IRenderTexture? _stencilTexture;

    public override OverlaySpace Space => OverlaySpace.WorldSpace;

    /// <summary>
    /// Biggest vision range, so sources just off screen still get drawn.
    /// </summary>
    private const float MaxRange = 13f;

    public MarkerVisionOverlay()
    {
        IoCManager.InjectDependencies(this);

        _lookup = _entMan.System<EntityLookupSystem>();
        _transform = _entMan.System<SharedTransformSystem>();
    }

    protected override void Draw(in OverlayDrawArgs args)
    {
        if (_stencilTexture?.Texture.Size != args.Viewport.Size)
        {
            _staticTexture?.Dispose();
            _stencilTexture?.Dispose();
            _stencilTexture = _clyde.CreateRenderTarget(args.Viewport.Size, new RenderTargetFormatParameters(RenderTargetColorFormat.Rgba8Srgb), name: "marker-vision-stencil");
            _staticTexture = _clyde.CreateRenderTarget(args.Viewport.Size, new RenderTargetFormatParameters(RenderTargetColorFormat.Rgba8Srgb), name: "marker-vision-static");
        }

        var handle = args.WorldHandle;
        var bounds = args.WorldBounds;
        var invMatrix = args.Viewport.GetWorldToLocalMatrix();

        _sources.Clear();
        _lookup.GetEntitiesIntersecting(args.MapId, bounds.Enlarged(MaxRange), _sources, LookupFlags.Uncontained | LookupFlags.Approximate);

        handle.RenderInRenderTarget(_stencilTexture, () =>
        {
            handle.SetTransform(invMatrix);
            foreach (var source in _sources)
            {
                handle.DrawCircle(_transform.GetWorldPosition(source), source.Comp.Range, Color.White);
            }
        }, Color.Transparent);

        handle.RenderInRenderTarget(_staticTexture!, () =>
        {
            handle.SetTransform(invMatrix);
            handle.UseShader(_proto.Index(StaticShader).Instance());
            handle.DrawRect(bounds, Color.White);
        }, Color.Black);

        handle.UseShader(_proto.Index(StencilMaskShader).Instance());
        handle.DrawTextureRect(_stencilTexture.Texture, bounds);
        handle.UseShader(_proto.Index(StencilDrawShader).Instance());
        handle.DrawTextureRect(_staticTexture!.Texture, bounds);

        handle.SetTransform(Matrix3x2.Identity);
        handle.UseShader(null);
    }

    protected override void DisposeBehavior()
    {
        base.DisposeBehavior();

        _staticTexture?.Dispose();
        _stencilTexture?.Dispose();
    }
}
