// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Actions;
using Robust.Shared.Prototypes;

namespace Content.Shared._Dumont.Necromorph;

/// <summary>
/// Grows a necromorph structure on corruption, paid with biomass.
/// </summary>
public sealed partial class PlaceNecromorphStructureEvent : WorldTargetActionEvent
{
    [DataField(required: true)]
    public EntProtoId Structure;
}

/// <summary>
/// Spawns the class the master signal picked in the marker menu.
/// </summary>
public sealed partial class SpawnNecromorphEvent : WorldTargetActionEvent;

public sealed partial class OpenMarkerMenuEvent : InstantActionEvent;

public sealed partial class OpenSignalJumpMenuEvent : InstantActionEvent;

public sealed partial class EvacuateNecromorphEvent : InstantActionEvent;

public sealed partial class BecomeMasterSignalEvent : InstantActionEvent;

public sealed partial class DowngradeMasterSignalEvent : InstantActionEvent;

public sealed partial class ToggleNecroqueueEvent : InstantActionEvent;

/// <summary>
/// Reveals an area to necrovision for a while.
/// </summary>
public sealed partial class PsyScryEvent : WorldTargetActionEvent
{
    [DataField]
    public float Cost;
}

/// <summary>
/// Absorbs biomass from organic stuff near the target, if near corruption or the marker.
/// </summary>
public sealed partial class PsyAbsorbEvent : WorldTargetActionEvent
{
    [DataField]
    public float Cost;
}

/// <summary>
/// Plays a necromorph sound picked from a menu at the target.
/// </summary>
public sealed partial class PsyFalseSoundEvent : WorldTargetActionEvent
{
    [DataField]
    public float Cost;
}

public sealed partial class PsyFlickerEvent : EntityTargetActionEvent
{
    [DataField]
    public float Cost;
}

public sealed partial class PsyMassFlickerEvent : WorldTargetActionEvent
{
    [DataField]
    public float Cost;
}

public sealed partial class PsyBlowoutEvent : EntityTargetActionEvent
{
    [DataField]
    public float Cost;
}

/// <summary>
/// Makes the target a vision source for necrovision for a while.
/// </summary>
public sealed partial class PsyTracerEvent : EntityTargetActionEvent
{
    [DataField]
    public float Cost;
}

public sealed partial class PsyWhisperEvent : EntityTargetActionEvent
{
    [DataField]
    public float Cost;
}

public sealed partial class PsyMeddleEvent : EntityTargetActionEvent
{
    [DataField]
    public float Cost;
}

public sealed partial class PsyScrawlEvent : WorldTargetActionEvent
{
    [DataField]
    public float Cost;
}

public sealed partial class PsyRuneEvent : WorldTargetActionEvent
{
    [DataField]
    public float Cost;
}

/// <summary>
/// Bolts an airlock shut for a while, crushing whatever is inside it.
/// </summary>
public sealed partial class PsyLockEvent : EntityTargetActionEvent
{
    [DataField]
    public float Cost;
}

/// <summary>
/// Paralyzes a necromorph near corruption to regrow its limbs.
/// </summary>
public sealed partial class PsyRegenerateEvent : EntityTargetActionEvent
{
    [DataField]
    public float Cost;
}

/// <summary>
/// Kicks a signal out of a necromorph.
/// </summary>
public sealed partial class PsyRepossessEvent : EntityTargetActionEvent
{
    [DataField]
    public float Cost;
}

/// <summary>
/// Bolts every airlock in an area and sets off its fire alarms.
/// </summary>
public sealed partial class PsyBiohazardLockdownEvent : WorldTargetActionEvent
{
    [DataField]
    public float Cost;
}
