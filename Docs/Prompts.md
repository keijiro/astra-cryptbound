# Cryptbound prompts

## 1. Game brief

### Japanese original

ダンジョンクロール型ローグライトゲームを作成してください。題名は "Cryptbound" とします。

コンセプトアートを concept1.png, concept2.png に用意しました。ゲームデザインやアートアセット生成の参考にしてください。

このゲームは基本的に一本道で進行します。一本道で敵の出てくる方向も決まっているため、操作が簡単で済む、というものを狙っています。

操作はカーソルキーで前後左右に平行移動し、X で攻撃、Z で防御します。攻撃や防御の方向は自動的に補正されます。

防御にはスタミナを消費するため、防御しっぱなしでずっと耐えるということはできません。あくまでも一時的に耐え凌ぐために使用できるものとなっています。

防御はパリィとしての機能もあります。敵は攻撃する際に分かりやすい予備動作があり、攻撃の瞬間に合わせて防御ボタンを押すことでパリィが成立します。パリィが成立すると、カメラが専用の演出カメラになり、攻撃ボタンを押すように促す表示が現れます。ここで攻撃ボタンを押すとカウンター攻撃成立となり、大ダメージを与え、スタミナを回復できます。この一連のシーケンスはシネマティックで派手な演出にして盛り上がるようにしてください。

経験値を貯めることによりレベルアップができます。基本的な性能が向上するほか、スキルを選択して習得することができます。ここでは、例えば移動速度が向上したり、コンボ攻撃ができるようになったり、というようなものです。

ダンジョンは一本道ですが、区切りの感覚を与えるために、一定の間隔で階層が切り替わります。各階層の最後にはガーディアン（ゴーレム）がいて、通常よりも熾烈な攻撃を仕掛けてきます。これを倒すことで階層クリアとなり、次の階層がまた始まります。このガーディアン登場から打倒、階層クリア、次階層突入、の流れには適切な演出を付けて雰囲気を盛り上げるようにしてください。

コンセプトアートにあるプレイヤ、スケルトン、ゴーレムのキャラクターのデザインは、「上半身のみ、両手パーツは胴体から分離」というルールを適用しています。これはボーンアニメーションを使わずに各パーツの位置・回転だけで動きを表現できるようにするための工夫です。動きをつける際にはこれを活用してください。

スケルトンとゴーレムは直接攻撃を想定していますが、ゴーストは魔法による遠隔攻撃を想定しています。そのため、ゴーストは上記のようなパーツ分けを行っていません。

ゲーム内のテキストはすべて英語にしてください。

ゲームの内容は、約20分ぐらい遊べるものを目指しています。スキルの種類の数や、戦闘のバリエーションの作り方、ゲーム進行などについて、大体その程度のボリューム感を作り出せるようにしてください。20分以降は、際限無く難易度が増していって、どこかでプレイヤーは倒される、という想定にしてください。

3Dグラフィックスを駆使した内容にして下さい。画面のオブジェクト密度やエフェクトの派手さも凝ったものにして、いわゆる AAA レベルの品質を目指して下さい。ライティングやポストプロセッシングも駆使して出来る限り高品質なルックを構築して下さい。

ここで目指しているのは簡易的なプロトタイプではなく、あくまでも完成品です。完成品としてのゲーム体験と優れた品質を達成できるまで作業を繰り返して下さい。

なお、ゲームに必要なアセットの生成に unity-ai スキルをできるだけ活用してください。課金先としては keijiro を使用してください。ポイントには上限を設けません。必要な分を消費してください。また、生成にあたってユーザーに確認を求める必要はありません。生成や配置を全自動で進めてください。

### English translation

Please create a dungeon-crawling roguelite called "Cryptbound".

I've prepared concept art in concept1.png and concept2.png. Please use it as a reference for the game design and for generating art assets.

The game follows a single path. The idea is to keep the controls simple by giving the player just one route and having enemies approach from a predictable direction.

Use the arrow keys to move forward, backward, left and right, X to attack and Z to guard. Automatically adjust the direction of attacks and blocks.

Guarding consumes stamina, so the player can't hold down the guard button indefinitely. It's a way to weather an attack for a short time.

Guarding also doubles as a parry. Give enemies a clear windup before each attack. Pressing the guard button just as the attack lands should trigger a parry. On a successful parry, cut to a dedicated cinematic camera and display a prompt to press the attack button. Pressing it at that moment should deliver a counterattack that deals heavy damage and restores stamina. Make the whole sequence feel spectacular and cinematic.

Players can level up by earning experience points. In addition to improving their base stats, they can choose skills to learn, such as faster movement or the ability to chain attacks into combos.

Although the dungeon follows a single path, divide it into floors at regular intervals to give the player a sense of progress. At the end of each floor, a guardian (a golem) attacks much more fiercely than ordinary enemies. Defeating it clears the floor and takes the player to the next one. Build excitement through the staging of the guardian's entrance, its defeat, the floor clear and the transition to the next floor.

The player, skeleton and golem designs in the concept art all follow the same rule. They have only an upper body, with both hands separate from the torso. This lets you animate them simply by moving and rotating each part, without skeletal animation. Please take advantage of this when animating them.

Skeletons and golems are designed for melee attacks, while ghosts cast spells from a distance. That's why the ghosts aren't split into parts like the other characters.

Use English for all in-game text.

I'm aiming for about 20 minutes of gameplay. Plan the number of skills, the variety of encounters and the pace of progression to give the player roughly that much content. After 20 minutes, the difficulty should keep rising without limit until the player eventually falls.

Make full use of 3D graphics. Aim for AAA quality, with densely populated scenes and spectacular effects. Use lighting and post-processing to achieve the highest visual quality you can.

The goal is a finished game. Keep iterating beyond the prototype stage until the game delivers a complete, high-quality experience.

Make as much use as possible of the unity-ai skill to generate the assets the game needs. Bill the usage to keijiro. There's no spending cap on points, so use as many as you need. You don't need to ask me for confirmation before generating assets. Automate both generation and placement.

## 2. Wrapping up

### Japanese original

かなり形になってきたと思うので、この辺りで一旦完成として下さい（途中の作業があったら片付けたうえで）

### English translation

I think the game has really taken shape, so let's call it finished for now. Please wrap up any work in progress first.
