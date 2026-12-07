// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared._Dumont.Necromorph.Marker;
using Robust.Client.Graphics;
using Robust.Shared.Player;

namespace Content.Client._Dumont.Necromorph;

/// <summary>
/// Gives signals their static and psy/biomass display.
/// </summary>
public sealed partial class MarkerSignalSystem : EntitySystem
{
    [Dependency] private IOverlayManager _overlays = default!;

    private MarkerVisionOverlay? _vision;
    private SignalHudOverlay? _hud;

    [SubscribeLocalEvent]
    private void OnAttached(Entity<MarkerSignalComponent> ent, ref LocalPlayerAttachedEvent args)
    {
        _vision ??= new MarkerVisionOverlay();
        _hud ??= new SignalHudOverlay();
        _overlays.AddOverlay(_vision);
        _overlays.AddOverlay(_hud);
    }

    [SubscribeLocalEvent]
    private void OnDetached(Entity<MarkerSignalComponent> ent, ref LocalPlayerDetachedEvent args)
    {
        RemoveOverlays();
    }

    public override void Shutdown()
    {
        base.Shutdown();

        RemoveOverlays();
    }

    private void RemoveOverlays()
    {
        if (_vision != null)
            _overlays.RemoveOverlay(_vision);
        if (_hud != null)
            _overlays.RemoveOverlay(_hud);
    }
}
