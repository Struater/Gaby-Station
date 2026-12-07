// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Examine;
using Robust.Shared.GameStates;
using Robust.Shared.Utility;

namespace Content.Shared._Dumont.Necromorph;

/// <summary>
/// Blood writing left by a signal's bloody scrawl.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class NecromorphWritingComponent : Component
{
    [DataField, AutoNetworkedField]
    public string Message = string.Empty;
}

public sealed partial class NecromorphWritingSystem : EntitySystem
{
    [SubscribeLocalEvent]
    private void OnExamined(Entity<NecromorphWritingComponent> ent, ref ExaminedEvent args)
    {
        args.PushMarkup(Loc.GetString("psy-scrawl-examine", ("message", FormattedMessage.EscapeText(ent.Comp.Message))));
    }
}
