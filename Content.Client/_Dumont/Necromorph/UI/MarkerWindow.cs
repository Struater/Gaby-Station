// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared._Dumont.Necromorph;
using Content.Shared._Dumont.Necromorph.Marker;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Client.UserInterface.CustomControls;
using Robust.Shared.Prototypes;

namespace Content.Client._Dumont.Necromorph.UI;

/// <summary>
/// The master signal's marker menu: biomass, the signal share and spawnable classes.
/// </summary>
public sealed class MarkerWindow : DefaultWindow
{
    private readonly IPrototypeManager _proto;

    private readonly Label _biomass = new();
    private readonly Label _signal = new();
    private readonly Label _income = new();
    private readonly Label _invested = new();
    private readonly Label _percent = new();
    private readonly LineEdit _transfer = new() { HorizontalExpand = true, PlaceHolder = "0" };
    private readonly Button _necroqueue = new() { ToggleMode = true };
    private readonly BoxContainer _classes = new() { Orientation = BoxContainer.LayoutOrientation.Vertical };

    private float _currentPercent;

    public event Action<ProtoId<NecromorphClassPrototype>>? OnClassSelected;
    public event Action<float>? OnPercentChanged;
    public event Action<float>? OnTransfer;
    public event Action? OnToggleNecroqueue;

    public MarkerWindow()
    {
        _proto = IoCManager.Resolve<IPrototypeManager>();
        Title = Loc.GetString("marker-ui-title");
        MinSize = new(420, 520);

        var minus = new Button { Text = "-10%" };
        var plus = new Button { Text = "+10%" };
        minus.OnPressed += _ => OnPercentChanged?.Invoke(_currentPercent - 0.1f);
        plus.OnPressed += _ => OnPercentChanged?.Invoke(_currentPercent + 0.1f);

        var give = new Button { Text = Loc.GetString("marker-ui-give") };
        var take = new Button { Text = Loc.GetString("marker-ui-take") };
        give.OnPressed += _ => SendTransfer(1f);
        take.OnPressed += _ => SendTransfer(-1f);

        _necroqueue.OnPressed += _ => OnToggleNecroqueue?.Invoke();

        var box = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Vertical, SeparationOverride = 4 };
        box.AddChild(_biomass);
        box.AddChild(_signal);
        box.AddChild(_income);
        box.AddChild(_invested);
        box.AddChild(Row(_percent, minus, plus));
        box.AddChild(Row(new Label { Text = Loc.GetString("marker-ui-transfer") }, _transfer, give, take));
        box.AddChild(_necroqueue);
        box.AddChild(new Label { Text = Loc.GetString("marker-ui-classes") });
        box.AddChild(new ScrollContainer { VerticalExpand = true, HScrollEnabled = false, Children = { _classes } });
        Contents.AddChild(box);
    }

    private static BoxContainer Row(params Control[] controls)
    {
        var row = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Horizontal, SeparationOverride = 4 };
        foreach (var control in controls)
        {
            row.AddChild(control);
        }
        return row;
    }

    private void SendTransfer(float sign)
    {
        if (float.TryParse(_transfer.Text, out var amount) && amount > 0f)
            OnTransfer?.Invoke(amount * sign);
    }

    public void UpdateState(MarkerBuiState state)
    {
        _currentPercent = state.SignalPercent;
        _biomass.Text = Loc.GetString("marker-ui-biomass", ("biomass", MathF.Floor(state.Biomass)));
        _signal.Text = Loc.GetString("marker-ui-signal-biomass", ("biomass", MathF.Floor(state.SignalBiomass)));
        _income.Text = Loc.GetString("marker-ui-income", ("income", MathF.Round(state.Income, 2)));
        _invested.Text = Loc.GetString("marker-ui-invested", ("invested", MathF.Floor(state.Invested)));
        _percent.Text = Loc.GetString("marker-ui-percent", ("percent", MathF.Round(state.SignalPercent * 100f)));
        _necroqueue.Pressed = state.UseNecroqueue;
        _necroqueue.Text = Loc.GetString(state.UseNecroqueue ? "marker-ui-necroqueue-on" : "marker-ui-necroqueue-off");

        _classes.RemoveAllChildren();
        foreach (var id in state.Classes)
        {
            if (!_proto.TryIndex(id, out var proto) || !_proto.TryIndex(proto.Entity, out var entity))
                continue;

            var spawned = state.Spawned.GetValueOrDefault(id);
            var locked = state.Invested < proto.SpentRequired;
            var full = proto.SpawnLimit is { } limit && spawned >= limit;
            var text = Loc.GetString("marker-ui-class", ("name", entity.Name), ("cost", proto.Cost));
            if (locked)
                text = Loc.GetString("marker-ui-class-locked", ("name", entity.Name), ("required", proto.SpentRequired));

            var button = new Button
            {
                Text = text,
                ToolTip = entity.Description,
                Disabled = locked || full || state.Biomass < proto.Cost,
                HorizontalExpand = true
            };
            button.OnPressed += _ => OnClassSelected?.Invoke(id);
            _classes.AddChild(button);
        }
    }
}
