# Cryptbound

Open `Assets/Cryptbound/Cryptbound.unity` in Unity 6000.7.0f1 and enter Play Mode.
On macOS, you can also open the local build, `Cryptbound.app`, from the project
root. Press **X** to begin.

![A knight approaches a skeleton as a ghost prepares a spell.](Cryptbound.png)

## Controls

| Key | Action |
| --- | --- |
| Arrow keys | Advance, retreat or strafe |
| X | Strike, hold to repeat, or press again for a counter |
| Z | Raise your shield, or tap just before impact to parry |
| Left / Right, then X | Choose and learn a blessing |
| Esc | Pause or resume, quit from the title screen |
| M | Toggle sound |
| R while paused | Abandon the current run |

## Combat

Move toward enemies until a gold diamond appears beside the target's health
bar. Your knight aims automatically. Watch the raised sword or fist and
the countdown above the enemy. When the warning turns gold, tap **Z**.
Against a ghost, time the parry to the arrival of the spell. You can also
strafe away from its landing circle.

![A perfect parry opens a brief counter window.](Parry.png)

Press **X** during the close-up to counter. A counter restores 55% of maximum
stamina. Holding a block drains stamina continuously and each impact costs
more. Lower the shield between attacks. If your guard breaks, release **Z**
before raising it again.

## Descent

Each level increases maximum health and attack power. Choose one of three
blessings, with up to three ranks per skill. Chain Strike unlocks follow-up
attacks while you hold **X**. Focus widens the parry window. Swift Stride
makes it easier to sidestep incoming attacks.

Defeat the guardian to open the next floor. Crossing the seal restores
stamina and up to 32% of maximum health. After the tenth seal, the Endless
Vault scales enemy health and damage every floor. Death ends the run.
Your deepest floor is saved locally.

## Project layout

- `Delve.cs` controls progression, encounters and rewards.
- `Combat.cs` handles movement, attack timing, stamina and damage.
- `CryptGame.cs` connects the simulation to input, sound and the camera.
- `CryptStage.cs`, `CryptCast.cs`, `CryptEffects.cs` and `CryptHud.cs` render the dungeon, characters, effects and interface.
- `Assets/Cryptbound/Resources` contains the runtime art, audio and shaders.
  Images and sound were generated with Unity AI using the supplied concepts
  as art direction. The original generation records are kept locally under
  `UnityCliGeneratedAssets`. The game runs offline.
