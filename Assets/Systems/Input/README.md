# Rebindable input and prefab key prompts

The project-wide asset remains `Assets/Settings/InputSystem_Actions.inputactions` (configured under Project Settings > Input System Package). No special flag or JSON change is needed to make an Input System action rebindable: runtime binding overrides supply the new paths without overwriting the default asset.

`GameInput` loads saved overrides before the first scene and saves changes under the PlayerPrefs key `Fall2026GameJam.InputBindingOverrides.v1`. Movement now uses this same asset instead of constructing the stale `UniversalInputActions` wrapper. Kitchen interaction and camera zoom already reference the shared asset. Do not create a separate wrapper/action-asset instance for gameplay or UI; it would not receive these overrides.

## Add a controls menu

1. Put `Prefabs/RebindPanel.prefab` beneath a screen-space Canvas. Its authored size is 780 x 650; scale/anchor it for your menu.
2. Ensure the scene has one EventSystem using `InputSystemUIInputModule` (not the old StandaloneInputModule).
3. Enable the panel to build its rows. Keyboard + Mouse and Gamepad buttons switch the displayed bindings. The default map is `Player`; the `RebindSettings` Inspector can target any other map. An empty binding-group string includes all bindings, including arcade/HID bindings.
4. Rebind listens for one control. Escape, Cancel, focus loss, disabling the panel, or the 10-second timeout cancels. Gameplay actions are suspended while listening and their previous enabled states restored afterward. UI navigation remains enabled.
5. Reset removes only that row's override. Reset all restores defaults for the entire shared asset, including maps not currently displayed, and deletes the saved preference.

By default the Player menu exposes exactly eight primary keyboard bindings: **Up (W), Down (S), Left (A), Right (D), Jump, Dash, Interact and Drop**. Each WASD composite part has its own separately labeled row. Clear **Primary Player Bindings Only** on `RebindSettings` to expose other actions and arrow-key alternatives. Existing arrow-key alternatives still work in gameplay; rebinding W does not rebind Up Arrow. Keyboard bindings accept keyboard or mouse controls; gamepad/HID bindings remain on their original device layout. Duplicate bindings are allowed; this does not implement conflict swapping or modifier-chord creation. Escape is reserved for cancellation.

`RebindRow.prefab` is reusable by other menu builders through `KeybindBindingRow.Configure`. The configured row retains a binding GUID rather than treating its original index as a permanent identity.

## Ready-made player keybindings display

Place `Prefabs/PlayerKeybindingsDisplay.prefab` under a Canvas. It is a bottom-left, two-row HUD with zero layout spacing/padding. The top row is **W/Up, A/Left, S/Down, D/Right**; the bottom row is **Jump, Dash, Interact, Drop**, each with its current key followed by its label. It contains eight nested instances of `LabeledBindingDisplay.prefab`. Each reads its exact keyboard binding from the shared player asset, including saved overrides. This display intentionally stays on those individual keyboard binding slots rather than switching to an aggregate WASD/gamepad icon.

`Prefabs/LabeledBindingDisplay.prefab` is the reusable **label + binding display** unit, defaulting to Interact. In its Inspector, set **Binding Label**, **Action Reference**, then choose the individual **Binding** from the dropdown. Composite roots cannot be selected; select `up: <Keyboard>/w` for the W slot, for example. The chosen binding is stored by GUID, so rebinding W to another key or reordering the asset does not change which slot the label follows. Changing the reusable prefab styles all eight nested player entries. These display-only prefabs do not contain rebind buttons; use `RebindPanel.prefab` for editing.

## Display rebound keys anywhere

