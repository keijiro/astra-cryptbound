# Cryptbound

<img src="Docs/Cryptbound.png" width="500" alt="A knight approaches a skeleton as a ghost prepares a spell">

Cryptbound is a dungeon crawler built with Unity. Parry attacks, strike back and choose blessings as you descend through ten floors into the Endless Vault.

Open [Cryptbound.unity](Assets/Cryptbound/Cryptbound.unity) in Unity 6000.7.0f1, enter Play Mode and press **X** in the Game view to begin.

[How to play](Docs/Cryptbound.md#controls) · [Combat](Docs/Cryptbound.md#combat) · [Project layout](Docs/Cryptbound.md#project-layout)

## Building Cryptbound with Codex

Codex built Cryptbound in a single session using GPT-6.3 Astra with reasoning effort set to `xhigh`. The task took **24 minutes and 46 seconds**, including one automatic recovery after an interruption. Codex completed the task without compacting its context.

### Codex token costs

The figures below cover only the `xhigh` development session. The cost estimate uses [standard API rates](https://developers.openai.com/api/docs/models/gpt-6.3-astra).

| Token usage | Tokens | API rate per million | Estimated cost |
| --- | ---: | ---: | ---: |
| Uncached input | 216,469 | $8.00 | $1.73 |
| Cached input | 10,120,064 | $0.40 | $4.05 |
| Output | 42,955 | $40.00 | $1.72 |
| **Total** | **10,379,488** | | **$7.50** |

## Art and sound

Two concept images ([concept1.png](Docs/concept1.png) and [concept2.png](Docs/concept2.png)) guided the art direction. The [Unity AI generations](UnityCliGeneratedAssets/Generations) include the original images, music and sound effects alongside their prompts and generation metadata. The game loads its assets from [Resources](Assets/Cryptbound/Resources) and runs offline.

### Unity AI asset generation costs

The local Unity AI logs recorded the following charges across 29 jobs.

| Model | Jobs | Unity AI points charged |
| --- | ---: | ---: |
| ElevenLabs Music v2.5 | 2 | 104 |
| GPT Image 2.6 Flare | 11 | 76 |
| Scenario Texture | 2 | 58 |
| ElevenLabs Sound Effects V3 | 14 | 31 |
| **Total** | **29** | **269** |
