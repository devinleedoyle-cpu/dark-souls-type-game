# SoulsLike Prototype (open world vertical slice)

A playable Dark Souls / *Wuchang: Fallen Feathers* style combat prototype built in
**Unity 6 (6000.5.0f1)**, almost entirely from primitives but with the player now
driven by the **Quaternius "Animated Knight" (CC0)** rigged character + animations and
its licensed sword. The core
loop (parry/riposte, souls economy with death-drop retrieval, bonfire level-up, saved
progress) now lives in a **large open world**: you awake in the coastal town of
**Shorehaven**, follow the great road north through farmlands and a causeway up to the
**Sea-God Shrine** headland (where the Tide Father waits), explore the **Drowned Shore**
beaches and the Tide Hollow sea-cave, and see **Ashen Peak** smouldering on the eastern
horizon. Travel is on foot or by **spirit steed**, plus **bonfire fast travel**. A full
**day/night cycle** (procedural sky, a sun sweeping the horizon, a faint moon and a star
field) turns the afternoon hunt into a moonlit one, and the southern coast is alive with
moving tides and a visible surf. **Xbox controllers work end-to-end**, and the rebuilt
**pause menu** (Esc or the Xbox Menu button) links Resume / Equipment / Inventory / Map /
Journal / Settings / Controls / Quit — with a dedicated **Controls** screen listing every
keyboard and pad binding. Equipped god shards decide what **R** fires.

God-shard loop: kill the *Tide Father* god boss, crush the shard it drops, steal its
**Tidefall** attack, empower the shard — and watch the coast flood. The *Ember
Tyrant* (fire god) and his **Firestorm Nova** are reserved for a future Ashen Peak
slice.

## How to run

**Easiest:** double-click `SoulsLike - Play Now` on your Desktop. Unity opens the
project, loads the open world and starts playing automatically.

Or in the editor:

1. Open the project in **Unity Hub** -> *SoulsLikePrototype* (Unity 6000.5.0f1).
2. Open `Assets/Scenes/SoulsOverworld.unity` (zone scenes stream in automatically).
3. Press **Play**.

The scene was already built, but if you ever want to regenerate it from scratch:

> Menu bar -> **SoulsLike** -> **Build Prototype Scene**

## Controls

| Input                     | Action                          |
|---------------------------|---------------------------------|
| `W A S D`                 | Move (camera-relative)          |
| `Left Shift`              | Sprint (drains stamina)         |
| `Space`                   | **Jump** (vault up ledges)      |
| `Left Shift` + `Space`    | **Roll / dodge** (i-frames, stamina) |
| `Left Mouse`              | Light attack (3-hit combo)      |
| `Q`                       | Heavy attack                    |
| `R`                       | **Weapon Skill** (equipped god shard) |
| `Right Mouse` (hold)      | Block (mitigates damage)        |
| `Right Mouse` (tap)       | **Parry** — big riposte window  |
| `E` or `Left Control`     | Drink Estus-style flask         |
| `E`                       | Interact (bonfire, chests, shards) |
| `C` or `Middle Mouse`     | Lock-on toggle                  |
| `M`                       | Summon / dismiss the **spirit steed** |
| `Space` (while riding)    | **Leap** (stamina, floaty gravity) |
| `Esc`                     | Pause menu (list below)         |
| `Esc` / `B` (in menus)    | Close menus / release cursor    |

**Xbox controller:**

| Input                     | Action                          |
|---------------------------|---------------------------------|
| `Left Stick`              | Move                            |
| `Right Stick`             | Camera                          |
| `LB`                      | Sprint                          |
| `A`                       | Jump (or Interact near a prompt)|
| `B`                       | Roll / dodge / back in menus    |
| `X`                       | Light attack                    |
| `Y`                       | Heavy attack                    |
| `RB`                      | Weapon Skill (god shard)        |
| `D-Pad Up`                | Drink Estus-style flask         |
| `L3`                      | Summon / dismiss the **spirit steed** |
| `R3`                      | Lock-on toggle                  |
| `Menu / Start`            | Pause menu                      |
| `A` / `B`                 | Confirm / back in menus         |

Contextual: `E` (or `A` on the pad) at a **bonfire** opens the level-up / fast-travel
menu, and `F` (or `A`) at a god's **shard** crushes it to unlock its skill.

