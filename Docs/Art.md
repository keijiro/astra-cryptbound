# Cryptbound art and sound

The knight, its enemies and the crypt follow the two supplied concept sheets. The first sheet set the over-the-shoulder framing and mix of blue light and warm fire. The second supplied the six character designs. The game draws the characters and environment from 3D meshes. All gameplay captures come from Unity.

## Unity AI usage

The Unity AI generation logs identify **muse-team** (20067061194790) as payer. The 72 generation calls produced 88 files and 88 matching metadata records. All 88 jobs completed and all costs were reported. The sum of the per-call upper bounds reflects the quotes for this work.

| Model | Calls | Jobs | Charged | Upper bound |
| --- | ---: | ---: | ---: | ---: |
| ElevenLabs Music v2.5 | 4 | 4 | 258 | 324 |
| ElevenLabs Sound Effects V3 | 18 | 18 | 49 | 152 |
| GPT Image 2.6 Flare | 25 | 25 | 299 | 1,700 |
| PATINA Material | 4 | 20 | 320 | 452 |
| Tripo P2 | 21 | 21 | 4,263 | 5,103 |
| Total | 72 | 88 | 5,189 | 7,731 |

The last closing balance reported 473 of 89,510 credits. Earlier jobs ran concurrently and some reported a lagging balance. The tables below keep each closing reading separate. A dagger marks readings that may have preceded settlement. No downloads are outstanding.

Commit each original file together with its `.unityai.json` sidecar in [Generations](../UnityCliGeneratedAssets/Generations). Keep sidecars out of `Assets/`. Git ignores `UnityCliGeneratedAssets/Logs/`. The project includes the prepared [models](../Assets/Cryptbound/Resources/Models), [stone textures](../Assets/Cryptbound/Resources/Stone), [interface](../Assets/Cryptbound/Resources/Interface) and [audio](../Assets/Cryptbound/Resources/Audio). The build runs without the original generation folder, an AI service or a Unity account.

Open the gallery from the project root.

```sh
unity ai preview "UnityCliGeneratedAssets/Generations" --open
```

The gallery includes model, UV, image and audio views. Open an image and press **A** to annotate it. The metadata beside each source contains its parameters, job and asset IDs.

## Source checks

The following measurements describe the original generations. The runtime versions use separate pivots, texture import settings and audio processing.

### Models

Tripo generated unrigged GLBs with UVs for all meshes. The source meshes have open boundaries. The game uses double-sided shading for thin, torn fabric and other open surfaces. Frost has a deliberately glossy ice finish. The facing, scale and pivot of each object were adjusted for the game.

The knight, both skeletons and the golem each use a torso and two independent hands. Their mesh islands were grouped and recentered before FBX export. Both ghosts keep a single body. No imported animation or skeleton drives these actors. Inspection in Unity found 386,536 triangles across the 21 imported FBX files. Each mesh has vertex normals, UVs and tangents, with zero bind poses. The material uses color, tangent-space normals and packed occlusion, roughness and metalness. Characters use up to 2K textures. Most props use up to 1K.

