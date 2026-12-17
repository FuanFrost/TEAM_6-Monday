# Menu flow, Settings redesign and keyboard/controller join - build plan

Design only. Nothing here is built yet. Project: Hearty Harvey (Unity 6000.3.23f1). Namespace `CookingGame`.
Rules (Juan): settings live in ScriptableObjects; UI is editable prefabs, nothing created by code at runtime;
icons and bars instead of text panels; never edit teammates' files or third-party packages
(`Assets/Systems/Input/ThirdParty`); no Co-Authored-By lines in commits. English in code, comments, commits.
Note: `Assets/UIStarter` does not exist in this branch; reuse `SelectionFrame.prefab`, `UISelectionFrame`, the
motion kit in `Assets/Scripts/UI/Motion` and `Assets/Systems/Input/Prefabs/RebindPanel.prefab`.

## Decisions already taken (Juan)
- Keyboard setup is a MODE with two options: **Keyboard 2** (WASD = one control, arrows = another, plus gamepads)
  and **Detect controllers** (count real gamepads; fewer than two -> keyboard counts as ONE control).
- Settings UI: **3 tabs with icons** - Sound / Screen / Controls.
- Mode is chosen in **Settings > Controls AND on the join screen** (one shared value).
- Only **2 Players** goes through the join screen; **1 Player** starts the game directly, as today.
- **First device to press is P1**, the second is P2 (any device kind).

## 1. Current state (facts from the code)
- `SettingsMenu` (on `SettingsPanel.prefab`): 3 sliders + fullscreen toggle + resolution prev/next, wired to the
  static `GameAudioSettings` (PlayerPrefs `HeartyHarvey.*`). Flat list of rows, no icons, no tabs.
- `SubPanel` opens/closes a panel, selects `firstSelected`, gives focus back to `opener`, Cancel closes it.
  `PauseMenuController` toggles the pause menu (Pause/Cancel actions) and closes sub panels first.
  MainMenu scene Canvas: `MenuBoard` (Start, Coop, Settings, Controls, Credits, Quit buttons), `SettingsSubPanel`,
  `ControlsSubPanel`, `CreditsSubPanel`, `GameTitle_TXT`. `GameLoader` has `StartButtonPressed` (1P) and
  `StartCoopButtonPressed` (2P) -> `CoopSession.Choose(bool)` -> loads `LayoutScene`.
  LayoutScene has Settings/Controls sub panels reused from the same prefabs.
- `CoopBootstrap` (order -200) runs in `LayoutScene`: P1 keeps the shared asset `GameInput.Actions`
  (the control-scramble penalty works on it) but loses arrows (+ gamepad if `player2OwnsGamepad`); P2 gets a
  private `InputActionAsset` copy (arrows + gamepad, keys from `CoopSettings`). Both `PlayerMovement.UseActions`
  and `KitchenInteraction.UseActions` accept an asset/actions.
- Input actions: `Player/Move` has WASD + arrows + Dpad/stick; UI `Navigate` accepts WASD + arrows + pad;
  UI `Cancel` = Esc / B; `Pause` = Esc / Start. Esc is both Pause and Cancel (existing frame guards handle it).
- Nothing today knows WHICH device a player uses: all gamepads drive P2, keyboard is split by keys.

## 2. New Settings UI (`SettingsPanel.prefab`, rebuilt in place, same GUID)
Layout, 1920x1080 reference, panel ~1100x720, centred, warm card with rounded sprite (same palette as the pause menu):
```
 [Sound icon] [Screen icon] [Controls icon]      <- TabBar (icons only, selected tab = filled, others dim)
 ------------------------------------------------
  ICON  Label            |=====o-----|  80       <- Row: left icon, short label, bar slider, small % number
  ...
 ------------------------------------------------
                      [ <- Back ]
```
- **Tab Sound**: Master (speaker icon), Music (note icon), Effects (plate-clatter/bell icon) - bar sliders with a
  big round handle, step 0.1 on left/right, a speaker "muted" icon variant at 0.
- **Tab Screen**: Fullscreen (switch toggle with two icon states: window / full), Window size (stepper
  `<  1920 x 1080  >`; greyed out and non-selectable while Fullscreen is on).
- **Tab Controls**: Keyboard mode (stepper with TWO icon cards, see 3): `[keyboard x2 icon] Keyboard 2` /
  `[gamepad+keyboard icon] Detect controllers`; "Edit keys" button (opens existing `RebindPanel` via a nested
  `SubPanel`); "Reset keys" button (calls `GameInput.ResetAllBindings`).