- Put `Prefabs/BindingDisplay.prefab` inside a UI layout. It defaults to `Player/Interact` on the shared asset.
- Select its InputBindingDisplay component to choose another action/map. Automatic prompts follow the active device; no polling code is needed in your UI.
- For one explicit binding, call `display.SetBindingTarget(action, bindingIndex)`; this is how settings rows display individual composite parts and alternatives. Use `-1` for automatic action/device selection.
- The component instantiates/reuses `BindingItem.prefab` children: configured device icons when available, text keycaps otherwise. Overrides and device changes request a refresh automatically.
- Author sizing, fonts and key backgrounds on `BindingItem.prefab`; set the binding-items parent/layout on `BindingDisplay.prefab`. Composite display modes support grouped icons, separate alternatives, and compact text. If you use many separate keys, allow enough width in the parent layout.

No panel was added to the existing scene: these prefabs are ready for the game's upcoming UI. Existing kitchen prompts already read effective binding display strings.

## Customer-failure control swap

The first incorrect delivery or patience expiration activates a temporary swap of exactly two distinct primary keyboard bindings. All 28 pairs among WASD, Jump, Dash, Interact and Drop are eligible, including cross-action pairs such as Shift and D. Both affected HUD keycaps/icons turn red and show their new effective keys. Further failures preserve the exact mapping.

A successful order restores the pre-penalty player bindings and normal colors, then makes the next failure eligible again. Host teardown also restores bindings. In accordance with the game spec, restoration preserves custom player rebinds rather than resetting them to factory defaults. Temporary swaps never write PlayerPrefs, and manual rebinding/reset is blocked while a penalty is active. Held movement and buffered jump/dash inputs are cleared when the mapping changes.

`KitchenRound` owns the penalty state and emits `PenaltyActivated`/`PenaltyRestored` only on transitions. `KitchenRoundHost` observes committed snapshots immediately (not frame polling) and delegates actual Input System paths to `InputBindingPenalty` through `GameInput`.

## Validation

- **Tools > Input > Validate Control Penalty**: all 28 eligible pairs, Shift/D coverage, exactly two changed bindings/red displays, custom-preference restoration, enable-state preservation, repeated failure, success/re-failure eligibility, teardown, and committed round-outcome integration. Uses an isolated asset and leaves PlayerPrefs unchanged.

- **Tools > Input > Validate Rebinding**: isolated cloned-asset checks for actual interactive keyboard capture, Escape cancellation, single-binding reset, JSON serialization round trip, composite-part overrides, prefab rendering/refresh, and independent rendering of all eight labeled player bindings. Does not change project bindings or PlayerPrefs. Run outside Play mode.
- Edit the existing prefab assets directly to change HUD styling/layout. Labeled key displays are 90×90; the two HUD rows are each 90 pixels high. No HUD/prefab builder scripts are included.
- Manual Play-mode check: open the panel, rebind Jump and a Move part, close it, verify gameplay and prompt changes; restart Play mode to verify persistence. Check Gamepad with a connected controller. Cancel a rebind and disable the panel while listening, verifying gameplay recovers in both cases.

## Upstream provenance and local adaptations

- Rebinding flow based on Unity Technologies' [InputSystem_Warriors](https://github.com/UnityTechnologies/InputSystem_Warriors), commit `b7945bd71c7d47cc1876dd1d046c811fa3a311a4`, particularly `UIRebindActionBehaviour.cs`. Adapted for a shared asset, indexed binding overrides, persistence, device restrictions, cancellation, timeout, and cleanup/restoration.
- `ThirdParty/DeviceKeybindDisplay` copied with original metadata from [Malkito/MonHunVroom](https://github.com/Malkito/MonHunVroom), **main**, commit `37c251023d06010269bb776a592287cdebe6ae58`. Includes the runtime resolver/renderer, editors, device settings and icon assets. Original package README is retained there.
- Two local display-package portability changes: replace the `CupOHappiness.uLayout` assembly dependency with `Unity.ugui`, and remove the optional uLayout refresh block; standard Unity UI layout invalidation is retained. The starter prefabs are authored locally against that renderer, avoiding MonHunVroom-specific fonts/layout components.
- TMP Essential Resources imported because this project did not yet have TMP settings/fonts; these are required by the prefab renderer.

Retain upstream attribution and asset notices when redistributing.