| Source and settings | Triangles | Open edges | UV meshes | Bones | Glossy share | FBX |
| --- | ---: | ---: | ---: | ---: | ---: | --- |
| [Archive.glb](../UnityCliGeneratedAssets/Generations/Archive.glb) · [metadata](../UnityCliGeneratedAssets/Generations/Archive.glb.unityai.json) | 17,477 | 2,283 | 1/1 | 0 | 2% | [Archive](../Assets/Cryptbound/Resources/Models/Archive.fbx) |
| [Bones.glb](../UnityCliGeneratedAssets/Generations/Bones.glb) · [metadata](../UnityCliGeneratedAssets/Generations/Bones.glb.unityai.json) | 23,330 | 6,639 | 1/1 | 0 | 3% | [Bones](../Assets/Cryptbound/Resources/Models/Bones.fbx) |
| [Brazier.glb](../UnityCliGeneratedAssets/Generations/Brazier.glb) · [metadata](../UnityCliGeneratedAssets/Generations/Brazier.glb.unityai.json) | 6,713 | 887 | 1/1 | 0 | 0% | [Brazier](../Assets/Cryptbound/Resources/Models/Brazier.fbx) |
| [Cage.glb](../UnityCliGeneratedAssets/Generations/Cage.glb) · [metadata](../UnityCliGeneratedAssets/Generations/Cage.glb.unityai.json) | 11,795 | 1,569 | 1/1 | 0 | 2% | [Cage](../Assets/Cryptbound/Resources/Models/Cage.fbx) |
| [Caldera.glb](../UnityCliGeneratedAssets/Generations/Caldera.glb) · [metadata](../UnityCliGeneratedAssets/Generations/Caldera.glb.unityai.json) | 14,468 | 357 | 1/1 | 0 | 13% | [Caldera](../Assets/Cryptbound/Resources/Models/Caldera.fbx) |
| [Catacomb.glb](../UnityCliGeneratedAssets/Generations/Catacomb.glb) · [metadata](../UnityCliGeneratedAssets/Generations/Catacomb.glb.unityai.json) | 20,329 | 2,797 | 1/1 | 0 | 3% | [Catacomb](../Assets/Cryptbound/Resources/Models/Catacomb.fbx) |
| [Coronation.glb](../UnityCliGeneratedAssets/Generations/Coronation.glb) · [metadata](../UnityCliGeneratedAssets/Generations/Coronation.glb.unityai.json) | 18,576 | 2,701 | 1/1 | 0 | 8% | [Coronation](../Assets/Cryptbound/Resources/Models/Coronation.fbx) |
| [Door.glb](../UnityCliGeneratedAssets/Generations/Door.glb) · [metadata](../UnityCliGeneratedAssets/Generations/Door.glb.unityai.json) | 14,525 | 4,198 | 1/1 | 0 | 0% | [Door](../Assets/Cryptbound/Resources/Models/Door.fbx) |
| [Frost.glb](../UnityCliGeneratedAssets/Generations/Frost.glb) · [metadata](../UnityCliGeneratedAssets/Generations/Frost.glb.unityai.json) | 12,101 | 491 | 1/1 | 0 | 63% | [Frost](../Assets/Cryptbound/Resources/Models/Frost.fbx) |
| [Knight.glb](../UnityCliGeneratedAssets/Generations/Knight.glb) · [metadata](../UnityCliGeneratedAssets/Generations/Knight.glb.unityai.json) | 38,547 | 7,642 | 1/1 | 0 | 1% | [Knight](../Assets/Cryptbound/Resources/Models/Knight.fbx) |
| [Lord.glb](../UnityCliGeneratedAssets/Generations/Lord.glb) · [metadata](../UnityCliGeneratedAssets/Generations/Lord.glb.unityai.json) | 30,431 | 340 | 1/1 | 0 | 0% | [Lord](../Assets/Cryptbound/Resources/Models/Lord.fbx) |
| [Masonry.glb](../UnityCliGeneratedAssets/Generations/Masonry.glb) · [metadata](../UnityCliGeneratedAssets/Generations/Masonry.glb.unityai.json) | 6,624 | 1,210 | 1/1 | 0 | 0% | [Masonry](../Assets/Cryptbound/Resources/Models/Masonry.fbx) |
| [Ossuary.glb](../UnityCliGeneratedAssets/Generations/Ossuary.glb) · [metadata](../UnityCliGeneratedAssets/Generations/Ossuary.glb.unityai.json) | 7,284 | 466 | 1/1 | 0 | 5% | [Ossuary](../Assets/Cryptbound/Resources/Models/Ossuary.fbx) |
| [Relics.glb](../UnityCliGeneratedAssets/Generations/Relics.glb) · [metadata](../UnityCliGeneratedAssets/Generations/Relics.glb.unityai.json) | 8,469 | 980 | 1/1 | 0 | 3% | [Relics](../Assets/Cryptbound/Resources/Models/Relics.fbx) |
| [Revenant.glb](../UnityCliGeneratedAssets/Generations/Revenant.glb) · [metadata](../UnityCliGeneratedAssets/Generations/Revenant.glb.unityai.json) | 29,296 | 2,283 | 1/1 | 0 | 13% | [Revenant](../Assets/Cryptbound/Resources/Models/Revenant.fbx) |
| [Sconce.glb](../UnityCliGeneratedAssets/Generations/Sconce.glb) · [metadata](../UnityCliGeneratedAssets/Generations/Sconce.glb.unityai.json) | 9,403 | 709 | 1/1 | 0 | 0% | [Sconce](../Assets/Cryptbound/Resources/Models/Sconce.fbx) |
| [Sentinel.glb](../UnityCliGeneratedAssets/Generations/Sentinel.glb) · [metadata](../UnityCliGeneratedAssets/Generations/Sentinel.glb.unityai.json) | 14,672 | 884 | 1/1 | 0 | 0% | [Sentinel](../Assets/Cryptbound/Resources/Models/Sentinel.fbx) |
| [Spire.glb](../UnityCliGeneratedAssets/Generations/Spire.glb) · [metadata](../UnityCliGeneratedAssets/Generations/Spire.glb.unityai.json) | 9,216 | 1,872 | 1/1 | 0 | 0% | [Spire](../Assets/Cryptbound/Resources/Models/Spire.fbx) |
| [Thorns.glb](../UnityCliGeneratedAssets/Generations/Thorns.glb) · [metadata](../UnityCliGeneratedAssets/Generations/Thorns.glb.unityai.json) | 21,238 | 1,893 | 1/1 | 0 | 0% | [Thorns](../Assets/Cryptbound/Resources/Models/Thorns.fbx) |
| [Warden.glb](../UnityCliGeneratedAssets/Generations/Warden.glb) · [metadata](../UnityCliGeneratedAssets/Generations/Warden.glb.unityai.json) | 44,857 | 436 | 1/1 | 0 | 5% | [Warden](../Assets/Cryptbound/Resources/Models/Warden.fbx) |
| [Wisp.glb](../UnityCliGeneratedAssets/Generations/Wisp.glb) · [metadata](../UnityCliGeneratedAssets/Generations/Wisp.glb.unityai.json) | 27,185 | 3,654 | 1/1 | 0 | 9% | [Wisp](../Assets/Cryptbound/Resources/Models/Wisp.fbx) |

