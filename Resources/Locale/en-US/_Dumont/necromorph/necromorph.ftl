# marker
marker-activated = [color=#c43a3a][bold]The Marker has awoken. Make us whole.[/bold][/color]
marker-connection-lost = [color=red]You feel your connection with the Marker break![/color]
marker-examine-biomass = The marker holds [color=orange]{$biomass}[/color] biomass, signals share [color=orange]{$signal}[/color]. It gains {$income} per second.

marker-spawn-blocked = Something is in the way!
marker-spawn-cant-see = The nearest spawn point can't see that spot!
marker-spawn-invalid = The marker can't make that.
marker-spawn-limit = You can't spawn any more of these!
marker-spawn-no-biomass = Not enough biomass!
marker-spawn-no-spawn-point = There is no marker or nest nearby!
marker-spawn-none-selected = Pick a necromorph in the marker menu first.
marker-spawn-not-unlocked = Not enough biomass has been spent yet!
marker-spawn-selected = Spawning {$name}.

marker-ui-title = Marker
marker-ui-biomass = Biomass: {$biomass}
marker-ui-signal-biomass = Signal biomass: {$biomass}
marker-ui-income = Income: {$income} per second
marker-ui-invested = Biomass spent: {$invested}
marker-ui-percent = Signal share of income: {$percent}%
marker-ui-transfer = Move to signals:
marker-ui-give = Give
marker-ui-take = Take
marker-ui-necroqueue-on = Necroqueue: on
marker-ui-necroqueue-off = Necroqueue: off
marker-ui-classes = Necromorphs
marker-ui-class = {$name} ({$cost} biomass)
marker-ui-class-locked = {$name} (needs {$required} biomass spent)

# signals
signal-hud-psy = Psy: {$psy}/{$max} (+{$regen}/s)
signal-hud-biomass = Biomass: {$biomass} (+{$income}/s)
signal-not-enough-psy = You don't have enough psy!
signal-possess-dead = This vessel was damaged beyond use!
signal-possess-taken = This vessel is already possessed!
signal-verb-possess = Possess
signal-marker-dormant = The marker is not active yet!
signal-master-taken = Someone already controls the marker!
signal-necroqueue-joined = You are now in the necroqueue. When a vessel is available, you will be placed in control of it. You can still possess necromorphs yourself.
signal-necroqueue-left = You have left the necroqueue.

signal-jump-title = Jump
signal-jump-marker = Marker: {$name}
signal-jump-nest = Nest: {$name}
signal-jump-eye = Eye: {$name}
signal-jump-eye-seen = Eye: {$name} (prey seen {$seconds}s ago)
signal-jump-necromorph = {$name}

# structures
necro-structure-no-tile = There is nothing to grow on there!
necro-structure-blocked = That spot is obstructed!
necro-structure-not-corrupted = That spot isn't corrupted!
necro-structure-occupied = Something already grows there!
necro-structure-too-close = Too close to another one of these!
necro-structure-seen = That spot is in sight of a sentient creature!
necro-structure-no-wall = This needs a wall behind it!
necro-structure-marker-only = Only the marker can grow this!
necro-structure-no-biomass = Not enough biomass!

necro-eye-watched = A shiver runs down your spine. You are being watched.
necro-eye-sighting = [color=#c43a3a]Human movement detected near {$location}![/color]

necro-maw-reach = {CAPITALIZE(THE($maw))} stretches out to grab {THE($victim)}!
necro-maw-dragged = {CAPITALIZE(THE($maw))} drags {THE($victim)} into itself!

necro-nest-verb-grow = Grow {$name} ({$cost} biomass)
necro-nest-verb-possess = Possess
necro-marker-verb-activate = Activate marker
necro-nest-all-possessed = Every necromorph from this nest is already possessed!
necro-nest-empty = Nothing is ready to hatch yet.
necro-nest-examine-empty = This nest isn't growing anything.
necro-nest-examine = This nest grows {$name}, {$count} ready inside.
necro-nest-examine-next = Another will be ready in {$seconds} seconds.
necro-nest-examine-full = The nest is full.

# psy
psy-absorb-far = Biomass can only be claimed near the marker or corruption!
psy-absorb-nothing = There is nothing to absorb there.
psy-absorb-success = Gained {$biomass} biomass from absorbing {$count} {$count ->
    [one] thing
   *[other] things
}!
psy-not-a-light = That isn't a light!
psy-tracer-necromorph = You can't plant a psychic tracer on a necromorph!
psy-whisper-no-mind = They aren't receptive to your whispers.
psy-whisper-title = Whisper
psy-whisper-prompt = Write a message to send to {THE($target)}
psy-whisper-received = [color=#c43a3a][italic]{$message}[/italic][/color]
psy-whisper-log = {$signal} -> {$target}: [color=#c43a3a]{$message}[/color]
psy-scrawl-title = Bloody Scrawl
psy-scrawl-prompt = Write a message
psy-scrawl-visible = Invisible fingers crudely paint something in blood.
psy-scrawl-examine = It reads: [color=#850707]"{$message}"[/color]
psy-decal-no-space = There is no space for that there!
psy-decal-too-close = Another one is too close!
psy-lock-unpowered = You can't lock an unpowered airlock!
psy-repossess-not-necromorph = That isn't a necromorph!
psy-repossess-empty = No signal is controlling that necromorph!
psy-repossess-kicked = {$signal} has forcibly evacuated you.
psy-false-sound-title = False Sound

# rule
necromorph-containment-title = Containment
necromorph-containment-description = Something dormant waits on the station.
necromorph-signal-briefing = You are a signal, a fragment of the Marker's will. Spread its influence, gather biomass, and make them whole when it awakens.
necromorph-round-end-no-marker = The marker never appeared.
necromorph-round-end-dormant = The marker never woke up.
necromorph-round-end-active = The marker awoke, but some of the crew held on.
necromorph-round-end-crew-dead = [color=#c43a3a]The crew was made whole. The necromorphs win.[/color]
necromorph-round-end-stats = The marker spent {$spent} biomass and has {$necros} necromorphs left.

roles-antag-necromorph-signal-name = Necromorph Signal
roles-antag-necromorph-signal-objective = Serve the Marker. Spread corruption, gather biomass and kill the crew.
ghost-role-information-signal-name = Marker Signal
ghost-role-information-signal-description = Join the horde as a signal of the Marker.
ghost-role-information-signal-rules = You are a team antagonist with the rest of the horde. Kill the crew.

collective-mind-necromind = Hivemind

accent-words-necromorph-1 = Hrr.
accent-words-necromorph-2 = rHr...
accent-words-necromorph-3 = Rrrr!
accent-words-necromorph-4 = HRRRRR!

species-name-necromorph-slasher = Slasher
species-name-necromorph-slasher-enhanced = Enhanced Slasher
species-name-necromorph-leaper = Leaper
species-name-necromorph-leaper-enhanced = Enhanced Leaper
species-name-necromorph-hopper = Hopper
species-name-necromorph-brute = Brute
species-name-necromorph-exploder = Exploder
species-name-necromorph-exploder-enhanced = Enhanced Exploder
species-name-necromorph-puker = Puker
species-name-necromorph-spitter = Spitter
species-name-necromorph-twitcher = Twitcher
species-name-necromorph-twitcher-oracle = Oracle Twitcher
species-name-necromorph-ubermorph = Ubermorph
species-name-necromorph-hunter = Hunter

# false sound
false-sound-slasher-attack = Slasher attack
false-sound-slasher-death = Slasher death
false-sound-slasher-pain = Slasher pain
false-sound-slasher-shout = Slasher shout
false-sound-slasher-shout-long = Slasher long shout
false-sound-slasher-speech = Slasher speech
false-sound-leaper-footstep = Leaper footstep
false-sound-leaper-climb = Leaper climb
false-sound-leaper-pain = Leaper pain
false-sound-leaper-death = Leaper death
false-sound-leaper-attack = Leaper attack
false-sound-leaper-shout = Leaper shout
false-sound-leaper-shout-long = Leaper long shout
false-sound-leaper-speech = Leaper speech
false-sound-puker-attack = Puker attack
false-sound-puker-death = Puker death
false-sound-puker-pain = Puker pain
false-sound-puker-shout = Puker shout
false-sound-puker-shout-long = Puker long shout
false-sound-puker-speech = Puker speech
false-sound-spitter-attack = Spitter attack
false-sound-spitter-death = Spitter death
false-sound-spitter-pain = Spitter pain
false-sound-spitter-shout = Spitter shout
false-sound-spitter-shout-long = Spitter long shout
false-sound-spitter-speech = Spitter speech
false-sound-brute-pain = Brute pain
false-sound-brute-death = Brute death
false-sound-brute-attack = Brute attack
false-sound-brute-shout = Brute shout
false-sound-brute-shout-long = Brute long shout
false-sound-brute-footstep = Brute footstep
false-sound-exploder-attack = Exploder attack
false-sound-exploder-death = Exploder death
false-sound-exploder-pain = Exploder pain
false-sound-exploder-shout = Exploder shout
false-sound-exploder-shout-long = Exploder long shout
false-sound-exploder-speech = Exploder speech
false-sound-hunter-attack = Hunter attack
false-sound-hunter-pain = Hunter pain
false-sound-hunter-shout = Hunter shout
false-sound-hunter-shout-long = Hunter long shout
false-sound-hunter-speech = Hunter speech
false-sound-hunter-regen = Hunter regen
false-sound-twitcher-attack = Twitcher attack
false-sound-twitcher-death = Twitcher death
false-sound-twitcher-pain = Twitcher pain
false-sound-twitcher-shout = Twitcher shout
false-sound-twitcher-shout-long = Twitcher long shout
false-sound-twitcher-speech = Twitcher speech
false-sound-ubermorph-attack = Ubermorph attack
false-sound-ubermorph-pain = Ubermorph pain
false-sound-ubermorph-shout = Ubermorph shout
false-sound-ubermorph-shout-long = Ubermorph long shout
false-sound-ubermorph-speech = Ubermorph speech
false-sound-ubermorph-regen = Ubermorph regen
false-sound-divider-attack = Divider attack
false-sound-divider-death = Divider death
false-sound-divider-pain = Divider pain
false-sound-divider-shout = Divider shout
false-sound-divider-shout-long = Divider long shout
false-sound-divider-speech = Divider speech
false-sound-infector-footstep = Infector footstep
false-sound-infector-attack = Infector attack
false-sound-infector-death = Infector death
false-sound-infector-pain = Infector pain
false-sound-infector-shout = Infector shout
false-sound-infector-shout-long = Infector long shout
false-sound-tripod-footstep = Tripod footstep
false-sound-tripod-attack = Tripod attack
false-sound-tripod-death = Tripod death
false-sound-tripod-pain = Tripod pain
false-sound-tripod-shout = Tripod shout
false-sound-tripod-shout-long = Tripod long shout
false-sound-lurker-attack = Lurker attack
false-sound-lurker-climb = Lurker climb
false-sound-lurker-death = Lurker death
false-sound-lurker-footstep = Lurker footstep
false-sound-lurker-pain = Lurker pain
false-sound-lurker-shout = Lurker shout
false-sound-lurker-shout-long = Lurker long shout
false-sound-lurker-speech = Lurker speech
false-sound-slasher-enhanced-attack = Slasher Enhanced attack
false-sound-slasher-enhanced-death = Slasher Enhanced death
false-sound-slasher-enhanced-pain = Slasher Enhanced pain
false-sound-slasher-enhanced-shout = Slasher Enhanced shout
false-sound-slasher-enhanced-shout-long = Slasher Enhanced long shout
false-sound-slasher-enhanced-speech = Slasher Enhanced speech
