# Cryptbound project notes

## Run and build

Open this project in Unity 6000.7.0f1, load [Main](../Assets/Main.unity) and enter Play Mode. Use the keyboard with the Game view focused. The project uses URP 17.7, the Input System and UI Toolkit. The only build scene is Main. The dungeon and actors are assembled when the scene starts.

The local release is **Cryptbound.app** for Apple silicon. It opens in a resizable 1600 × 900 window. The application identifier is `jp.keijiro.cryptbound`. The standalone player pauses a live run on focus loss. Use the in-game pause menu to adjust music, effects and camera shake.

From an open Editor, a local macOS player can also be built from the project root with Unity CLI. The command writes to `Cryptbound.app`.

```sh
unity command --project-path "$PWD" --result-only build run --target StandaloneOSX --output-path Cryptbound.app --dry-run
unity command --project-path "$PWD" --result-only build run --target StandaloneOSX --output-path Cryptbound.app --confirm
unity command --project-path "$PWD" --result-only build status
```

For distribution, package `Cryptbound.app` and the [Licenses](Licenses/) folder together in the same archive. The build does not copy the [font licenses](ThirdPartyLicenses.md#fonts) automatically. Original generations, local logs and the Unity build backup directory are excluded from the deliverable. The player has no runtime dependency on Unity AI or the generation tools.

## Project layout

| Area | Responsibility |
| --- | --- |
| [Game](../Assets/Cryptbound/Runtime/Game) | Run state, movement, attack timing, projectile contact, guardians, encounter selection, experience, gifts and score |
| [Controller](../Assets/Cryptbound/Runtime/CryptboundController.cs) | Keyboard input, pause state, presentation events, restarts and local records |
| [Stage](../Assets/Cryptbound/Runtime/Stage.cs) | Framing, camera cuts, color grading, impact lighting and spell effects |
| [Spirit](../Assets/Cryptbound/Runtime/Spirit.cs) | World-space facing, rigid torso and hand poses, sword trails and enemy telegraphs |
| [Regalia](../Assets/Cryptbound/Runtime/Regalia.cs) | Crowns, crystals, thorns, lanterns and rotating seals attached to each guardian |
| [Vault](../Assets/Cryptbound/Runtime/Vault.cs) | Recycled corridor sections, procedural masonry, clutter, moving lights and per-floor palettes |
| [Manuscript](../Assets/Cryptbound/Runtime/Manuscript.cs) | UI Toolkit drawing, keyboard prompts, typographic styles, icons and portraits |
| [Score](../Assets/Cryptbound/Runtime/Score.cs) | Two streaming music sources, ambience, pooled effects, ducking and crossfades |
| [Peak guard](../Assets/Cryptbound/Runtime/PeakGuard.cs) | Linked stereo gain reduction for loud simultaneous effects |
| [Shaders](../Assets/Cryptbound/Resources/Shaders) | Stone, metal, fabric, surface detail, dissolves and additive effects |
| [Art report](Art.md) | Source files, transformations, usage, checks and license locations |

The simulation uses a 2D vector in the floor plane. Positive Y in the simulation is forward along Unity's Z axis. It subdivides long frames into steps of at most 1/90 second. Input edges apply once. Melee range, projectile contact time and the shield prompt share the same threat calculation. Rewards and cinematics suspend hostile actions.

The scene controller stores `Runs`, `Score`, `Deepest`, `Oath`, `Music`, `Sound` and `Impact` in local PlayerPrefs. Editor and player progress are independent. Abandoning an attempt preserves unlocked oaths. A new attempt starts with only the selected oath.

## Repeatable tests

[Simulation](../Tests/Simulation) links the game rules directly. It requires the .NET 10 SDK and has no external test packages. Run from the repository root.

```sh
dotnet run -c Release --project Tests/Simulation -- 128
```

With the macOS Editor installed through Unity Hub, the same suite can use its bundled SDK.

```sh
sdk="/Applications/Unity/Hub/Editor/6000.7.0f1/Unity.app/Contents/Resources/Scripting/DotNetSdk"
DOTNET_ROOT="$sdk" "$sdk/dotnet" run -c Release --project Tests/Simulation -- 128
```

The specifications exercise guard break and release, fresh counter input, parries from 15 to 144 fps, projectile interception behind a front rank, movement limits, guardian hit areas, skill selection at the rank cap, combo order, area damage, ward breaking, revival and death.

The number selects seeds per play style. The suite runs two attack policies and four defense policies. The defense percentages indicate how often the test player attempts to time a guard against a recognized threat. It prioritizes offensive skills, moves toward the closest enemy, uses shrines and spends five seconds per gift. Each run checks bounds, progression through every gate and access to the Abyss. These measurements estimate pacing for scripted players. They do not predict a human player's likelihood of winning.

## Pacing checks

The verification run used 128 seeds per policy, for 1,024 simulated attempts in total. Both attack policies encountered all ten techniques in aggregate. The times below average the successful attempts only.

| Attack policy | Guard attempts | B8 cleared | Mean to B9 | Furthest floor |
| --- | ---: | ---: | ---: | ---: |
| Held X | 0% | 0/128 | — | B1 |
| Held X | 45% | 3/128 | 19:10 | B9 |
| Held X | 70% | 123/128 | 18:35 | B12 |
| Held X | 88% | 128/128 | 18:12 | B15 |
| Close X | 0% | 0/128 | — | B1 |
| Close X | 45% | 4/128 | 19:10 | B9 |
| Close X | 70% | 122/128 | 18:46 | B12 |
| Close X | 88% | 128/128 | 18:19 | B15 |

## Real-time playthrough

A separate Unity Play Mode test started with no oath. A temporary input driver sent keyboard state events through the same Input System as the game. It moved, attacked, chose gifts, used shrines and attempted timed guards. It read game state to choose its inputs. It did not set stats or skip encounters. It used normal time at a 1920 × 1080 render resolution, waited around 5.7 seconds at each gift choice and saved occasional stills. The player build excludes the test driver.

Rows show first arrival at a floor, including a pending level choice if one was earned on the previous guardian.

| Arrival | Wall time | Game timer | Level | Kills | Counters |
| --- | ---: | ---: | ---: | ---: | ---: |
| B1 | 0:00 | 0:00 | 1 | 0 | 0 |
| B2 | 1:42 | 1:18 | 6 | 10 | 10 |
| B3 | 3:51 | 2:59 | 11 | 26 | 22 |
| B4 | 6:21 | 4:55 | 16 | 52 | 35 |
| B5 | 8:42 | 6:53 | 20 | 80 | 48 |
| B6 | 11:21 | 9:08 | 24 | 110 | 64 |
| B7 | 13:51 | 11:15 | 28 | 142 | 81 |
| B8 | 16:26 | 13:26 | 32 | 180 | 100 |
| B9 | 18:55 | 15:38 | 36 | 217 | 121 |
| B10 | 21:44 | 18:04 | 40 | 255 | 143 |

The first eight floors took **18:55** including skill choices. The game timer read 15:38. The input driver attempted a guard against about 82% of recognized threats in the first eight floors, then reduced that probability to 65% in the Abyss. This is a scripted timing check on one machine.

The run ended on B10 at 22:17 with 262 kills, 145 counters and a score of 440,460. The Editor recorded 57.7 input updates per second on average, including capture overhead.

## Final presentation checks

The full playthrough preceded the last presentation pass. The attack rules and encounter progression remained the same. The later checks covered the five guide pages, all five starting oaths, a retry after death, the Second Dawn revival, guardian entrances through B9 and the six guardian attack types. For these targeted checks a temporary script arranged encounters at different distances and near either wall. The final parry poses bring the sword tip to the shield and keep the prompt below the point of contact.

Game view tests covered 1280 × 720, 1797 × 1123, 2400 × 1600, 1080 × 1080 and 3840 × 2160. The Editor was returned to 1920 × 1080. The macOS build succeeded with zero warnings and zero errors. Its local ad hoc signature passed verification. It has not been notarized for distribution.

The local capture in `Recordings/Cryptbound.mp4` follows an uninterrupted run from the title through the first guardian and into B2, with the original game audio. It uses scripted keyboard input and predates the last adjustments to the contact poses, camera framing, movement hint and audio peaks. The app contains those adjustments.

## Audio checks

The Editor output used 48 kHz stereo and four 512-sample buffers. The scene has one listener and the game creates 29 sources, including two for music, one for ambience and 26 for effects. A 32-second stress test at maximum music and effects volume repeated eight combinations of simultaneous cues. The initial mix hit full scale on 67 individual channel samples. The final pass reduced duplicate effects in a frame and applied a soft knee above 0.70 on the listener. Running the same combinations yielded zero full-scale samples, a sample peak of 0.893 and a measured true peak of −1.0 dBTP. These are measurements from Unity's audio renderer, independent of the loudness at the speakers.

The implementation uses Unity's [Audio Source](https://docs.unity.com/en-us/engine/6000.7/manual/audio/reference/class-audio-source) and [Audio Listener](https://docs.unity.com/en-us/engine/6000.7/manual/audio/reference/class-audio-listener). See [OnAudioFilterRead](https://docs.unity.com/en-us/engine/6000.7/script-reference/unityengine/monobehaviour/onaudiofilterread) for the sample processing callback and [GetDSPBufferSize](https://docs.unity.com/en-us/engine/6000.7/script-reference/unityengine/audiosettings/getdspbuffersize) for buffer measurements.