### Illustrations and interface

The character and prop cutouts served as image-to-3D references. Five enemy illustrations also appear in the [Bestiary](../Assets/Cryptbound/Resources/Bestiary). The gold wordmark, emblem, standard and skill sheet are used directly in the interface or environment. All 25 cutouts contain transparency.

| Source and settings | Dimensions | Clear pixels | Use |
| --- | ---: | ---: | --- |
| [Archive.png](../UnityCliGeneratedAssets/Generations/Archive.png) · [metadata](../UnityCliGeneratedAssets/Generations/Archive.png.unityai.json) | 1024 × 1024 | 43.6% | Model reference |
| [Bones.png](../UnityCliGeneratedAssets/Generations/Bones.png) · [metadata](../UnityCliGeneratedAssets/Generations/Bones.png.unityai.json) | 1280 × 1280 | 61.5% | Model reference |
| [Brazier.png](../UnityCliGeneratedAssets/Generations/Brazier.png) · [metadata](../UnityCliGeneratedAssets/Generations/Brazier.png.unityai.json) | 1024 × 1024 | 76.4% | Model reference |
| [Cage.png](../UnityCliGeneratedAssets/Generations/Cage.png) · [metadata](../UnityCliGeneratedAssets/Generations/Cage.png.unityai.json) | 1024 × 1024 | 78.3% | Model reference |
| [Caldera.png](../UnityCliGeneratedAssets/Generations/Caldera.png) · [metadata](../UnityCliGeneratedAssets/Generations/Caldera.png.unityai.json) | 1024 × 1024 | 66.0% | Model reference |
| [Catacomb.png](../UnityCliGeneratedAssets/Generations/Catacomb.png) · [metadata](../UnityCliGeneratedAssets/Generations/Catacomb.png.unityai.json) | 1024 × 1024 | 39.0% | Model reference |
| [Coronation.png](../UnityCliGeneratedAssets/Generations/Coronation.png) · [metadata](../UnityCliGeneratedAssets/Generations/Coronation.png.unityai.json) | 1024 × 1024 | 66.9% | Model reference |
| [Door.png](../UnityCliGeneratedAssets/Generations/Door.png) · [metadata](../UnityCliGeneratedAssets/Generations/Door.png.unityai.json) | 1024 × 1024 | 31.0% | Model reference |
| [Emblem.png](../UnityCliGeneratedAssets/Generations/Emblem.png) · [metadata](../UnityCliGeneratedAssets/Generations/Emblem.png.unityai.json) | 1024 × 1024 | 11.9% | [Texture](../Assets/Cryptbound/Resources/Interface/Emblem.png) |
| [Frost.png](../UnityCliGeneratedAssets/Generations/Frost.png) · [metadata](../UnityCliGeneratedAssets/Generations/Frost.png.unityai.json) | 1024 × 1024 | 56.3% | Model reference |
| [Knight.png](../UnityCliGeneratedAssets/Generations/Knight.png) · [metadata](../UnityCliGeneratedAssets/Generations/Knight.png.unityai.json) | 1280 × 1280 | 63.3% | Model reference |
| [Logo.png](../UnityCliGeneratedAssets/Generations/Logo.png) · [metadata](../UnityCliGeneratedAssets/Generations/Logo.png.unityai.json) | 2064 × 688 | 66.4% | [Texture](../Assets/Cryptbound/Resources/Interface/Logo.png) |
| [Lord.png](../UnityCliGeneratedAssets/Generations/Lord.png) · [metadata](../UnityCliGeneratedAssets/Generations/Lord.png.unityai.json) | 1280 × 1280 | 67.4% | Model reference |
| [Masonry.png](../UnityCliGeneratedAssets/Generations/Masonry.png) · [metadata](../UnityCliGeneratedAssets/Generations/Masonry.png.unityai.json) | 1024 × 1024 | 53.8% | Model reference |
| [Ossuary.png](../UnityCliGeneratedAssets/Generations/Ossuary.png) · [metadata](../UnityCliGeneratedAssets/Generations/Ossuary.png.unityai.json) | 1024 × 1024 | 55.2% | Model reference |
| [Relics.png](../UnityCliGeneratedAssets/Generations/Relics.png) · [metadata](../UnityCliGeneratedAssets/Generations/Relics.png.unityai.json) | 1024 × 1024 | 37.7% | Model reference |
| [Revenant.png](../UnityCliGeneratedAssets/Generations/Revenant.png) · [metadata](../UnityCliGeneratedAssets/Generations/Revenant.png.unityai.json) | 1280 × 1280 | 56.6% | Model reference |
| [Sconce.png](../UnityCliGeneratedAssets/Generations/Sconce.png) · [metadata](../UnityCliGeneratedAssets/Generations/Sconce.png.unityai.json) | 1024 × 1024 | 72.7% | Model reference |
| [Sentinel.png](../UnityCliGeneratedAssets/Generations/Sentinel.png) · [metadata](../UnityCliGeneratedAssets/Generations/Sentinel.png.unityai.json) | 1024 × 1024 | 65.0% | Model reference |
| [Sigils.png](../UnityCliGeneratedAssets/Generations/Sigils.png) · [metadata](../UnityCliGeneratedAssets/Generations/Sigils.png.unityai.json) | 1600 × 1600 | 62.0% | [Texture](../Assets/Cryptbound/Resources/Interface/Sigils.png) |
| [Spire.png](../UnityCliGeneratedAssets/Generations/Spire.png) · [metadata](../UnityCliGeneratedAssets/Generations/Spire.png.unityai.json) | 1024 × 1024 | 80.2% | Model reference |
| [Standard.png](../UnityCliGeneratedAssets/Generations/Standard.png) · [metadata](../UnityCliGeneratedAssets/Generations/Standard.png.unityai.json) | 1024 × 1024 | 64.7% | [Texture](../Assets/Cryptbound/Resources/Interface/Standard.png) |
| [Thorns.png](../UnityCliGeneratedAssets/Generations/Thorns.png) · [metadata](../UnityCliGeneratedAssets/Generations/Thorns.png.unityai.json) | 1024 × 1024 | 60.2% | Model reference |
| [Warden.png](../UnityCliGeneratedAssets/Generations/Warden.png) · [metadata](../UnityCliGeneratedAssets/Generations/Warden.png.unityai.json) | 1280 × 1280 | 59.3% | Model reference |
| [Wisp.png](../UnityCliGeneratedAssets/Generations/Wisp.png) · [metadata](../UnityCliGeneratedAssets/Generations/Wisp.png.unityai.json) | 1280 × 1280 | 60.2% | Model reference |

