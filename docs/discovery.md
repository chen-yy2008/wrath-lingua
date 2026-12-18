# 调查记录

## 已验证的本机环境

- Steam 1184370，Build 20212986，Version.info 版本 2.7.0x。Steam 清单列出 7 个 DLC 应用 ID，未逐一验证游戏内授权。
- UMM 0.34.0.0，已有 PerformanceImprove 0.10.0、WotRUpscaler 0.9.2。
- StreamingAssets/Localization 内 zhCN.json、enGB.json、Sound.json 均为 UTF-8 JSON，strings 是映射。前两份各有 110401 个键，语音索引有 7815 个键，均有中英文对应。索引也包含 Banter 等非目标内容，不能直接全量覆盖。
- 游戏目录自带 blueprints.zip，共 252498 个条目。已看到 BlueprintCue 的 Text.m_Key。待交叉核查对白类型与语音事件。

## 选型依据

- 逐条检查 BlueprintCue.Text.m_Key，发现 6191 个带 Sound 映射的对白键。索引混有 StopDialog、队友闲聊和无文件引用的事件。要求事件在 SoundbanksInfo.xml 中引用英文对白文件，并在本机 VO 包目录表中找到对应的有效文件区间。只读目录表，不提取或播放音频。
- 对本机 Assembly-CSharp.dll 用 UMM 自带 dnlib 只读检查。LocalizedString.PlayCueVoiceOver 使用 SoundPack.GetText(key, false)。DialogVM.HandleOnCueShow 先创建 CueVM，再尝试播放语音，故以配音资源存在为准，不依赖音量和实际播放状态。
- DialogCueView.BindViewImplementation 读取 CueVM.CueText。CueVM.GetCueText 在几个分支中重新读取 CurrentCue.DisplayText，其他分支使用 m_Text。决定只在该方法返回后附加英文，保留原有说话人、检定、提示和中文处理。不会替换全局语言包、改动语音或写入蓝图。
- [Kingmaker Dual Language Subtitles](https://www.nexusmods.com/pathfinderwrathoftherighteous/mods/1003) 页面未确认满足本作仅配音对白的要求，未使用其文件。全局语言覆盖不能保证同一键在其他界面保持原样。本机已安装 UMM 和 Harmony 2.3.6，采用独立模组。

## 1.0.0 的筛选与显示

扫描 BlueprintCue 与 BlueprintAnswer 的直接文本键，并检查已识别的模板。按通过检查的语言版本键序生成资格与配音两个位图，避免在插件内携带台词和语音事件名称。运行时核验程序集、版本、中文、英文和语音映射文件，配对一次，仅读取当前展示需要的键。

DialogAnswerView.SetAnswer 先执行游戏原逻辑。后置处理只改动 AnswerText 内的对应正文，保留编号、颜色、技能检定和确认事件。正文、选项、队友闲聊、气泡和过场各有独立的显示条件。在 UMM 设置面板关闭后，对当前可见行按配置重新排版，保留原文以供关闭时恢复。

## 0.1.0 历史筛选

| 条件 | 数量 |
| --- | ---: |
| BlueprintCue 的非共享直接键 | 38183 |
| 没有语音映射 | 31992 |
| 有映射 | 6191 |
| 无法证实为英文对白音频，含停止事件 | 37 |
| 人名变量不一致，保留中文 | 1 |
| 进入本机索引 | 6153 |

6153 个键对应 6134 个不同事件，不能按事件名去重。2787 个英文值含模板。只接受已识别的配对标记、性别、姓名及种族模板，由游戏原有的 TextTemplateEngine 展开。未解析成功的花括号触发回退。若目标键在运行时被其他模组改动，检查中文原始值哈希和语音名称后放弃追加。

本地缓存只含事件名、中文哈希和英文，另以文本键作为索引。启动时校验程序集、版本文件、语言资源与缓存。未检查每帧的音频播放状态，不读取音量，不解码音频。游戏内其他种类的字幕或共享键需要另外核实。

## v0.2.0 新增场景和学习功能

- 按同一 Key 交叉核对 18 个包的媒体目录、事件表、Sound 和两种语言，收录 7766 个键。6154 个为直接对白，1612 个为其他语音键。原 38 个遗漏中仅补入中英文称呼不同的一项，另有 11 个停止指令、26 个无法验证。额外扫描 Narrative 包找到三个过场键。
- BarkBanterPlayer.Entry.Play 调用 UIAccess.Bark，CommandBark 可进入 Bark 或 BarkSubtitle。以实际播放对象关联文本键并只改动呈现控件。固定时长分支不向控件传递播放状态，使用当前 UI 调用中的成功播放记录，在方法退出时清除，避免误配下一句。
- F7 更新 DialogVM 管理的当前语音，保持切换下一句时原生停止逻辑。自动推进的气泡和过场不拦截语音控制。词卡使用 TMP 字符命中位置和系统字体，在原文本区域上方显示，无需翻译服务。
- 词库来自 https://github.com/skywind3000/ECDICT ，固定版本 39cfb9672c0906b63569e0453c2e6abfb9ab182a。构建核验 CSV 与 MIT 许可，按本机对白提取的 11901 种英文拼写保留 11469 个词条。覆盖统计以英文字母序列计，包含模板片段和专名，不代表语义准确率。许可原文随本地安装包保留。
