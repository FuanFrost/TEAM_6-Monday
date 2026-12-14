# How this project works

Unity 6000.3.23f1, Universal 2D (URP).

## Scenes (`Assets/Scenes`)

| Scene | What it is |
|---|---|
| `StartScene` | Title screen. Press Play here to see the whole flow. |
| `MainScene` | Test level. Press Play here to try movement directly. |
| `YouWinScene`, `YouLoseScene` | Result screens (nothing in the level loads them yet). |

## Controls

| Action | Keyboard | Gamepad |
|---|---|---|
| Move | A/D, arrows | Left stick, d-pad |
| Jump | Space | A / Cross |
| Dash | Shift, Left Ctrl | X / Square, RB |
| Crouch | S, down arrow, C | Stick down, B / Circle |
| Pause | Esc | Start |

**Change a button:** open `Assets/Settings/InputSystem_Actions`, map `Player`. No code needed.
The pause button is read in `UIStarter/Runtime/BattlePauseMenuController.cs`.

## Tuning movement

Edit `Assets/Settings/Gameplay/ClassicMovement`. Every field has a tooltip.
Changing the default numbers in `MovementSettings.cs` does **not** change this asset.

## Scripts

| File | Job |
|---|---|
| `Scripts/Player/PlayerController2D.cs` | Run, jump, dash, wall slide, crouch, respawn |
| `Scripts/Player/MovementSettings.cs` | The numbers used by the controller |
| `Scripts/CameraFollow2D.cs` | Camera follows the player |
| `UIStarter/Runtime` | Menus, pause, gamepad navigation |
| `UIStarter/Editor` | Menu builder: Tools > UIStarter |

## Settings menu

Opened from the title screen and the pause menu: master and effects volume, resolution (only
visible in a build), frame limit, and the controls for keyboard or gamepad, whichever is in use.
Prefab: `Assets/Prefabs/UI/SettingsMenu`. Running Tools > UIStarter again rebuilds the menus and
removes the Settings buttons.

## Sounds

Drag audio clips into `Assets/Settings/Resources/SoundLibrary` (jump, wall jump, dash, land, fall out,
button click, pause menu). Empty slots are silent. UI buttons get the click sound automatically.
To play one from your own script: `Sfx.Play(Sound.Jump);`

## Building a level

- Every floor and wall needs a `BoxCollider2D` and the layer **Ground**, or the player goes through
  the ground checks (no jumping, no sliding).
- The player prefab is `Assets/Prefabs/Player.prefab`. Its pivot is at the feet.
- **Wall slide:** in the air, hold the direction of a wall. The block must be at least 1 unit tall
  (`minWallHeight`).
- **Wall jump:** while holding a wall, press jump to kick off it. Jump between two facing walls to
  climb. See `Wall Jump Shaft` at the end of `MainScene`.
- A standing player is 2.75 tall, crouched 1.375. A gap between those heights forces a crouch.

## Using the player from other scripts

- Read: `IsGrounded`, `IsCrouching`, `IsDashing`, `IsWallSliding`, `Facing` (good for animation and sound).
- `Respawn()` sends the player to the start. Call it from spikes or enemies.
- `UseScriptedInput = true` plus `SetScriptedInput`, `PressJump`, `PressDash` controls the player from code.

## Ship parts (win condition)

Collect every ship part in the level: the player does a little crouch dance and the win screen loads.
Add more by dragging `Assets/Prefabs/ShipPart` into the scene; the counter updates by itself.

## Dialogue

Yarn Spinner is installed. Example files are in `Assets/CutsceneYarnSpinner` (from another game, replace the text).

## Story (crash, dialogue, ending)

- `Prefabs/Story` is placed in MainScene where the ship crashes. `LevelStory` plays the fall, the hop out of the wreck and the opening talk; `ShipPartGoal` calls it again after the last part.
- The words are in `Dialogue/Story.yarn`. Write `AI:` or `You:` before each line.
- The dialogue box is inside the Story prefab (`Dialogue Canvas`). Portraits are set per name in `DialogueBoxPresenter`.
- Next line: Space, Enter, A or click. Skip the opening: Esc, B or Start.
- `PlayerAnimator` (on Player > Body > Astronaut) animates the single astronaut picture with code.
