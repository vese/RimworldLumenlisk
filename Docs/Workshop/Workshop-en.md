# Lumenlisk

Adds the lumenlisk — a rare, genderless lizard the size of a fox. Skittish, quick, and softly glowing.

## The animal

- A solitary herbivore that rarely wanders into boreal and temperate forests, tropical rainforests, arid shrublands, deserts and extreme deserts — and, with Odyssey, into grasslands, glowforests and lava fields.
- Which biomes it shows up in, and how often, is set by the mod's spawn weights (four tiers). Lumenlisk has no spawn setting of its own: to change the spawn rate per biome, use the Choose Wild Animal Spawns mod (Steam Workshop) or patch the mod's defs. Compatible with Choose Wild Animal Spawns: the lumenlisk is in its lists, and the rates set there apply to it. Change the rate of the wild kind, «lumenlisk» — «domestic lumenlisk» never appears in the wild.
- Flees from anything the size of a colonist or larger; it senses vibrations. How vigilant it is — a mod setting (see below).
- Fast: 5.2 cells per second. Grows up in two years, lives about four.
- Hard to tame in the wild (80 % wildness: about 14 % with Animals 10), calm once tamed; learns Obedience. Yields valuable glowing lumen hide.
- Glows in the dark: its own cell and the four neighbouring cells in a straight line, up to the game's lighting ceiling (50 %).
- Instead of blood it leaves a glowing fluid; its voice is a rodent's squeak, not an iguana's grunt.

## Trainable abilities

Gizmos on a tamed animal; both require Obedience.

- **Disorientation pulse** (cooldown 225 s, radius 8 cells): a flash of light. For 10 seconds enemies in the radius get −30 % hit chance — in shooting and in melee — and −20 % move speed; allies on the same 10 seconds become **illuminated**: +15 % hit chance, and blinding smoke and weather no longer hinder their shooting. Mechs are not affected, the effects do not stack.
  - Cast by hand and automatically when an enemy comes within 10 cells — only once trained.
  - In response to pain — an instinct: a wild, untrained animal releases the pulse too.
  - A tamed animal tells enemies from allies by faction; a wild one is formally at war with nobody, so it only hinders the one who wounded it or hunts it.
- **Light of vitality** (cooldown 300 s, radius 6 cells): for 24 in-game hours the animal glows brighter than usual, and allies nearby — while they stay in the light — get hungry 40 % slower and tired 50 % slower.
- When cast, each ability has its own effects: the pulse — a flash above the animal, a ring out to the edge of the radius, sparks and a sound; the light of vitality — a warm flash above the animal, a warm ring out to the edge of the radius, a sound, and glowing motes rising around the animal.
- The useful effects are signed with their own colour in the Health card, so they do not look like a disease.
- With Odyssey both abilities are a special training: ordered with one checkbox in the «Special training» column — the way the thrumbo's own special training is ordered. Without Odyssey they are trained from the animal's card.

## Reproduction: the cocoon

- A well-fed adult tame lumenlisk forms a cocoon on command (**Form cocoon** — an adult with food above 60 % and a free cell next to it; the game asks for confirmation, since the animal and its training will be lost). A wild one does so rarely, on its own: once a day it decides, with a 3 % chance.
- Three days later two hatchlings emerge. Destroying the cocoon kills them: a message, a sound, splashes and glowing slime — no hatchlings. The animal in the cocoon disappears without a corpse, thoughts or a death letter.
- The cocoon (50 HP) cannot be moved, deconstructed or minified.
- From a wild lumenlisk two wild hatchlings come out, from a tamed one (of either kind) two domestic ones. Hatchlings always come out without a master: they need to be tamed. The domestic kind is easy to tame (about 65 % with Animals 10 — against about 14 % for the wild kind) and does not go feral.
- Six hours before hatching, a countdown letter appears on the right — like an order about to expire: «Lumenlisk cocoon» or «Lumenlisk cocoons». A click moves the camera to the cocoon, a right-click removes the letter until the end of the countdown. The letter does not open by itself.
- For two days the hatchlings move at 20 % speed, barely sleep and do not flee from colonists — they can be tamed without a chase.
- With the Animal Traits System mod the hatchlings get its traits — random and inherited from the parent. Which traits fit the lumenlisk is decided by that mod.

## Lumen hide

- Rare and expensive leather: holds well against cutting and heat; things made from it are sturdier than usual.
- A stack of the hide and things made from it glow with the same light as the animal: radius 3 cells — its own cell and the neighbours in a straight line, up to 50 % (the game's ceiling), about 40 % on the diagonals. Worn clothing does not glow.

## Compatibility and settings

- Requires **Harmony**. No DLC required.
- **Animal Traits System** — an optional soft integration: hatchlings from the cocoon get traits by that mod's rules. Without it the behaviour does not change.
- **Choose Wild Animal Spawns** — compatible: the lumenlisk is in its lists, and the rates set there apply to it.
- The mod's settings are one block: **How lumenlisks notice threats** — «Check every half second» (default: the animal looks around on its own and, seeing a large creature, drops what it is doing and runs) or «Only when picking a new action» (cheaper: the animal notices a threat when it decides what to do next and does not drop its current action — it may come close to danger and flee too late). The choice applies at once and is saved between launches.

## Source code

https://github.com/vese/RimworldLumenlisk
