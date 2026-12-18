# WrathLingua

为《开拓者：正义之怒》中文界面的有配音剧情对白追加官方英文，中文在上，英文在下。无配音对白、玩家选项、菜单和战斗文字保持原样。范围以 2026-12-18 的用户要求为准。

## 使用

本机版 v0.1.0 已完成序章实机抽测。进入游戏后选择简体中文，在 Unity Mod Manager（默认 Ctrl + F10）中确认 WrathLingua 已启用。进入有配音的剧情对话，例如序章初遇席拉和安妮维娅。当前句的中文下方会追加字号为原文 88% 的英文。切换开关后从下一次刷新对白起生效。

只处理常规对话窗口。以游戏自带的配音资源为判断依据，静音或跳过播放不会改变筛选结果。未覆盖头顶气泡、队友环境闲聊、独立过场字幕、对话历史或战斗日志。对白中的旁白和动态称谓随整条文本处理。

本机 2.7.0x 的索引包含 6153 个对白键，含序章 170 个。实测 2560×1440 下，长对白和多个选项可能超出一屏。把鼠标移到对话框内，向下滚动即可阅读末行和其余选项。验证范围及限制见 [测试报告](docs/test-report.md)。

本机曾在退出游戏时发生访问冲突，安装前也有同类记录，原因尚未确定。测试结束后已确认原存档未变。

## 安装和停用

- 已安装的机器无需重复复制。手动安装时先退出游戏，将本机生成的 build/WrathLingua 文件夹复制到游戏的 Mods 下。目录内应直接包含 Info.json、WrathLingua.dll 和 Voices.json。也可以将 build/WrathLingua-local.zip 解压到 Mods。
- 临时停用可在 UMM 关闭 WrathLingua。彻底卸载时退出游戏，把 Mods/WrathLingua 整个文件夹移出 Mods。无需修改语言包、存档或其他模组。
- 游戏更新或文件校验失败时，本模组会拒绝加载。若未见英文，先查看 Wrath_Data/Managed/UnityModManager/Log.txt 内 WrathLingua 记录。Ready 表示索引已加载，Disabled 表示校验或初始化失败。不要绕过版本校验。

## 从源代码构建

当前针对 Windows Steam 2.7.0x、UMM 0.34.0、Harmony 2.3.6。需要 Python 3.9+、系统 .NET Framework 4.x 编译器，以及本机完整的游戏资源。无需 Visual Studio。构建只向项目目录写入文件。

双击 build.cmd 可自动定位 Steam 安装，运行测试、生成索引、编译并打包。也可在项目根目录执行以下命令，最后一行的游戏目录参数可省略。

```powershell
py -3 -m unittest discover -s tests -v
py -3 tools/build.py "<游戏根目录>"
```

build/report.json 记录筛选统计，build/checksums.json 记录校验值。生成的 Voices.json 和本地压缩包含游戏英文文本，仅供本机使用，请勿上传。新版本须先复核游戏程序集、语音资源与 UI 调用链。

参见 [技术调查](docs/discovery.md)、[工作记录](WORKLOG.md) 和 [版本变更](CHANGELOG.md)。
