<p align="center">
  <img src="src/ShareX.Roll/Assets/SnapFlow.svg" alt="SnapFlow 软件图标" width="112" height="112">
</p>

<h1 align="center">SnapFlow</h1>

<p align="center">不求面面俱到，只求滚动截图简单好用。</p>

<p align="center">
  <a href="https://github.com/shrnbshr/SnapFlow/stargazers"><img src="https://img.shields.io/github/stars/shrnbshr/SnapFlow?style=social&amp;logo=github&amp;label=Stars" alt="GitHub Star 数量"></a>
  <a href="https://github.com/shrnbshr/SnapFlow/releases/latest"><img src="https://img.shields.io/github/v/release/shrnbshr/SnapFlow?style=plastic&amp;label=release&amp;color=blue" alt="最新 Release 版本"></a>
  <a href="https://github.com/shrnbshr/SnapFlow/search?l=c%23"><img src="https://img.shields.io/github/languages/top/shrnbshr/SnapFlow?style=plastic&amp;color=blue" alt="主要编程语言与占比"></a>
</p>

<p align="center">
  <a href="https://github.com/shrnbshr/SnapFlow/releases/latest">下载最新版</a> ·
  <a href="https://github.com/shrnbshr/SnapFlow/releases">历史版本与更新记录</a> ·
  <a href="https://github.com/shrnbshr/SnapFlow/issues">反馈问题</a>
</p>

SnapFlow 是一款专注于滚动截图的 Windows 工具。框选网页正文或应用里的列表，SnapFlow 就会自动向下滚动，对齐相邻画面的重叠部分，拼成一张长图。

比如这篇步道指南，第一屏只放得下标题、导语和一张湖边的照片。想把路线和出发提醒也发给朋友，只要框选一次正文，浏览器的地址栏和侧栏都可以留在框外。

<p align="center">
  <img src="docs/screenshots/scroll-capture.gif" width="832" alt="滚动截图演示：左侧框选步道指南并自动下滚，右侧逐段拼成长图，最后回到 SnapFlow 预览">
</p>

动图左边演示框选和自动滚动，右边展示每一屏怎样拼成[完整长图](docs/screenshots/trail-guide.png)。截完后，在 [SnapFlow 窗口](docs/screenshots/fit-width.png)里放大看清路线，点一下 **复制**，就能把整张长图按原始分辨率粘贴到聊天框。

只想分享其中一段？设置滚动截图快捷键后，按一次开始选区，截到需要的位置再按一次就能提前结束。多截了几行，也可以在预览里打开编辑器，裁掉多余内容再复制。

截图和拼接都在本机完成。除了滚动截图，SnapFlow 也支持区域、窗口和全屏截图。

## 下载与运行

