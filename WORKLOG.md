# 开发记录

## 2026-12-18 13:03　M0 调查开始

- 目标缩小为有配音的剧情对白。原任务书留在本地，未修改。
- 检查 git status、Steam 清单、Version.info、Unity Mod Manager 日志、语言目录及 blueprints.zip。确认本机已有 UMM 和两款模组。
- 新建 README、工作记录、调查记录及采用允许列表的 .gitignore，默认排除本地资源、构建产物、个人配置和存档。
- 接下来核实语音事件与对白的交集及游戏的实际取词流程。

## 2026-12-18 13:06　M0 选型完成

- 通过 Python 标准库检查蓝图、语音事件 XML 和 PCK 索引，通过 dnlib 核对 CueVM、LocalizedString 和 DialogVM。依据见 docs/discovery.md。
- 已获允许，离线验证通过后可在游戏关闭时安装独立 UMM 模组。下一步为 Python 生成本机对白索引，C# 只处理 CueVM.GetCueText。

## 2026-12-18 13:08　M1 初次构建

- tools/catalog.py 读取本地资源，首次扫描 38183 个直接对白键。6191 个带语音映射，37 个没有有效媒体证据，6131 个通过初筛。
- 检查被拒绝的模板，22 个使用 {mf||} 或 {mf||ine}。核实 MaleFemaleTemplate.Generate 按性别返回相应字符串，放行合法空分支。另有一处两种语言的人名变量不一致，仍保留中文。
- 已生成本地测试缓存。下一步编译 UMM 插件并用合成数据验证异常回退。

## 2026-12-18 13:10　M1 测试通过，M2 开始

- 复扫得 6153 条，含序章 170 条。src/Dialogue.cs、Main.cs、Info.json 实现显示、语言检查、加载校验及 UMM 开关。csc 首次缺少 Owlcat.Runtime.Validation 引用，补齐后成功。
- python -m unittest discover -s tests -v 通过 7 组。tests/Smoke.cs 使用真实 Harmony 和 Newtonsoft.Json，在合成游戏接口上运行同一份插件源码，验证加载、配音筛选、格式化、开关、损坏校验与模组冲突回退。未启动游戏。
- 下一步固化一键构建流程，校验两次构建索引及游戏文件哈希，安装至独立目录。

## 2026-12-18 13:12　M2 安装与复核

- 新增 build.cmd、tools/build.py，修正旧版 csc 要求编译选项在前、源文件使用 Windows 路径的问题。运行 Python tools/build.py 通过，索引哈希与前一次一致。
- 游戏关闭且目标目录不存在时新建 Mods/WrathLingua。只安装 Info.json、WrathLingua.dll 和 Voices.json。原文件不变。未更改 UMM 配置、其他模组或存档。
- 使用安装目录再次运行 Smoke.exe 通过。独立逐键复核 6153 条数据、压缩包字节、入口和 12 个游戏成员引用。结果及待验收项见 docs/test-report.md。更新 README、CHANGELOG 和调查记录。
- 当前完成本地开发、离线验证和安装。尚未启动游戏。下一次在本机运行游戏后先检查 UMM 日志中的 WrathLingua 状态，再按测试报告核实界面和性能。未发布或推送。