- Row component states (Selectable color tint + `SelectionFrame`): normal, highlighted/selected (frame + slight scale
  via the motion kit), pressed, disabled (50% alpha). Mouse hover = same as selected.
- Navigation: Up/Down moves between rows, Left/Right changes sliders and steppers, Up from the first row goes to the
  tab bar, Left/Right on the tab bar switches tab. No LB/RB tab shortcut (decided: the input asset is not touched). Cancel (Esc/B) = back. Explicit `Selectable.navigation` is authored in the prefab.
- On open: first tab selected, first row selected (`SelectOnEnable`/`SubPanel.firstSelected`). Changing tab selects
  that tab's first row. Closing returns focus to the opener (existing `SubPanel`).
- Same prefab is used by the title and by the pause menu (no copies). It must work with `Time.timeScale = 0`
  (use unscaled time in any animation).

Settings and where each is stored:
| Setting | Runtime value (persisted) | ScriptableObject (tuning/defaults/art) |
|---|---|---|
| Master/Music/Effects | `GameAudioSettings` (PlayerPrefs, existing, unchanged) | `SettingsMenuSettings`: slider step, default values, row icons, mute threshold |
| Fullscreen, Window size | `GameAudioSettings` (existing) | `SettingsMenuSettings`: min window width (800 today), icon sprites |
| Keyboard mode | NEW static `ControlSettings.KeyboardMode` (PlayerPrefs `HeartyHarvey.KeyboardMode`, default Keyboard 2) | `JoinSettings`: default mode, mode names/icons |
| Key rebinding | `GameInput` overrides (existing) | n/a |
Persisted player choices cannot live in an SO (it would not survive a build); SOs hold defaults, icons, thresholds.

## 3. Keyboard / controller join
### Data (`Assets/Systems/Coop/Scripts/`, namespace `CookingGame`)
- `enum ControlScheme { KeyboardWasd, KeyboardArrows, KeyboardAll, Gamepad }`.
- `enum KeyboardMode { Keyboard2, DetectControllers }` + static `ControlSettings` (get/set, PlayerPrefs, raises `Changed`).
- Static `PlayerJoin` (port of Wednesday `PlayerJoin.cs`, keep the same style): two slots, each `{ControlScheme, InputDevice}`;
  `Ready`, `Get(slot)`, `Set`, `Clear`, `Contains(device/scheme)`, `ReleaseUnplugged()`. Reset on `SubsystemRegistration`.
- `JoinSettings` SO: key sets that count as WASD join (W A S D Space E Q LeftShift) and Arrows join (arrows, RightShift,
  RightCtrl, Slash, Period); gamepad join buttons (South, West, North - NOT East, that is Cancel; NOT Start, that is
  Pause); excluded keys (Escape, Enter); colors waiting/joined; slot icons; default mode.
### Rules per mode
- **Keyboard 2**: pressing a WASD-set key joins `KeyboardWasd`; an arrows-set key joins `KeyboardArrows`; a pad button joins that
  `Gamepad`. Each scheme/pad can join once. First to join = P1, second = P2.
- **Detect controllers**: let `pads = Gamepad.all.Count`. pads >= 2: only pads can join, keyboard keys are ignored
  (a "keyboard not used" greyed icon is shown). pads == 1: keyboard joins as ONE scheme `KeyboardAll`
  (WASD and arrows both move, Space/E/Q/Shift keys as today). pads == 0: only one control exists, so Start stays locked and the
  "need a second controller" icon (gamepad with +) is shown. The join slots re-evaluate when a pad is plugged/unplugged.
- Start unlocks when both slots are filled. Back (button or Cancel) = `PlayerJoin.Clear()` and close the panel.
### Join screen (`JoinPanel.prefab`, a panel in MainMenu, opened by the "2 Players" button via `SubPanel`)
- Two big slot cards (P1 left, P2 right): empty = dashed outline + pulsing "press a key / button" icon; joined = device icon
  (keyboard WASD / keyboard arrows / keyboard / gamepad), player colour (P2 uses `CoopSettings.player2Tint`), a check mark.
- Mode selector strip on top (stepper, same two icon cards as Settings), writes `ControlSettings.KeyboardMode`; changing it
  clears slots. Bottom: `[<- Back]` and `[Start]` (non-interactable until Ready).
