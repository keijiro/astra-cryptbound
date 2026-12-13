# Third-party licenses

## Fonts

Cryptbound uses two fonts under the SIL Open Font License 1.1. Each license file includes the copyright notice for that font.

| Font | Copyright | License |
| --- | --- | --- |
| [Cinzel](https://github.com/google/fonts/tree/main/ofl/cinzel) · Headings | © 2020 The Cinzel Project Authors | [Cinzel-OFL.txt](Licenses/Cinzel-OFL.txt) |
| [Alegreya Sans](https://github.com/google/fonts/tree/main/ofl/alegreyasans) · Body text | © 2013 The Alegreya Sans Project Authors | [AlegreyaSans-OFL.txt](Licenses/AlegreyaSans-OFL.txt) |

When distributing the game, include the [Licenses](Licenses/) folder alongside the player in the same archive. Unity does not copy files from `Docs` into the build.

## Unity packages

The [package manifest](../Packages/manifest.json) lists direct dependencies. The [lock file](../Packages/packages-lock.json) records resolved versions and transitive dependencies.

| Package | License or terms |
| --- | --- |
| Input System and Universal Render Pipeline | [Unity Companion License](https://unity.com/legal/licenses/unity-companion-license) |
| Unity Pipeline | [Unity Terms of Service](https://unity.com/legal/terms-of-service) |
| Klutter Tools (Editor) | [The Unlicense](https://github.com/keijiro/KlutterTools/blob/62e7014667eb3ad15c8e68a744528e419ceee5d5/LICENSE) |

For additional component notices, see `Third Party Notices.md` in the installed packages, including Universal Render Pipeline and Unity Pipeline. Unity restores these under `Library/PackageCache/` when the project opens.