**Core loop:** fight the Blood Knight, the Hollow Archer, and the **Tide Father** god
boss. Dodge its telegraphed swings and its *Tidefall* shockwave (a growing ring that
detonates around it — get out of radius), *parry* attacks by tapping right-mouse at
the right moment (leaving the boss wide open for a riposte), heal with your 3 flasks.
Kill enemies for **souls**; spend them at the **bonfire** on Vigor (max HP),
Endurance (stamina) and Strength (damage). Die and your carried souls drop at your
death spot — run back to collect them before you die again. Rest at the bonfire to
refill flasks and respawn enemies. Progress is saved to PlayerPrefs.

**God-shard bonus loop:** drop the Tide Father (it enrages below 50% HP and casts a
faster, harder Tidefall). It leaves a glowing **shard** behind — press **F** to
*crush* it. That infuses your weapon with the god's stolen power (**Tidefall** on R,
a shockwave that scales with the shard's level), the coast **floods**, and the god
stays dead for good (even across rest/respawn). At the bonfire you'll find an
**Empower** button that raises the shard's level (more damage + bigger radius) for
souls. Used god weapons are managed in the **Skills** tab of the pause menu —
equip a shard and R uses its attack.

**The open world:** you awake in **Shorehaven**, a colorful timber-and-plaster walled
harbour town on the southern coast (fountain, market, church tower, lighthouse).
Straight north, past farmsteads, hedged fields and a stone bridge, the great road
climbs a **causeway to the Sea-God Shrine** — a walled headland arena where the Tide
Father waits. South of town the **Drowned Shore** beaches and the **Tide Hollow**
sea-cave hold camps and patrols, and a burnt volcano far to the east marks
**Ashen Peak** (currently a placeholder). The overworld terrain is always loaded;
zones stream additively around you via `WorldStreaming.cs`. **Bonfires** (discovered
by touching them) become fast-travel targets in the bonfire menu. **Summon the
spirit steed with M** to gallop and leap across the map.

## How the code is organized

```
Assets/Scripts/
  Core/        Health.cs (generic HP + events), Layers.cs (layer masks),
               SoulsInput.cs (keyboard + Xbox input hub, modern Input System pads)
  Player/      PlayerController (move/sprint/roll), PlayerHealth (i-frames + flask +
               parry entry point), PlayerStamina, PlayerCombat (combo + block + parry)
  Combat/      Hitbox.cs (melee hit probe, overlap-based)
  Camera/      ThirdPersonCamera, LockOnController
  Enemy/       EnemyController (Idle/Chase/Attack/Stagger/Dead, melee OR ranged),
               GodBoss.cs (phases + Tidefall signature, permanent death after crush),
               WaveRing.cs (AoE shockwave used by god + stolen Tidefall),
               Projectile.cs (arrow)
  Systems/     GameManager (death/respawn/rest + streaming ref), Bonfire (checkpoint +
               fast-travel target), SoulWallet (souls), SoulPickup (orbs),
               PlayerProgression (stats + shards + bonfire discovery + save),
               ShardSystem (god shards: crush/empower/equip), GodShard.cs (shard data),
               GodDeathPickup (F-to-crush the god's heartstone), WorldChange (flooding),
               WorldDatabase.cs (cell/bonfire table), WorldStreaming.cs (additive zone
               loading + fast travel), SettingsManager.cs (mouse sensitivity + save),
               DayNightController.cs (smooth 24h sky/sun/moon/ambient/fog cycle),
               AnimatedWater.cs (procedural wave motion for tides and the open ocean)
  Player/      PlayerController (move/sprint/roll + mount leap), PlayerHealth (i-frames
               + flask + knock-off mount), PlayerStamina, PlayerCombat (combo + block
               + parry + equipped god skill on R), PlayerMount (spirit steed)
  Combat/      Hitbox.cs (melee hit probe, overlap-based)
  Camera/      ThirdPersonCamera, LockOnController
  Enemy/       EnemyController (Idle/Chase/Attack/Stagger/Dead, melee OR ranged),
               GodBoss.cs (phases + Tidefall signature, permanent death after crush),
               WaveRing.cs (AoE shockwave used by god + stolen skills),
               Projectile.cs (arrow)
  UI/          UIController (HUD hub), HealthBarUI, StaminaBarUI, BossBarUI,
               BonfireMenuUI (level-up + empower + fast travel), GameMenuUI (Esc pause)
  VFX/         HitStop, ImpactVfx, ScreenShake, HitFlash, DamageNumbers
Assets/Editor/
  PrototypeSceneBuilder.cs           persistent overworld (Shorehaven + countryside +
               shrine headland) + player/enemies/boss/steed
  PrototypeSceneBuilder.Props.cs     town/farm/coast prop kits (houses, barns, bridges)
  PrototypeSceneBuilder.Hud.cs       HUD, bonfire menu, Esc pause menu, slider
  PrototypeSceneBuilder.Zones.cs     Coast_South + Ashen_Peak scenes, Build Settings
  SmokeTest.cs                       "SoulsLike -> Run Smoke Test" (play-mode sanity check)
  AutoOpenAndPlay.cs                 powers the desktop "Play Now" shortcut
```

