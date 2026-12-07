// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared._Dumont.Necromorph.Marker;
using JetBrains.Annotations;
using Robust.Client.UserInterface;

namespace Content.Client._Dumont.Necromorph.UI;

[UsedImplicitly]
public sealed class MarkerBoundUserInterface(EntityUid owner, Enum uiKey) : BoundUserInterface(owner, uiKey)
{
    private MarkerWindow? _window;

    protected override void Open()
    {
        base.Open();

        _window = this.CreateWindow<MarkerWindow>();
        _window.OnClassSelected += id => SendMessage(new MarkerSelectClassMessage(id));
        _window.OnPercentChanged += percent => SendMessage(new MarkerSignalPercentMessage(percent));
        _window.OnTransfer += amount => SendMessage(new MarkerTransferBiomassMessage(amount));
        _window.OnToggleNecroqueue += () => SendMessage(new MarkerToggleNecroqueueMessage());
    }

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        base.UpdateState(state);

        if (state is MarkerBuiState markerState)
            _window?.UpdateState(markerState);
    }
}
