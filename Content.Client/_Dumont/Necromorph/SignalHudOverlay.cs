// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client.Resources;
using Content.Shared._Dumont.Necromorph.Marker;
using Robust.Client.Graphics;
using Robust.Client.Player;
using Robust.Client.ResourceManagement;
using Robust.Shared.Enums;

namespace Content.Client._Dumont.Necromorph;

/// <summary>
/// Shows a signal's psy and biomass at the bottom of the screen.
/// </summary>
public sealed partial class SignalHudOverlay : Overlay
{
    [Dependency] private IEntityManager _entMan = default!;
    [Dependency] private IPlayerManager _player = default!;

    private readonly Font _font;

    private static readonly Color PsyColor = Color.FromHex("#b366ff");
    private static readonly Color BiomassColor = Color.FromHex("#ff8c1a");

    public override OverlaySpace Space => OverlaySpace.ScreenSpace;

    public SignalHudOverlay()
    {
        IoCManager.InjectDependencies(this);
        _font = IoCManager.Resolve<IResourceCache>().GetFont("/Fonts/NotoSans/NotoSans-Bold.ttf", 14);
    }

    protected override void Draw(in OverlayDrawArgs args)
    {
        if (!_entMan.TryGetComponent<MarkerSignalComponent>(_player.LocalEntity, out var signal))
            return;

        var psy = Loc.GetString("signal-hud-psy",
            ("psy", MathF.Floor(signal.Psy)),
            ("max", signal.MaxPsy),
            ("regen", signal.PsyRegen));
        var biomass = Loc.GetString("signal-hud-biomass",
            ("biomass", MathF.Floor(signal.Biomass)),
            ("income", MathF.Round(signal.Income, 2)));

        var handle = args.ScreenHandle;
        var x = args.ViewportBounds.Center.X - 140f;
        var y = args.ViewportBounds.Bottom - 90f;
        handle.DrawString(_font, new Vector2(x, y), psy, PsyColor);
        handle.DrawString(_font, new Vector2(x, y + 22f), biomass, BiomassColor);
    }
}