### Stone surfaces

Four PATINA material sets provide the tileable walls, floor and trim. The shader reads base color, normal, height and smoothness. The unused metallic maps stay with the source files.

| Source and settings | Dimensions | In the game |
| --- | ---: | --- |
| [Floor-basecolor.png](../UnityCliGeneratedAssets/Generations/Floor-basecolor.png) · [metadata](../UnityCliGeneratedAssets/Generations/Floor-basecolor.png.unityai.json) | 1536 × 1536 | [Texture](../Assets/Cryptbound/Resources/Stone/Floor-basecolor.png) |
| [Floor-height.png](../UnityCliGeneratedAssets/Generations/Floor-height.png) · [metadata](../UnityCliGeneratedAssets/Generations/Floor-height.png.unityai.json) | 1536 × 1536 | [Texture](../Assets/Cryptbound/Resources/Stone/Floor-height.png) |
| [Floor-metallic.png](../UnityCliGeneratedAssets/Generations/Floor-metallic.png) · [metadata](../UnityCliGeneratedAssets/Generations/Floor-metallic.png.unityai.json) | 1536 × 1536 | Unused metallic channel |
| [Floor-normal.png](../UnityCliGeneratedAssets/Generations/Floor-normal.png) · [metadata](../UnityCliGeneratedAssets/Generations/Floor-normal.png.unityai.json) | 1536 × 1536 | [Texture](../Assets/Cryptbound/Resources/Stone/Floor-normal.png) |
| [Floor-smoothness.png](../UnityCliGeneratedAssets/Generations/Floor-smoothness.png) · [metadata](../UnityCliGeneratedAssets/Generations/Floor-smoothness.png.unityai.json) | 1536 × 1536 | [Texture](../Assets/Cryptbound/Resources/Stone/Floor-smoothness.png) |
| [Paving-basecolor.png](../UnityCliGeneratedAssets/Generations/Paving-basecolor.png) · [metadata](../UnityCliGeneratedAssets/Generations/Paving-basecolor.png.unityai.json) | 1536 × 1536 | [Texture](../Assets/Cryptbound/Resources/Stone/Paving-basecolor.png) |
| [Paving-height.png](../UnityCliGeneratedAssets/Generations/Paving-height.png) · [metadata](../UnityCliGeneratedAssets/Generations/Paving-height.png.unityai.json) | 1536 × 1536 | [Texture](../Assets/Cryptbound/Resources/Stone/Paving-height.png) |
| [Paving-metallic.png](../UnityCliGeneratedAssets/Generations/Paving-metallic.png) · [metadata](../UnityCliGeneratedAssets/Generations/Paving-metallic.png.unityai.json) | 1536 × 1536 | Unused metallic channel |
| [Paving-normal.png](../UnityCliGeneratedAssets/Generations/Paving-normal.png) · [metadata](../UnityCliGeneratedAssets/Generations/Paving-normal.png.unityai.json) | 1536 × 1536 | [Texture](../Assets/Cryptbound/Resources/Stone/Paving-normal.png) |
| [Paving-smoothness.png](../UnityCliGeneratedAssets/Generations/Paving-smoothness.png) · [metadata](../UnityCliGeneratedAssets/Generations/Paving-smoothness.png.unityai.json) | 1536 × 1536 | [Texture](../Assets/Cryptbound/Resources/Stone/Paving-smoothness.png) |
| [Rock-basecolor.png](../UnityCliGeneratedAssets/Generations/Rock-basecolor.png) · [metadata](../UnityCliGeneratedAssets/Generations/Rock-basecolor.png.unityai.json) | 1536 × 1536 | [Texture](../Assets/Cryptbound/Resources/Stone/Rock-basecolor.png) |
| [Rock-height.png](../UnityCliGeneratedAssets/Generations/Rock-height.png) · [metadata](../UnityCliGeneratedAssets/Generations/Rock-height.png.unityai.json) | 1536 × 1536 | [Texture](../Assets/Cryptbound/Resources/Stone/Rock-height.png) |
| [Rock-metallic.png](../UnityCliGeneratedAssets/Generations/Rock-metallic.png) · [metadata](../UnityCliGeneratedAssets/Generations/Rock-metallic.png.unityai.json) | 1536 × 1536 | Unused metallic channel |
| [Rock-normal.png](../UnityCliGeneratedAssets/Generations/Rock-normal.png) · [metadata](../UnityCliGeneratedAssets/Generations/Rock-normal.png.unityai.json) | 1536 × 1536 | [Texture](../Assets/Cryptbound/Resources/Stone/Rock-normal.png) |
| [Rock-smoothness.png](../UnityCliGeneratedAssets/Generations/Rock-smoothness.png) · [metadata](../UnityCliGeneratedAssets/Generations/Rock-smoothness.png.unityai.json) | 1536 × 1536 | [Texture](../Assets/Cryptbound/Resources/Stone/Rock-smoothness.png) |
| [Wall-basecolor.png](../UnityCliGeneratedAssets/Generations/Wall-basecolor.png) · [metadata](../UnityCliGeneratedAssets/Generations/Wall-basecolor.png.unityai.json) | 1536 × 1536 | [Texture](../Assets/Cryptbound/Resources/Stone/Wall-basecolor.png) |
| [Wall-height.png](../UnityCliGeneratedAssets/Generations/Wall-height.png) · [metadata](../UnityCliGeneratedAssets/Generations/Wall-height.png.unityai.json) | 1536 × 1536 | [Texture](../Assets/Cryptbound/Resources/Stone/Wall-height.png) |
| [Wall-metallic.png](../UnityCliGeneratedAssets/Generations/Wall-metallic.png) · [metadata](../UnityCliGeneratedAssets/Generations/Wall-metallic.png.unityai.json) | 1536 × 1536 | Unused metallic channel |
| [Wall-normal.png](../UnityCliGeneratedAssets/Generations/Wall-normal.png) · [metadata](../UnityCliGeneratedAssets/Generations/Wall-normal.png.unityai.json) | 1536 × 1536 | [Texture](../Assets/Cryptbound/Resources/Stone/Wall-normal.png) |
| [Wall-smoothness.png](../UnityCliGeneratedAssets/Generations/Wall-smoothness.png) · [metadata](../UnityCliGeneratedAssets/Generations/Wall-smoothness.png.unityai.json) | 1536 × 1536 | [Texture](../Assets/Cryptbound/Resources/Stone/Wall-smoothness.png) |