Key design notes for a beginner:

- **No animation assets needed.** The sword/axe swings are rotated procedurally
  (`swordPivot.localRotation` in `PlayerCombat.UpdateSwingVisual` /
  `EnemyController.UpdateSwingVisual`). Swap in real animations later.
- **Combat timing lives in `AttackData`.** Every number that makes combat feel
  right (windup, active window, recovery, stamina cost) is a tunable field.
- **Parry timing lives in `PlayerCombat`:** tap right-mouse releases an
  `parryActiveWindow`-long catch window; `TryParry()` validates it's frontal,
  negates the hit and calls `EnemyController.OnParried()` for the long stun.
- **Everything is wired by the scene builder**, so you can see exactly which
  script drives which GameObject in `SoulsOverworld.unity` (and the two zone scenes).
- **Input:** the project uses the **Input System package** (`com.unity.inputsystem`,
  1.20.0) with *Active Input Handling = Both*. Keyboard/mouse stays on the classic
  Input Manager, while `SoulsInput.cs` reads the Xbox pad through the Input System —
  add new bindings there and document them in the pause-menu Controls screen.
- **Day/night + water** are runtime scripts, not baked: `DayNightController` drives a
  procedural sky, sun/moon, ambient and fog each frame; `AnimatedWater` bobs the sea.
  The scene keeps placeholder lights so the editor view stays lit.

## Open world notes

- The persistent scene (`SoulsOverworld`) holds terrain, ocean, the Shrine, the
  steed, HUD and `WorldStreaming`; `WorldDatabase.cs` is the single table of zone
  cells (AABB + scene path) and bonfires (fast-travel targets). Add a zone = add a
  cell entry + a builder pass + a build-settings scene.
- Settings (mouse sensitivity) persist to PlayerPrefs under `souls.settings.v1`;
  progression uses `souls.progress.v1`.

---

## Where to get the "intense amount of assets" (all free)

A souls-like needs: player + enemy character models, animation sets, environment
props, VFX and audio. You do not need to spend a cent to prototype.

### 1. Characters & animations — Quaternius (free, CC0) + Mixamo (free)

The player is already a real rigged character: the **Quaternius "Animated Knight"**
pack (`Assets/Import/QuaterniusKnight`, CC0) ships a `KnightCharacter.fbx` with
baked **Idle / Walking / Run / Roll / Jump / Run_swordAttack / Death** clips. The
scene builder instantiates it under `Player/Rider`, attaches `Assets/Animators/
KnightAnimator.controller` (states + the `Speed/ClipSpeed/Grounded/Rolling/
Attacking/Dead` params driven by `ModelAnimatorDriver`), and hangs its `Sword.fbx`
off the right-hand bone. If the pack is ever removed, the builder falls back to the
primitive "Banshee" kit.

For more free rigs/clips:
https://www.mixamo.com (free Adobe account, downloadable as FBX)

- Animations: **Idle**, **Walk**, **Run**, **Dodge/Roll**, **Light Attack (3x)**,
  **Heavy Attack**, **Block**, **Get Hit**, **Death**. All loop/clip-ready.
- How to hook them up:
  1. Download an FBX with "Skin" (character) or "Without Skin" (animations).
  2. Import the character, set the rig to **Humanoid**, drag it into the scene,
     replace the capsule "Body" under `Player`.
  3. Create an **Animator Controller** (right-click Project -> Create).
  4. In `PlayerController`/`PlayerCombat`/`EnemyController`, wherever you see the
     procedural swing or `IsRolling`/`IsAttacking` flags, set an Animator trigger
     instead (e.g. `animator.SetTrigger("LightAttack")`). One pattern: a
     `BattleAnimator` component that receives events from combat and forwards
     them to the Animator — that's the cleanest place to put this glue.

### 2. Environment / props — Unity Asset Store free packs
Search the Asset Store (filter: Free) for:
- "Low Poly Environment", "Fantasy Battle Arena", "Medieval Village", "Nature
  Starter Kit 2" — terrain, ruins, rocks, walls.
