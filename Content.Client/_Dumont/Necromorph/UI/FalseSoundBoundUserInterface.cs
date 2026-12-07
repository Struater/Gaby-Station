// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared._Dumont.Necromorph.Marker;
using JetBrains.Annotations;
using Robust.Client.UserInterface;

namespace Content.Client._Dumont.Necromorph.UI;

[UsedImplicitly]
public sealed class FalseSoundBoundUserInterface(EntityUid owner, Enum uiKey) : BoundUserInterface(owner, uiKey)
{
    private FalseSoundWindow? _window;

    protected override void Open()
    {
        base.Open();

        _window = this.CreateWindow<FalseSoundWindow>();
        _window.OnPicked += sound => SendMessage(new SignalFalseSoundMessage(sound));
        if (EntMan.TryGetComponent<MarkerSignalComponent>(Owner, out var signal))
            _window.Populate(signal.FalseSounds);
    }
}