### Score and effects

Waveform, loudness and loop measurements showed no clipping, overs or container mismatches in the generated files. The music beds crossfade on scene changes and near their ends. Procession starts about half a second in. Effects use trimmed silence and individual gain adjustments. Air is a low-level ambience loop. The original has 41 ms of combined leading and trailing near-silence. The game uses a one-second equal-power crossfade across that boundary. Its new loop point lies on a continuous pair of samples.

The loudness column flags readings more than 2 LU from the median of the same group. Music and effects are measured separately. The ambience is excluded from one-shot comparisons. Bells and Crush have over half a second of trailing silence in the source.

| Source and settings | Seconds | Peak dBFS | LUFS | Clips / overs | Head / tail (s) | Game audio |
| --- | ---: | ---: | ---: | ---: | ---: | --- |
| [Ashes.mp3](../UnityCliGeneratedAssets/Generations/Ashes.mp3) · [metadata](../UnityCliGeneratedAssets/Generations/Ashes.mp3.unityai.json) | 140.04 | -0.4 | -11.1 | 0 / 0 | 0.007 / 0.662 | [Clip](../Assets/Cryptbound/Resources/Audio/Ashes.mp3) |
| [Lament.mp3](../UnityCliGeneratedAssets/Generations/Lament.mp3) · [metadata](../UnityCliGeneratedAssets/Generations/Lament.mp3.unityai.json) | 94.03 | -0.9 | -13.6 † | 0 / 0 | 0.023 / 0.266 | [Clip](../Assets/Cryptbound/Resources/Audio/Lament.mp3) |
| [Procession.mp3](../UnityCliGeneratedAssets/Generations/Procession.mp3) · [metadata](../UnityCliGeneratedAssets/Generations/Procession.mp3.unityai.json) | 136.03 | -0.4 | -11.4 | 0 / 0 | 0.564 / 0.499 | [Clip](../Assets/Cryptbound/Resources/Audio/Procession.mp3) |
| [Throne.mp3](../UnityCliGeneratedAssets/Generations/Throne.mp3) · [metadata](../UnityCliGeneratedAssets/Generations/Throne.mp3.unityai.json) | 96.02 | -0.5 | -11.4 | 0 / 0 | 0.011 / 0.508 | [Clip](../Assets/Cryptbound/Resources/Audio/Throne.mp3) |
| [Air.wav](../UnityCliGeneratedAssets/Generations/Air.wav) · [metadata](../UnityCliGeneratedAssets/Generations/Air.wav.unityai.json) | 25.03 | -22.2 | -36.7 | 0 / 0 | 0.015 / 0.026 | [Clip](../Assets/Cryptbound/Resources/Audio/Air.wav) |
| [Ascend.wav](../UnityCliGeneratedAssets/Generations/Ascend.wav) · [metadata](../UnityCliGeneratedAssets/Generations/Ascend.wav.unityai.json) | 2.59 | -6.5 | -16.4 † | 0 / 0 | 0.030 / 0.202 | [Clip](../Assets/Cryptbound/Resources/Audio/Ascend.wav) |
| [Bells.wav](../UnityCliGeneratedAssets/Generations/Bells.wav) · [metadata](../UnityCliGeneratedAssets/Generations/Bells.wav.unityai.json) | 5.04 | -5.1 | -15.8 † | 0 / 0 | 0.094 / 0.626 | [Clip](../Assets/Cryptbound/Resources/Audio/Bells.wav) |
| [Bolt.wav](../UnityCliGeneratedAssets/Generations/Bolt.wav) · [metadata](../UnityCliGeneratedAssets/Generations/Bolt.wav.unityai.json) | 0.84 | -10.8 | -28.8 † | 0 / 0 | 0.025 / 0.155 | [Clip](../Assets/Cryptbound/Resources/Audio/Bolt.wav) |
| [Break.wav](../UnityCliGeneratedAssets/Generations/Break.wav) · [metadata](../UnityCliGeneratedAssets/Generations/Break.wav.unityai.json) | 1.52 | -2.8 | -17.9 | 0 / 0 | 0.054 / 0.402 | [Clip](../Assets/Cryptbound/Resources/Audio/Break.wav) |
| [Cast.wav](../UnityCliGeneratedAssets/Generations/Cast.wav) · [metadata](../UnityCliGeneratedAssets/Generations/Cast.wav.unityai.json) | 1.28 | -2.9 | -16.9 † | 0 / 0 | 0.036 / 0.174 | [Clip](../Assets/Cryptbound/Resources/Audio/Cast.wav) |
| [Chime.wav](../UnityCliGeneratedAssets/Generations/Chime.wav) · [metadata](../UnityCliGeneratedAssets/Generations/Chime.wav.unityai.json) | 0.52 | -3.0 | -19.5 | 0 / 0 | 0.030 / 0.068 | [Clip](../Assets/Cryptbound/Resources/Audio/Chime.wav) |
| [Crush.wav](../UnityCliGeneratedAssets/Generations/Crush.wav) · [metadata](../UnityCliGeneratedAssets/Generations/Crush.wav.unityai.json) | 2.93 | -1.5 | -15.8 † | 0 / 0 | 0.056 / 0.507 | [Clip](../Assets/Cryptbound/Resources/Audio/Crush.wav) |
| [Execute.wav](../UnityCliGeneratedAssets/Generations/Execute.wav) · [metadata](../UnityCliGeneratedAssets/Generations/Execute.wav.unityai.json) | 1.80 | -0.9 | -14.2 † | 0 / 0 | 0.025 / 0.230 | [Clip](../Assets/Cryptbound/Resources/Audio/Execute.wav) |
| [Gate.wav](../UnityCliGeneratedAssets/Generations/Gate.wav) · [metadata](../UnityCliGeneratedAssets/Generations/Gate.wav.unityai.json) | 3.11 | -2.4 | -21.1 | 0 / 0 | 0.056 / 0.194 | [Clip](../Assets/Cryptbound/Resources/Audio/Gate.wav) |
| [Giant.wav](../UnityCliGeneratedAssets/Generations/Giant.wav) · [metadata](../UnityCliGeneratedAssets/Generations/Giant.wav.unityai.json) | 3.24 | -6.6 | -21.3 | 0 / 0 | 0.100 / 0.406 | [Clip](../Assets/Cryptbound/Resources/Audio/Giant.wav) |
| [Guard.wav](../UnityCliGeneratedAssets/Generations/Guard.wav) · [metadata](../UnityCliGeneratedAssets/Generations/Guard.wav.unityai.json) | 0.89 | -1.3 | -24.5 † | 0 / 0 | 0.029 / 0.154 | [Clip](../Assets/Cryptbound/Resources/Audio/Guard.wav) |
| [Hit.wav](../UnityCliGeneratedAssets/Generations/Hit.wav) · [metadata](../UnityCliGeneratedAssets/Generations/Hit.wav.unityai.json) | 0.63 | -4.2 | -19.4 | 0 / 0 | 0.026 / 0.067 | [Clip](../Assets/Cryptbound/Resources/Audio/Hit.wav) |
| [Hurt.wav](../UnityCliGeneratedAssets/Generations/Hurt.wav) · [metadata](../UnityCliGeneratedAssets/Generations/Hurt.wav.unityai.json) | 0.76 | -2.1 | -21.1 | 0 / 0 | 0.028 / 0.150 | [Clip](../Assets/Cryptbound/Resources/Audio/Hurt.wav) |
| [Riposte.wav](../UnityCliGeneratedAssets/Generations/Riposte.wav) · [metadata](../UnityCliGeneratedAssets/Generations/Riposte.wav.unityai.json) | 1.88 | -1.4 | -19.7 | 0 / 0 | 0.033 / 0.367 | [Clip](../Assets/Cryptbound/Resources/Audio/Riposte.wav) |
| [Slam.wav](../UnityCliGeneratedAssets/Generations/Slam.wav) · [metadata](../UnityCliGeneratedAssets/Generations/Slam.wav.unityai.json) | 1.80 | -10.9 | -24.9 † | 0 / 0 | 0.039 / 0.117 | [Clip](../Assets/Cryptbound/Resources/Audio/Slam.wav) |
| [Steel.wav](../UnityCliGeneratedAssets/Generations/Steel.wav) · [metadata](../UnityCliGeneratedAssets/Generations/Steel.wav.unityai.json) | 0.68 | -4.9 | -21.2 | 0 / 0 | 0.120 / 0.074 | [Clip](../Assets/Cryptbound/Resources/Audio/Steel.wav) |
| [Wind.wav](../UnityCliGeneratedAssets/Generations/Wind.wav) · [metadata](../UnityCliGeneratedAssets/Generations/Wind.wav.unityai.json) | 0.73 | -15.0 | -27.5 † | 0 / 0 | 0.108 / 0.013 | [Clip](../Assets/Cryptbound/Resources/Audio/Wind.wav) |