- `PlayerJoinMenu` (port of Wednesday): `[DefaultExecutionOrder(-2000)]`, polls the keyboard/pads, joins, swallows the join
  press (clear selection that frame, restore next frame, `ControllerJoinedThisFrame`) so the same press never clicks a
  button; frees a slot whose device has `!device.added`; with a controller, selection jumps to Start one frame after Ready.
  Change from Wednesday: scheme-aware join (above) and Escape/East excluded.
### Feeding the game
- `GameLoader.StartCoopButtonPressed` is replaced by "open JoinPanel"; Start on the join screen calls the existing
  `CoopSession.Choose(true)` + `GameplayPause.ResetAll()` + load `LayoutScene`. 1 Player: `GameLoader.StartButtonPressed`
  unchanged, `PlayerJoin.Clear()` first (all devices drive the one cook).
- `CoopBootstrap` change (no new SO): replace the hard-coded arrows/gamepad rules with
  `ApplyScheme(InputActionAsset asset, ControlScheme scheme)` used for BOTH players:
  KeyboardWasd = default keys, arrow Move bindings blanked; KeyboardArrows = Move letters blanked and
  Jump/Dash/Interact/Drop = `CoopSettings` paths (jump RightShift, etc. - these fields stay, now "arrows scheme keys");
  KeyboardAll = nothing blanked; Gamepad = every `<Keyboard>/` Player binding blanked and `asset.devices = { thatPad }`.
  P1 still uses the shared asset (keeps the penalty) and P2 the private copy, as today; restore overrides in `OnDestroy`.
  **Any gamepad can pause** (decided): the shared asset's `devices` is NEVER restricted, so UI Navigate/Submit/Cancel/Pause
  accept the keyboard and every pad. A pad player therefore does not use the shared asset for gameplay: when a slot's scheme is
  `Gamepad`, that player gets a private asset copy with `copy.devices = { thatPad }` and `ApplyScheme` blanking all `<Keyboard>/`
  Player bindings (P2 already works this way; P1 now does too via `PlayerMovement.UseActions` and
  `KitchenInteraction.UseActions`). Only a keyboard P1 stays on the shared asset. Risks: (a) the control-scramble penalty only
  swaps primary KEYBOARD bindings, so a gamepad player is never scrambled (accepted, was already true for P2); (b) the shared
  Player map keeps listening to all devices, so nothing else may read it in co-op (camera zoom is already in `disableInCoop`;
  step 2 greps for other `GameInput.Actions` Player readers); (c) private copies must be Enabled/Disabled by their owners and
  disposed in `OnDestroy`, or stale device-bound actions leak into the next scene. `startInCoop` testing flag keeps working
  with default slots (P1 WASD, P2 arrows) when `PlayerJoin` is not Ready.
- `CoopSettings.player2OwnsGamepad` becomes obsolete; keep the field, mark `[Obsolete]`-comment, do not delete (scene refs).
### Device unplugged
- Join screen: slot freed (see above). In game: `PlayerJoin` raises `DeviceLost(slot)` from `InputSystem.onDeviceChange`
  (Removed/Disconnected). `PauseMenuController` opens the menu automatically, shows a `DeviceLostBadge` (gamepad icon with "!" in the
  player colour) next to the Resume button, and disables Resume until the device is back (`Reconnected/Added`). Main Menu stays
  available. A lost keyboard is not handled (cannot happen).