- "Stylized Fantasy" free packs from Synty/DungeonMason style studios.
- Keep the existing primitives as gameplay volumes (walls, triggers) and place
  art props on top — that's how pros block out levels anyway.

### 3. Weapons & armor
- Same Asset Store free search: "Weapon", "Sword Low Poly", "Armor".
- For variety cheaply, recolor materials and rescale primitives first.

### 4. VFX
- "All In 1 VFX Toolkit" (free tier), "Unity Particle Pack" (built-in), or
  replace `ImpactVfx` with a scriptable particle system once you import them.
- Current hit sparks are generated in `ImpactVfx.cs` — easy to upgrade.

### 5. Audio
- https://freesound.org (search "sword whoosh", "metal clang", "dodge roll",
  "hit impact").
- Music: https://incompetech.com or free OST packs on the Asset Store.
- Drop clips in `Assets/Audio`, attach via `AudioSource` on the player/enemy,
  play them at the same moments the code currently flashes visuals.

### 6. Lighting/atmosphere (free, built into Unity 6)
- Post Processing (Volume component): bloom for the bonfire, vignette for mood.
- Fog is already enabled for that souls fog look — tune `RenderSettings.fog`.

---

## Suggested roadmap (already done vs next)

**Done in this build:** parry/riposte, souls economy + death-drop retrieval, bonfire
level-up menu, game-saved progress, ranged enemy + projectiles, floating damage numbers,
**boss with an enrage phase**, the **god-shard loop** (god signature attack -> kill ->
crush its dropped shard -> steal the attack -> empower at the bonfire), the **open
world** (big persistent overworld + additive zone streaming: Shorehaven town,
countryside, the Drowned Shore + Tide Hollow coast, the Sea-God Shrine headland
arena), **spirit steed**, **bonfire fast travel**, jump/roll inputs, the **full quality
pass** (fixed house/barn roof geometry, solid mountains/crags, tuned jump + air control,
contextual prop placement in the town, **day/night cycle**, **animated coast/water**,
**first-class Xbox controller support** via the modern Input System, and the **rebuilt
pause menu** with Resume / Equipment / Inventory / Map / Journal / Settings / Controls /
Quit plus a dedicated Controls screen).

1. **Character models for enemies/NPCs/villagers** — the player is done (Quaternius
   knight + clips); the remaining primitive humans (Blood Knight, Hollow Archer,
   villagers, townsfolk) can now reuse the same `KnightCharacter.fbx` palette
   (retint, swap a helmet/shoulder pad) the same way `BuildKnightPlayerRider` does.
2. **Ashen Peak (fire god slice)** — expand the placeholder into the
   Ember Tyrant's arena, his fight, and the **Firestorm Nova** skill (shard data +
   built-in prompt text already staged).
3. **Weapon variety** — different `AttackData` presets (greatsword slow/heavy,
   dagger fast/cheap) and more equippable weapons in the pause menu.
4. **More enemy types** — a fast lunge-in "hound" variant, or a spell-caster that
   creates a `SoulPickup`-style hazard; duplicate `BloodKnight` and change stats.
5. **Level progression** — multiple arenas connected by corridors, more bonfires.
6. **Mount system polish** — a dedicated horse entity (separate rigged steed + seated
   rider with idle/walk/trot/gallop/turn/stop animations) instead of primitives on the
   player. From-Shore gameplay keeps M / L3 to summon.
7. **More world changes** — each god shard you crush should reshape the map
   (`WorldChange.cs` is the pattern: subscribe to `ShardSystem.OnShardAcquired`).
8. **Lighting polish** — tune the `DayNightController` gradients + add bloom/vignette
   post-processing (bonfire glow, mood) via a Volume profile.

## Troubleshooting

- **Player falls through the ground** — ensure the `Ground` object has a
  collider (the builder adds one) and the `CharacterController` is on the player
  root, not a child.
- **Enemy walks into walls** — it uses a CharacterController; if you replace the
  arena, keep walls as colliders and make sure `deaggroRange` fits your room.
- **Hits don't connect** — check the `Hitbox` radius/offset gizmo in the scene
  view (yellow wireframe) and that `Player`/`Enemy` layers exist (the builder
  creates them; if you deleted them, run *Build Prototype Scene* again).
- **UI missing** — run *Build Prototype Scene* to regenerate the `HUD` canvas.
- **Everything magenta** — materials need the Standard shader; rebuilding the
  scene recreates them.
