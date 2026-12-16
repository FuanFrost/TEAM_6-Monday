# UIStarter kit (Unity 6, Input System)

## Menus
1. Import `UIStarterUnity6_v3.unitypackage`.
2. `Tools > UIStarter > Setup Main Menu And Start Menu` builds the title, game, win and lose scenes.
3. Open StartScene and MainScene, run `Tools > UIStarter > Add Settings To Open Scene`, save.

## What you get
- Title screen, pause menu and result screens, with mouse, keyboard and gamepad navigation.
- Settings: master and effects volume, resolution, FPS limit, control list (keyboard or gamepad).
  The list reads the "Player" map of the project's Input Actions; an action you do not have shows "-".
- Sounds: drop clips into `Assets/Settings/Resources/SoundLibrary`, play with `Sfx.Play(Sound.Jump)`.
  Buttons click on their own.
- Google Stadia controller support (nothing to set up).

## Dialogue (optional)
1. `Tools > UIStarter > Install Yarn Spinner` and wait for it to finish.
2. Import `UIStarterUnity6_v3_Dialogue.unitypackage`.
3. Drag `Assets/StarterDialogue/DialogueBox` into a scene and press Play.
4. Write lines in `Sample.yarn` as `Name: text`. Add the names and portraits on the prefab's
   `DialogueBoxPresenter`. Space, Enter, A or click moves on.