通过下方链接下载最新版本，更新内容见 [发行说明](https://github.com/shrnbshr/SnapFlow/releases/latest)。

- [Windows x64 安装版（推荐）](https://github.com/shrnbshr/SnapFlow/releases/latest/download/SnapFlow-setup-x64.exe)
- [Windows x64 便携版](https://github.com/shrnbshr/SnapFlow/releases/latest/download/SnapFlow-win-x64.zip)
- [对应版本源码包](https://github.com/shrnbshr/SnapFlow/releases/latest/download/SnapFlow-source.zip)

安装版按提示完成安装后即可使用。便携版完整解压后，运行其中的 `SnapFlow.exe`，并保留同目录的 DLL 和语言资源。建议将便携版解压到具有写入权限的目录，以便保存设置。

安装版内置所需的 .NET 运行时，无需单独安装。使用便携版时，如提示缺少运行环境，请按该版本的发行说明安装对应的 .NET Desktop Runtime。支持的系统、运行环境要求和更新内容均见所下载版本的 [发行说明](https://github.com/shrnbshr/SnapFlow/releases)。

## 使用

### 截图

在主窗口顶部工具栏左侧选择截图方式：

- **区域/窗口截图**：拖动框选，或在高亮的窗口、控件上单击。
- **全屏截图**：捕获整个桌面。
- **滚动截图**：选择需要滚动的正文或列表区域，等待捕获完成。

截图结果显示在工具栏下方的预览区，可直接复制、保存，或进入编辑窗口。选区时按 `Esc` 取消。

### 滚动截图

1. 将目标内容滚动到需要的起始位置。
2. 选择正文或列表区域，尽量避开地址栏、固定导航和无关侧栏。
3. 开始后保持目标窗口可见，等待完成。如果设置了滚动截图快捷键，也可以按同一组合键提前结束。
4. 在主窗口查看长图，复制或保存结果。

在 **设置** 中可调整截图延迟、滚动间隔、滚动步长和自动回到顶部等选项。内容无法滚动或画面没有变化时，程序会提示未检测到滚动。

滚动捕获效果取决于目标程序的滚动方式与页面布局。遇到固定悬浮控件、动态加载或复杂嵌套区域时，可尝试重新框选范围、调整滚动参数，或分段截图。

### 预览与编辑

长图拼好后，先在主窗口检查开头和结尾。想看清某一段文字，点击右下角的 **适合宽度** 即可展开阅读。

<p align="center">
  <a href="docs/screenshots/fit-window.png"><img src="docs/screenshots/fit-window.png" width="47%" alt="在 SnapFlow 主窗口查看完整长图"></a>
  <a href="docs/screenshots/editor.png"><img src="docs/screenshots/editor.png" width="51%" alt="在编辑器中拖动边框裁剪湖畔照片"></a>
</p>

- **预览**：使用滚轮或缩放控件调整比例，放大后可拖动查看；点击比例数字或按 `0` 恢复整图适配。
- **阅读长图**：选择“适合宽度”，使用滚轮、滚动条或 `Page Up` / `Page Down` 上下阅读，`Home` / `End` 跳到首尾；`Ctrl + 滚轮` 调整缩放。
- **裁剪**：点击 **编辑**，拖动图片四边或四角调整范围，按 `Enter` 确认，`Esc` 取消本次裁剪。
- **批注**：选择文字、箭头、画笔、形状等工具，可调整颜色，并使用 `Ctrl + Z` / `Ctrl + Y` 撤销或重做。
- **输出**：点击 **应用到预览**，将编辑结果带回主窗口。也可以直接复制，或保存为 PNG、JPEG、GIF、BMP、TIFF。

### 快捷键与设置

首次安装时，三个截图操作的快捷键均为空。可在 **设置** 中添加、修改或清除全局快捷键。设置滚动截图快捷键后，滚动时再按同一组合键可提前停止。实际注册结果以主窗口提示为准。

设置页还提供外观、语言和界面动画选项。修改后点击 **保存并返回** 生效；取消则放弃未保存的修改。

在 **设置 → 外观 → 选择软件风格** 中可以预览五种界面风格。每种风格都可以跟随系统，也可以固定为浅色或深色。

- **默认风格** 和 **Windows 11（WinUI）** 支持透明模式。系统支持并开启透明效果时，默认风格使用毛玻璃背景，WinUI 的主窗口和编辑器使用云母背景。
- **Material You 风格** 使用实色背景，配色随 Windows 强调色变化。
- **Claude 风格** 和 **Metro 经典磁贴** 使用实色背景。

外观设置只影响软件界面，不会改变截图或导出的图片。

<p align="center">
  <a href="docs/screenshots/appearance.png"><img src="docs/screenshots/appearance.png" width="640" alt="SnapFlow 浅色模式下的外观设置"></a>
</p>

如需固定保存窗口的起始位置，可在 **设置** 中启用 **指定保存窗口的默认文件夹**，点击 **浏览…** 选择文件夹，再保存设置。临时保存到其他位置不会改变该设置，重启后仍会使用指定路径。此功能仍需手动确认保存；指定文件夹失效时会提示并回退到其他可用位置。

语言支持简体中文、香港繁体中文和英文，可跟随 Windows 显示语言，也可在设置中手动选择。

设置保存在程序目录的 `SnapFlow.preferences.json` 和 `SnapFlow.settings.json` 中。更新或迁移前可先备份这两个文件，保留自己的偏好与滚动配置；如某个版本需要额外的迁移步骤，会在对应发行说明中注明。

## 从源码构建

SnapFlow 基于 [ShareX](https://github.com/ShareX/ShareX) 的截图能力构建，界面使用 WinForms 和 Windows 原生窗口。

在 Windows 上安装支持项目目标框架的 .NET SDK，然后在项目根目录运行：

```powershell
.\build-capture.ps1
```

所需目标框架由 [项目文件](src/ShareX.Roll/ShareX.Roll.csproj) 定义。脚本生成：

| 路径 | 内容 |
| --- | --- |
| `dist/SnapFlow/` | 可运行的程序目录 |
| `dist/SnapFlow-win-x64.zip` | 便携分发包 |
| `dist/SnapFlow-source.zip` | 对应源码、构建脚本、测试和许可证 |

程序运行时请先正常退出，再重新构建。构建脚本会保留本地设置，分发包不包含个人配置。

需要生成安装版时，按 [安装版说明](installer/README.md) 准备 Inno Setup，然后运行 `./build-installer.ps1`（可用 `-IsccPath` 指定 `ISCC.exe`）。脚本生成带版本号的安装程序和对应源码包。安装版默认安装到当前用户目录，提供开始菜单入口、可选桌面快捷方式及卸载功能；不包含个人配置。

源码结构：

- `src/ShareX.Roll/`：SnapFlow 主程序、工作台、设置与编辑器集成。
- `src/ShareX.ScreenCaptureLib/`：选区、截图、滚动捕获与编辑器相关代码。
- `src/ShareX.HelpersLib/`、`src/ShareX.ImageEffectsLib/`、`src/Libs/`：公共代码、资源和依赖。
- `src/ShareX.Roll.Tests/`、`tests/`：回归测试与测试素材。

验证记录与已知限制见 [VALIDATION.md](VALIDATION.md)。需要运行桌面截图冒烟测试时，可使用：

```powershell
.\build-capture.ps1 -DesktopSmoke
```

该测试需要可交互的 Windows 桌面，会执行实际截图。

## 问题反馈

请通过 [Issues](https://github.com/shrnbshr/SnapFlow/issues) 提交问题或建议。报告问题时，请注明 SnapFlow 版本、Windows 版本、显示缩放比例、复现步骤，以及预期和实际结果。滚动截图问题请同时说明目标程序、页面布局与滚动参数。

## 来源与许可

SnapFlow 是基于 [ShareX](https://github.com/ShareX/ShareX) 裁剪与修改的非官方项目。上游源码基线与修改范围记录在 [NOTICE.md](NOTICE.md) 和 [src/UPSTREAM.json](src/UPSTREAM.json) 中；SnapFlow 自身的发行版本与更新记录见 [Releases](https://github.com/shrnbshr/SnapFlow/releases)。

感谢 ShareX 团队及相关开源项目。来源、修改范围与依赖许可见 [NOTICE.md](NOTICE.md)、[src/UPSTREAM.json](src/UPSTREAM.json) 和 [Licenses/](Licenses/)。

本项目采用 **GPL-3.0-or-later**，详见 [LICENSE.txt](LICENSE.txt)。分发二进制时应同时提供对应源码，并保留原作者署名与许可证。
