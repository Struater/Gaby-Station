// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared._Dumont.Necromorph.Marker;
using Robust.Client.UserInterface.Controls;
using Robust.Client.UserInterface.CustomControls;
using Robust.Shared.Audio;
using Robust.Shared.Prototypes;

namespace Content.Client._Dumont.Necromorph.UI;

/// <summary>
/// Picks the sound false sound plays.
/// </summary>
public sealed class FalseSoundWindow : DefaultWindow
{
    private readonly GridContainer _grid = new() { Columns = 3 };

    public event Action<ProtoId<SoundCollectionPrototype>>? OnPicked;

    public FalseSoundWindow()
    {
        Title = Loc.GetString("psy-false-sound-title");
        MinSize = new(480, 400);
        Contents.AddChild(new ScrollContainer { VerticalExpand = true, HScrollEnabled = false, Children = { _grid } });
    }

    public void Populate(List<SignalFalseSound> sounds)
    {
        _grid.RemoveAllChildren();
        foreach (var sound in sounds)
        {
            var button = new Button { Text = Loc.GetString(sound.Name), HorizontalExpand = true };
            var id = sound.Sound;
            button.OnPressed += _ => OnPicked?.Invoke(id);
            _grid.AddChild(button);
        }
    }
}