## 4. Flow
```
Title (MenuBoard)
 |- 1 Player -> LayoutScene (no join)
 |- 2 Players -> JoinPanel -> (both joined) Start -> LayoutScene ;  Back -> Title (slots cleared)
 |- Settings -> SettingsPanel (tabs) -> Back/Cancel -> Title (focus on Settings button)
 |- Controls -> RebindPanel      |- Credits |- Quit
Pause (Esc/Start) in LayoutScene: Resume | Settings -> SettingsPanel -> Back -> Pause (focus on Settings) | Controls | Main Menu
End screen: Retry | Back to Main Menu (unchanged)
```
The Settings tab "Controls" is also where Juan changes mode when the join screen is not at hand; mid-match changes apply to
the NEXT match only (the mode row is greyed out in the pause menu's Settings, with a lock icon).
Title button order: 1 Player, 2 Players, Settings, Controls, Credits, Quit (rename `CoopButton` label; keep object names).

## 5. Files that will change (Juan approves this list before step 1)
Scripts (new): `Assets/Systems/Coop/Scripts/PlayerJoin.cs`, `ControlSettings.cs`, `JoinSettings.cs`;
`Assets/Scripts/UI/PlayerJoinMenu.cs`, `SettingsTabs.cs`, `SettingsRow*.cs` (stepper helper), `DeviceLostBadge.cs`.
Scripts (edit): `SettingsMenu.cs`, `GameLoader.cs`, `CoopBootstrap.cs`, `CoopSettings.cs` (comment only), `PauseMenuController.cs`.
Prefabs: `SettingsPanel.prefab` (rebuilt), `JoinPanel.prefab` (new), `PauseMenu.prefab` (badge), `SelectionFrame.prefab` (only if
the row frame needs a size tweak).
Scenes: `MainMenu.unity` (add JoinPanel + SubPanel, rename Coop button label, wire GameLoader), `LayoutScene.unity` (add badge ref on
`PauseMenuController`, nothing else).
ScriptableObjects (new): `Assets/Settings/Game/SettingsMenuSettings.asset`, `Assets/Settings/Game/JoinSettings.asset`.
Existing assets reused untouched: `CoopSettings.asset`, `InputSystem_Actions.inputactions` (not touched).
Art: reuse only icons and sprites already in the project (search `Assets/Sprites`, `Assets/Systems/Input/ThirdParty/DeviceKeybindDisplay`
icons, HUD icons); no PixelLab, no new art. If an icon is missing (e.g. lock), use the closest existing sprite and tell Juan.

## 6. Build steps (one at a time; Claude commits after each; verify = compile + MCP Play test + Juan checklist)
1. **Data & static join** - `PlayerJoin.cs`, `ControlSettings.cs`, `JoinSettings.cs` + asset. Done: compiles, no console errors; Play Mode
   test with `execute_code`: Set/Get/Clear work, `ControlSettings` persists across a domain reload.
2. **CoopBootstrap schemes** - `CoopBootstrap.cs`, `CoopSettings.cs`. Done: with `startInCoop` and default slots the game behaves as
   today (P1 WASD, P2 arrows+pad); forcing slots via code to (Arrows, Wasd) swaps the keys; two fake pads each move only their cook.
   Juan checklist: P1/P2 move, jump, interact on one keyboard; scramble penalty still hits P1.
3. **Join logic** - `PlayerJoinMenu.cs` (+ `JoinPanel.prefab` skeleton). Done: in Play, key/pad presses fill slots in order; unplug frees a slot;
   the join press never clicks a button. Juan: press WASD, then arrows; plug/unplug pad.
4. **Join screen visuals + title wiring** - `JoinPanel.prefab`, `MainMenu.unity`, `GameLoader.cs`. Done: 2 Players opens it, Start locked until
   Ready, Back clears, Start loads the game with the right devices; 1 Player unchanged. Juan checklist: full mode switch (both modes, 0/1/2 pads).
5. **Settings UI** - `SettingsPanel.prefab`, `SettingsMenu.cs`, `SettingsTabs.cs`, `SettingsMenuSettings.asset` (+ icons). Done: all rows work,
   values persist after restart, sliders change volume live, resolution greyed in fullscreen. Juan checklist: mouse, keyboard and pad navigation,
   Back focus, mode row writes the same value as the join strip.
6. **Pause integration** - `PauseMenuController.cs`, `PauseMenu.prefab`, `DeviceLostBadge.cs`, `LayoutScene.unity`. Done: pause -> settings -> back keeps
   focus; Start on EITHER pad (and Esc) opens/closes pause and both pads navigate it; unplugging a pad auto-pauses, Resume locked
   until replug; mode row locked in pause.
7. **Polish & regression** - fix what Juan's checklist found, run `unity_get_compilation_errors`, play title -> 2P -> game -> pause -> settings -> menu.
Each step ends with an interactive visual Pasó/Falló checklist for Juan (one change tested at a time); Claude records "before" evidence itself.

## 7. Open questions
None left. Juan's answers are folded into the plan:
1. Any gamepad can pause -> shared asset never device-restricted, pad players use private copies (section 3).
2. Unplugged pad in play -> auto-pause, Resume blocked until it returns (section 3).
3. Detect controllers with one pad -> keyboard is ONE control (WASD and arrows move the same cook); two people on one keyboard use Keyboard 2.
4. Icons -> reuse existing project sprites only, no PixelLab; no LB/RB tab switching.
5. 1 Player -> every device keeps controlling the single cook, no join screen.