### Typefaces

The display face is [Cinzel](https://github.com/google/fonts/tree/main/ofl/cinzel). Body copy uses [Alegreya Sans](https://github.com/google/fonts/tree/main/ofl/alegreyasans). See [third-party licenses](ThirdPartyLicenses.md#fonts) for both copyright notices and license texts.

## Generation ledger

Every run used muse-team. All failures, blocks and unconfirmed charges were zero. Balance readings are out of 89,510. A dagger in this table means the service marked the balance as potentially lagging.

| Output or set | Jobs | Failed | Charged | Upper bound | Balance reading |
| --- | ---: | ---: | ---: | ---: | ---: |
| Knight.png | 1 | 0 | 12 | 68 | 5,470 † |
| Lord.png | 1 | 0 | 12 | 68 | 5,458 † |
| Bones.png | 1 | 0 | 12 | 68 | 5,458 † |
| Warden.png | 1 | 0 | 12 | 68 | 5,458 † |
| Riposte.wav | 1 | 0 | 2 | 8 | 5,422 † |
| Revenant.png | 1 | 0 | 12 | 68 | 5,422 † |
| Wisp.png | 1 | 0 | 12 | 68 | 5,422 † |
| Knight.glb | 1 | 0 | 203 | 243 | 5,193 |
| Floor maps | 5 | 0 | 80 | 113 | 5,161 |
| Procession.mp3 | 1 | 0 | 77 | 96 | 5,161 † |
| Lord.glb | 1 | 0 | 203 | 243 | 5,084 † |
| Warden.glb | 1 | 0 | 203 | 243 | 4,678 |
| Bones.glb | 1 | 0 | 203 | 243 | 4,475 |
| Steel.wav | 1 | 0 | 2 | 8 | 4,475 † |
| Relics.png | 1 | 0 | 12 | 68 | 4,475 † |
| Revenant.glb | 1 | 0 | 203 | 243 | 4,055 |
| Wisp.glb | 1 | 0 | 203 | 243 | 4,055 |
| Logo.png | 1 | 0 | 11 | 68 | 4,055 † |
| Sigils.png | 1 | 0 | 12 | 68 | 4,055 † |
| Wall maps | 5 | 0 | 80 | 113 | 4,032 † |
| Rock maps | 5 | 0 | 80 | 113 | 3,968 |
| Guard.wav | 1 | 0 | 2 | 8 | 3,968 † |
| Hit.wav | 1 | 0 | 2 | 8 | 3,968 † |
| Wind.wav | 1 | 0 | 2 | 8 | 3,968 † |
| Hurt.wav | 1 | 0 | 2 | 8 | 3,968 † |
| Bolt.wav | 1 | 0 | 2 | 8 | 3,960 |
| Cast.wav | 1 | 0 | 2 | 8 | 3,960 |
| Slam.wav | 1 | 0 | 2 | 8 | 3,960 |
| Break.wav | 1 | 0 | 2 | 8 | 3,952 |
| Ascend.wav | 1 | 0 | 3 | 8 | 3,952 † |
| Execute.wav | 1 | 0 | 2 | 8 | 3,952 † |
| Chime.wav | 1 | 0 | 2 | 8 | 3,952 † |
| Giant.wav | 1 | 0 | 3 | 8 | 3,952 † |
| Gate.wav | 1 | 0 | 3 | 8 | 3,942 † |
| Crush.wav | 1 | 0 | 3 | 8 | 3,942 † |
| Bells.wav | 1 | 0 | 3 | 8 | 3,942 † |
| Air.wav | 1 | 0 | 10 | 16 | 3,942 † |
| Lament.mp3 | 1 | 0 | 52 | 66 | 3,923 † |
| Throne.mp3 | 1 | 0 | 52 | 66 | 3,923 † |
| Ashes.mp3 | 1 | 0 | 77 | 96 | 3,923 † |
| Spire.png | 1 | 0 | 12 | 68 | 3,742 † |
| Brazier.png | 1 | 0 | 12 | 68 | 3,742 † |
| Standard.png | 1 | 0 | 12 | 68 | 3,742 † |
| Masonry.png | 1 | 0 | 12 | 68 | 3,742 † |
| Door.png | 1 | 0 | 12 | 68 | 3,694 |
| Sentinel.png | 1 | 0 | 12 | 68 | 3,694 |
| Ossuary.png | 1 | 0 | 12 | 68 | 3,694 |
| Relics.glb | 1 | 0 | 203 | 243 | 3,455 |
| Brazier.glb | 1 | 0 | 203 | 243 | 3,049 |
| Sentinel.glb | 1 | 0 | 203 | 243 | 3,049 |
| Door.glb | 1 | 0 | 203 | 243 | 3,049 |
| Ossuary.glb | 1 | 0 | 203 | 243 | 3,049 |
| Spire.glb | 1 | 0 | 203 | 243 | 2,643 † |
| Masonry.glb | 1 | 0 | 203 | 243 | 2,643 † |
| Sconce.png | 1 | 0 | 12 | 68 | 2,237 † |
| Archive.png | 1 | 0 | 12 | 68 | 2,237 † |
| Catacomb.png | 1 | 0 | 12 | 68 | 2,237 † |
| Thorns.png | 1 | 0 | 12 | 68 | 2,237 † |
| Cage.png | 1 | 0 | 12 | 68 | 2,189 † |
| Caldera.png | 1 | 0 | 12 | 68 | 2,189 † |
| Frost.png | 1 | 0 | 12 | 68 | 2,189 |
| Coronation.png | 1 | 0 | 12 | 68 | 2,189 † |
| Emblem.png | 1 | 0 | 12 | 68 | 2,141 † |
| Paving maps | 5 | 0 | 80 | 113 | 2,097 † |
| Sconce.glb | 1 | 0 | 203 | 243 | 2,097 † |
| Archive.glb | 1 | 0 | 203 | 243 | 2,097 † |
| Catacomb.glb | 1 | 0 | 203 | 243 | 2,097 † |
| Thorns.glb | 1 | 0 | 203 | 243 | 2,097 † |
| Cage.glb | 1 | 0 | 203 | 243 | 1,285 † |
| Caldera.glb | 1 | 0 | 203 | 243 | 473 |
| Frost.glb | 1 | 0 | 203 | 243 | 473 |
| Coronation.glb | 1 | 0 | 203 | 243 | 473 |
