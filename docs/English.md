# WrathLingua 1.0

Read the official English lines alongside Simplified Chinese in Pathfinder: Wrath of the Righteous. The mod uses your game files locally. No Python, cloud translation or separate language pack is needed to play.

**Supported build** — Windows Steam 2.7.0x, tested with build 20212986, Unity Mod Manager 0.34.0, mouse and keyboard. The game UI must be **Simplified Chinese**. Other builds or modified localization files can fail the compatibility checks.

1. Close the game and configure [Unity Mod Manager](https://www.nexusmods.com/site/mods/21) for Wrath.
2. [Download the installable ZIP](https://github.com/chen-yy2008/wrath-lingua/releases/download/v1.0.0/WrathLingua-v1.0.0.zip). Extract the WrathLingua folder into the game's Mods folder. Check for `Mods/WrathLingua/Info.json`.
3. Press **Ctrl+F10**, open the sliders beside WrathLingua, then choose **English** in the top right. Save and close the panel.

Choose Original, Voiced only (default) or All dialogue. Player answers are independent and off by default. Toggle banter, bubbles and subtitles separately. Chinese and English have independent font sizes and can appear in either order.

- **Ctrl+F6** toggles study mode. Hold **Alt** to reveal Chinese.
- **F7** replays the current voiced line in a dialogue window.
- Hover over an English word to see offline Chinese definitions from [ECDICT](https://github.com/skywind3000/ECDICT). Its MIT license is included.

Unmatched or unsafe lines retain the original text. No hardcoded video subtitles, combat log or item descriptions. Some long choices require scrolling. A camera shutdown exception was logged on the test PC even though the 1.0 game process exited with code 0. Earlier access violations on exit also occurred before installation.

Disable in UMM or move the folder out of Mods while the game is closed. The mod does not replace game files. When upgrading, remove the previous folder first. [Report issues](https://github.com/chen-yy2008/wrath-lingua/issues) with the build and redacted log excerpts. Do not include saves or localization files.
