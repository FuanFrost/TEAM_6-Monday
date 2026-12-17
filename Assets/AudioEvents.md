# Audio feedback: prefab instances and events

## Super basic guide: add a new sound

**Example: replace the player's jump sound. No coding needed.**

1. **Import the sound.** Drag your `.wav`, `.ogg`, or `.mp3` file into Unity's **Project** window, inside an `Assets` folder (for example, `Assets/Audio/`). Wait for Unity to import it.
2. **Open BroAudio.** Choose **Tools > BroAudio > Library Manager**.
3. **Choose a library.** Select an existing library, or click the library list's **+** button to create one. Give a new library a simple name such as `Gameplay`. A library is just a folder-like collection of named sounds.
4. **Add the clip.** Drag the imported audio clip **from the Project window onto the library entry** in Library Manager. BroAudio creates a named sound entry (an **AudioEntity**) containing that clip. Importing the file into Unity alone does not add it to BroAudio.
5. **Check the sound entry.** Give it a recognizable name, such as `PlayerJump`. Use the **SFX** audio type for gameplay effects, adjust its volume, and leave **Loop** and **Seamless Loop** off for a one-shot sound. Use the preview/play control to listen.
6. **Assign it to an event.** Open `Assets/Scenes/TestScene.unity`, select **Player** in the Hierarchy, and find **Player Audio Feedback** in the Inspector. Open the **Jump** sound dropdown and select your new `PlayerJump` entry. Select the BroAudio entry, not the raw audio clip.
7. **Save and test.** Save the project and scene, enter Play Mode, and jump. Make Inspector changes outside Play Mode so they are not lost when you stop.

**For other events:** use the same steps, but change the matching field on **Player Audio Feedback**, **Kitchen Audio Feedback**, or **Camera Audio Feedback**. The tables below list every field and its trigger. To change zoom audio, select **Player / Player Follow Camera** instead of Player.

**Scene vs. prefab:** saving the scene keeps the assignment in TestScene. To reuse it on future Player instances, apply that sound-field override to the Player prefab using Unity's prefab override controls. Do not apply unrelated overrides or scene-specific kitchen references by accident.

### If you cannot hear it

- Make sure the new entry previews correctly in Library Manager.
- Check that the event's sound field is assigned and its audio feedback component is enabled.
- Check the sound volume, Game view audio mute setting, and your system volume.
- Make sure you triggered the right event; for example, `newOrder` does not replay the order already present at startup.
- Do not add an extra AudioSource or manager. BroAudio handles playback automatically.

**Optional variations:** dragging several clips onto a library offers `MultipleForEach` (separate sound entries) or `OneForAll` (several clips in one entry). For varied footsteps, use `OneForAll` and select a Random or Shuffle play mode on that entry.

Always add/edit library entries through BroAudio's editor; do not hand-edit its `.asset` files.

## Where the components were added

Current wiring in `Assets/Scenes/TestScene.unity` (after prefab overrides were applied):

| Prefab storing the audio addition | TestScene object | Audio component |
| --- | --- | --- |
| `Assets/Systems/PlayerController/Player.prefab` | `Player` | `PlayerAudioFeedback` |
| `Assets/Systems/PlayerController/Player.prefab` | `Player` | `KitchenAudioFeedback` |
| `Assets/Systems/PlayerController/Player.prefab` (on its nested camera instance) | `Player / Player Follow Camera` | `CameraAudioFeedback` |

The camera itself comes from `Assets/Systems/CameraController/Player Follow Camera.prefab`, but its audio addition is stored in the enclosing Player prefab, not that standalone camera asset. A fresh Player instance includes the observers; assign its scene-specific kitchen host and optional rejection source. A fresh standalone camera prefab does not include the audio observer.

No audio components were added to the kitchen, ingredient box, plate, customer, scoreboard, order card, follower, or prompt prefabs. Their gameplay feedback is handled centrally by `KitchenAudioFeedback` on the player.

This placement is scene wiring, not a kitchen-audio requirement: `KitchenAudioFeedback.host` explicitly references `Kitchen`, while its optional `interaction` references `Player` for rejection events. The observer can instead live on any GameObject and run with only a host assigned. It does not add or require player/input scripts.

## PlayerAudioFeedback

Script: `Assets/Systems/PlayerController/Scripts/PlayerAudioFeedback.cs`

| SoundID field / event | When it plays | Assigned placeholder |
| --- | --- | --- |
| `footsteps` | Moving horizontally while grounded, not jumping or dashing; repeats every 0.28 seconds by default. | `Footsteps` |
| `jump` | A ground jump executes. | `Collectible` |
| `wallJump` | A wall jump executes. | `Collectible` |
| `dash` | A dash starts. | `EnterEffectZone` |
| `land` | Movement detects landing after its airborne grace period. | `Footsteps` |
| `wallSlide` | Sliding down a wall above the minimum speed; repeats every 0.4 seconds by default. | `Footsteps_Sand` |

Default minimum movement speed for footsteps and slide ticks: 0.5 world units/second. Repeated movement sounds do not run while paused.

## KitchenAudioFeedback

Script: `Assets/Systems/Kitchen/Scripts/KitchenAudioFeedback.cs`

| SoundID field / event | When it plays | Assigned placeholder |
| --- | --- | --- |
| `pickup` | Empty hands become occupied: collecting an ingredient or picking up a world ingredient/plate. | `Collectible` |
| `drop` | A held item is successfully placed into the world. | `Footsteps` |
| `deposit` | A held ingredient is successfully added to a placed plate. | `UISound` |
| `rejected` | KitchenInteraction reports an invalid interaction or blocked drop. | `EnterEffectZone` |
| `newOrder` | A newly active order appears after the component establishes its initial snapshot. | `UISound` |
| `orderCompleted` | A correctly assembled plate is served; scoring is part of the same result. | `BigCollectible` |
| `incorrectDelivery` | A submitted plate does not match the active order. | `EnterEffectZone` |
| `orderExpired` | The active order runs out of patience. | `EnterEffectZone` |
| `plateRespawned` | A replacement empty plate spawns after a delivery. | `Collectible` |
| `patienceWarning` | The same active order first transitions into Angry mood. | `UISound` |

Rejected-action sounds have a default 0.15-second cooldown. Serving does not also play the ordinary drop/deposit sound; plate respawn has its own sound. Initial scene state and old results are not replayed when the component is enabled. Customer movement, queue arrivals/departures, neutral mood changes, and prompt focus changes have no separate audio event.

## CameraAudioFeedback

Script: `Assets/Systems/CameraController/Scripts/CameraAudioFeedback.cs`

| SoundID field / event | When it plays | Assigned placeholder |
| --- | --- | --- |
| `zoom` | An explicit zoom command actually changes the final orthographic size. | `UISound` |

Default cooldown: 0.12 seconds. No sound plays while paused, when zoom is clamped without changing size, or for automatic camera following/confinement updates.

## Changing sounds

Select the listed instance in TestScene and edit its audio component's SoundID fields. All assigned placeholders are existing entities under `Assets/BroAudio/Samples/Demo/AudioAssets/Demo/`; they are not final sound design. Unassigned fields remain silent. All playback goes through the shared `GameAudio.FeedbackAudio` BroAudio adapter, without additional AudioSources on these objects. Gameplay has no references to audio modules; movement, camera, round, and interaction events remain usable by non-audio observers. Playback exceptions are logged inside the adapter rather than escaping into gameplay.

See [AudioSetup.md](AudioSetup.md) for integration and verification notes.
