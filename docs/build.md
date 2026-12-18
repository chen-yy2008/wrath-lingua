# 构建 WrathLingua

面向 Windows 版 2.7.0x 和对应游戏资源。开发环境需要 Python 3.9+、系统 .NET Framework 4.x 编译器和已配置 UMM 0.34.0 的游戏安装。无需 Visual Studio。玩家可直接安装发行包。

在仓库根目录执行下列命令。第一行只在首次准备词库时需要联网，后续构建会读取本机缓存。最后一行可以省略游戏路径，由脚本读取 Steam 注册表。

```powershell
py -3 tools/fetch_dictionary.py
py -3 -m unittest discover -s tests -v
py -3 tools/build.py "<游戏根目录>"
py -3 tools/verify_release.py
```

词库准备好后也可以双击 build.cmd。工具不会自动安装、启动游戏、创建提交或上传文件。

- 构建过程检查程序集和版本指纹，扫描蓝图、两份语言映射、语音映射、英文事件及媒体目录，生成两个位图，分别表示合格文本和已验证语音。位图的顺序由语言文件的键按序数排序确定，仅对指纹一致的安装有效。
- 编译时引用游戏和 UMM 自带的库。运行时从本机读取语言文件并核验哈希，只在内存建立索引。若支持新版本，先复核显示方法签名、数据结构及媒体索引，更新指纹并重新实测。
- `build/report.json` 是筛选统计，`build/checksums.json` 记录源文件和安装包内各文件指纹。仅发布 `build/release/WrathLingua-v1.0.0.zip` 及其校验文件。不要发布整个 build 目录。
- 自动测试包含合成数据和模拟的游戏接口。实机验收用存档副本，覆盖静音行、配音行、分支选项、设置面板、滚动、学习开关、重播和查词。
- ECDICT 来自固定提交 [39cfb96](https://github.com/skywind3000/ECDICT/tree/39cfb9672c0906b63569e0453c2e6abfb9ab182a)。构建脚本校验数据和许可 SHA-256，发行包保留原许可。不要把游戏资源放进仓库。
