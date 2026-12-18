# WrathLingua

为《开拓者：正义之怒》中文界面的有配音剧情对白追加官方英文，中文在上，英文在下。无配音对白、玩家选项、菜单和战斗文字保持原样。范围以 2026-12-18 的用户要求为准。

## 使用

本机已安装 v0.2.0。进入游戏后选择简体中文，在 Unity Mod Manager（默认 Ctrl + F10）中确认 WrathLingua 已启用。默认在中文下方追加字号为原文 88% 的英文。学习模式、重播、悬停释义可在 UMM 的模组设置中调整。

| 操作 | 功能 |
| --- | --- |
| Ctrl + F6 | 切换默认双语和英文优先模式，自动记住选择 |
| 按住左或右 Alt | 英文优先模式中临时显示双语，松开回到英文 |
| F7 | 重播当前剧情对话框中有配音的一句，不推进剧情。自动消失的气泡和过场不接管播放 |
| 鼠标停在英文单词上约 0.25 秒 | 显示本地词典释义及可用的音标，移开即隐藏 |

本机 2.7.0x 的索引包含 7766 个键，其中剧情对白 6154 个，其他语音映射 1612 个，后者含 1258 个队友闲聊键。支持使用游戏本地化接口的有声气泡及过场字幕。直接嵌入视频的字幕、无法关联语音的文本、对话历史、战斗日志不在范围内。索引数量不代表实际触发次数。

实测 2560×1440 下，长对白和多个选项可能超出一屏。把鼠标移到对话框内，向下滚动即可阅读末行和其余选项。查词使用 [ECDICT](https://github.com/skywind3000/ECDICT) 的本地子集，按拼写匹配，未收录的专有名词可能没有提示，释义未按剧情消歧。游戏内无需联网。详见 [测试报告](docs/test-report.md)。

本机曾在退出游戏时发生访问冲突，安装前也有同类记录，原因尚未确定。测试结束后已确认原存档未变。

## 安装和停用

- 已安装的机器无需重复复制。手动安装时先退出游戏，将本机生成的 build/WrathLingua 文件夹复制到游戏的 Mods 下。目录内应直接包含 Info.json、WrathLingua.dll、Voices.json、Words.json、ECDICT-LICENSE.txt。也可以将 build/WrathLingua-local.zip 解压到 Mods。
- 临时停用可在 UMM 关闭 WrathLingua。彻底卸载时退出游戏，把 Mods/WrathLingua 整个文件夹移出 Mods。无需修改语言包、存档或其他模组。
- 游戏更新或文件校验失败时，本模组会拒绝加载。若未见英文，先查看 Wrath_Data/Managed/UnityModManager/Log.txt 内 WrathLingua 记录。Ready 表示索引已加载，Disabled 表示校验或初始化失败。不要绕过版本校验。

## 从源代码构建

当前针对 Windows Steam 2.7.0x、UMM 0.34.0、Harmony 2.3.6。需要 Python 3.9+、系统 .NET Framework 4.x 编译器，以及本机完整的游戏资源。无需 Visual Studio。构建只向项目目录写入文件。

本机已备齐数据，双击 build.cmd 即可离线构建。新检出的项目首次构建前需运行第一行下载固定版本的词典和许可，脚本核对 SHA-256。最后一行的游戏目录参数可省略。

```powershell
py -3 tools/fetch_dictionary.py
py -3 -m unittest discover -s tests -v
py -3 tools/build.py "<游戏根目录>"
```

build/report.json 记录筛选统计，build/checksums.json 记录校验值。生成的 Voices.json 和本地压缩包含游戏英文文本，仅供本机使用，请勿上传。新版本须先复核游戏程序集、语音资源与 UI 调用链。

参见 [技术调查](docs/discovery.md)、[工作记录](WORKLOG.md) 和 [版本变更](CHANGELOG.md)。
