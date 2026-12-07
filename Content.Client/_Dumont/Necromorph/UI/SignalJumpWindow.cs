// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared._Dumont.Necromorph.Marker;
using Robust.Client.UserInterface.Controls;
using Robust.Client.UserInterface.CustomControls;
using Robust.Shared.Timing;

namespace Content.Client._Dumont.Necromorph.UI;

/// <summary>
/// Lists the marker, nests, eyes and necromorphs a signal can jump to.
/// </summary>
public sealed class SignalJumpWindow : DefaultWindow
{
    private readonly IGameTiming _timing;
    private readonly BoxContainer _list = new() { Orientation = BoxContainer.LayoutOrientation.Vertical };

    public event Action<NetEntity>? OnJump;

    public SignalJumpWindow()
    {
        _timing = IoCManager.Resolve<IGameTiming>();
        Title = Loc.GetString("signal-jump-title");
        MinSize = new(320, 400);
        Contents.AddChild(new ScrollContainer { VerticalExpand = true, HScrollEnabled = false, Children = { _list } });
    }

    public void UpdateState(SignalJumpBuiState state)
    {
        _list.RemoveAllChildren();
        foreach (var entry in state.Entries)
        {
            var text = entry.Kind == SignalJumpKind.Eye && entry.LastSighting is { } seen
                ? Loc.GetString("signal-jump-eye-seen", ("name", entry.Name), ("seconds", (int) (_timing.CurTime - seen).TotalSeconds))
                : Loc.GetString($"signal-jump-{entry.Kind.ToString().ToLowerInvariant()}", ("name", entry.Name));

            var button = new Button { Text = text, HorizontalExpand = true };
            var target = entry.Target;
            button.OnPressed += _ => OnJump?.Invoke(target);
            _list.AddChild(button);
        }
    }
}
