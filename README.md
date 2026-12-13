# Cryptbound

<img src="Docs/Screenshots/Guardian.jpg" width="500" alt="A knight faces the Granite Watcher in the torchlit crypt">

Cryptbound is a third-person dungeon crawler built with Unity. Parry attacks, choose gifts and defeat eight guardians to unlock the endless Abyss.

Open [Main.unity](Assets/Main.unity) in Unity 6000.7.0f1, enter Play Mode and press **X** in the Game view to begin.

[How to play](Docs/Play.md) · [Development](Docs/Development.md) · [Art and sound](Docs/Art.md) · [Third-party licenses](Docs/ThirdPartyLicenses.md)

## Building Cryptbound with Codex

Codex built Cryptbound in a single session using GPT-6.3 Astra with reasoning effort set to `persistent`.

The first of [**two prompts**](Docs/Prompts.md) described the game and referenced two concept images ([concept1.png](Docs/concept1.png) and [concept2.png](Docs/concept2.png)). After more than two hours, Codex was still refining the game with no clear end in sight. The second prompt brought the session to a close by asking Codex to finish any work in progress and stop.

The task ran for **2 hours, 9 minutes and 2 seconds** and Codex compacted its context **3 times**.

### Codex token costs

| Token usage | Tokens | Standard API rate per million | Estimated cost |
| --- | ---: | ---: | ---: |
| Uncached input | 754,233 | $8.00 | $6.03 |
| Cached input | 104,188,672 | $0.40 | $41.68 |
| Output | 226,770 | $40.00 | $9.07 |
| **Total** | **105,169,675** | | **$56.78** |

The estimate uses [standard API rates](https://developers.openai.com/api/docs/models/gpt-6.3-astra). Development used the Codex allowance included in a ChatGPT subscription. On Plus, Pro and Business plans, GPT-6.3 Astra counts against that allowance at [one-third the rate of GPT-6.2 Astra](https://openai.com/index/introducing-gpt-6-3-astra/). That lower rate made the session remarkably cost-effective in practice.

### Unity AI asset generation costs

The [Unity AI generation logs](Docs/Art.md#unity-ai-usage) recorded the following charges across 72 calls.

| Model | Jobs | Unity AI points charged |
| --- | ---: | ---: |
| Tripo P2 | 21 | 4,263 |
| PATINA Material | 20 | 320 |
| GPT Image 2.6 Flare | 25 | 299 |
| ElevenLabs Music v2.5 | 4 | 258 |
| ElevenLabs Sound Effects V3 | 18 | 49 |
| **Total** | **88** | **5,189** |
