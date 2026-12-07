// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared._Dumont.Necromorph.Marker;
using JetBrains.Annotations;
using Robust.Client.UserInterface;

namespace Content.Client._Dumont.Necromorph.UI;

[UsedImplicitly]
public sealed class SignalJumpBoundUserInterface(EntityUid owner, Enum uiKey) : BoundUserInterface(owner, uiKey)
{
    private SignalJumpWindow? _window;

    protected override void Open()
    {
        base.Open();

        _window = this.CreateWindow<SignalJumpWindow>();
        _window.OnJump += target => SendMessage(new SignalJumpMessage(target));
    }

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        base.UpdateState(state);

        if (state is SignalJumpBuiState jumpState)
            _window?.UpdateState(jumpState);
    }
}
