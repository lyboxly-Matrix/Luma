# Luma

**Windows 本地播放器，支持双字幕对照、单句循环和断点续播。**

[下载 Windows x64 便携版](https://github.com/lyboxly-Matrix/Luma/releases/tag/v2.1.1) · [更新记录](CHANGELOG.md) · [反馈问题](https://github.com/lyboxly-Matrix/Luma/issues)

![Luma 2.1.1 双语字幕与悬浮播放控制栏](ui-overview.png)

## v2.1.1 · WPF 预览版

本版修复了关闭「自定义文字样式」后仍沿用上次颜色的问题。同一条 ASS 字幕中的中文和英文可保留各自的配色与排版。

| Windows x64 下载 | 大小 | 适合 |
| --- | ---: | --- |
| [ZIP](https://github.com/lyboxly-Matrix/Luma/releases/download/v2.1.1/Luma-Windows-x64-v2.1.1.zip) | 49.7 MB | 用文件资源管理器直接解压 |
| [7z](https://github.com/lyboxly-Matrix/Luma/releases/download/v2.1.1/Luma-Windows-x64-v2.1.1.7z) | 34.2 MB | 希望减少下载量 |

两个压缩包都包含播放内核和源码。可使用 [SHA256SUMS.txt](https://github.com/lyboxly-Matrix/Luma/releases/download/v2.1.1/SHA256SUMS.txt) 核对文件。
Windows 10 / 11 x64，.NET Framework 4.8。完整解压到可写目录，运行 Luma.exe。请保留 engine 文件夹。程序未签名，无需安装，离线使用。

## 开始播放

拖入视频或按 Ctrl + O。新视频自动播放，再次打开时恢复上次的位置、字幕、音轨和倍速并暂停。看完的视频再次打开从头播放。Esc 依次关闭浮层、退出画中画或全屏、返回首页。首页可以继续最近一次观看，Ctrl + H 打开历史记录。

- 单击播放或暂停，双击和鼠标中键切换全屏，滚轮调音量。
- 在底部进度条悬停约 0.18 秒查看缩略图，拖动后松开定位。慢盘和部分格式可能只显示时间。
- 右键打开播放工具。自动下一集默认关闭。开启后按当前目录视频文件名的自然顺序播放，可能包含其他节目。定时退出只关闭 Luma。
- 设置里的「外观与偏好」可以关闭首页封面、启动时恢复、自动调整窗口、预览、环境光和动态配色。控制栏从视频画面低频采样，生成局部模糊和色彩过渡。控制条隐藏后停止采样。
- P 进入可拖动、可缩放、置顶的画中画，再次按 P 还原。窗口较窄时部分按钮会收起。

## 双字幕与学习

![独立调整字幕和时间偏移](ui-subtitles.png)

按 S 选择主副字幕。带有中英语言标记的新片默认尝试配对，已有记录优先。可在「外观与偏好」中关闭。选择主字幕或副字幕后点击载入，也可拖入外挂字幕。两轨可以分别校准时间，点击时间数字复位。

关闭「自定义文字样式」时，播放器保留字幕文件自带的颜色、字体和排版，无配色的普通文字字幕默认白色。已保存的自定义颜色只在开启后使用。打开「自定义文字样式」后，在主副字幕标签中分别选择字体、颜色、描边、位置和字号。还可以拖动正在显示的文字，滚轮调字号，双击复制。控制条出现时字幕自动避让。复杂 ASS 排版、卡拉 OK 效果等推荐关闭自定义样式，使用 mpv 原生显示。图片字幕依赖原生显示，不能按文字编辑。

按 L 查看主字幕，点击句子跳转。V 循环当前主字幕，再按一次取消。可开启隐藏主字幕，按住 Alt 暂时显示。列表只展示 mpv 已提供的文字，内嵌字幕会受预读范围和文件格式限制。

| 操作 | 快捷键 |
| --- | --- |
| 打开 / 历史 / 快捷键 | Ctrl + O / Ctrl + H / ? |
| 播放或暂停 / 播放中临时加速 | 轻按 / 长按空格 |
| 快退 / 快进 10 秒 | 左 / 右方向键 |
| 调音量 / 静音 | 上下方向键 / M |
| 全屏 / 画中画 | F 或 Enter / P |
| 倍速减 / 加 | [ / ] |
| 逐帧后退 / 前进 | 逗号 / 句号 |
| 切换同目录视频 | Page Up / Page Down 或鼠标侧键 |
| 区间循环 | 依次按 B 标记 A、标记 B、取消 |
| 主副字幕 / 交换 | S / Tab |
| 学习模式 / 重听 / 单句循环 | L / R / V |
| 上一句 / 下一句 | Ctrl + 左右方向键 |
| 复制当前双语文字 | Ctrl + C |
| 复制视频画面 | Ctrl + Shift + C |

截图使用 mpv 输出，不含 WPF 控件与自绘字幕。截图操作短暂生成临时 PNG，复制后尝试删除。缩略图只在内存缓存，最多 30 帧，空闲约 14 秒后退出预览进程。

## 兼容性与隐私

默认自动匹配色彩。普通显示器可选 SDR · BT.2390。HDR10 输出需兼容的显示器和已开启的 Windows HDR。已验证 10 位 HEVC 硬解与 BT.2020 PQ 到 SDR 映射，未在真实 HDR 屏幕上验证亮度和色准。不同 DPI 多屏切换尚未实机验证。

配置和观看记录保存在同目录 luma-settings.json。需要迁移时，先关闭两版播放器，复制旧版配置到新目录并保留原件。记录包含文件路径，分享软件时请排除个人记录。历史记录可在程序内清除。

## 构建和验证

当前版本以 C#、WPF 和 mpv 实现，使用 [GPL-2.0-or-later](LICENSE) 许可。旧版 WinForms 实现见 [v1.0.1](https://github.com/lyboxly-Matrix/Luma/tree/v1.0.1)。内核来源见 [第三方说明](THIRD_PARTY_NOTICES.md)。engine/frames.lua 用于采样和预览，不依赖外部 Lua 安装。

从 Git 仓库构建时，请先运行第一条命令获取并校验锁定版本的 mpv。可用 -Archive 参数指定已下载的原版 7z 归档。若系统 tar.exe 无法读取 7z，也可从本版便携包复制 engine/mpv.exe。发布包已经包含内核，只需执行第二条命令。编译前请退出播放器。

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\src\get-mpv.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\src\build.ps1
```

源码仓库不包含 mpv.exe。构建使用系统 csc.exe，不依赖 NuGet 或 Node.js。可加 -RefreshArt 重新生成图标和背景，-TestBuild 编译独立测试程序 LumaTest.exe。测试程序应从独立的空测试目录启动，使用自备样片。参数依次为带有中文和英文两轨贯穿全程的 20 秒视频、外挂 SRT、带音轨的 10 位 HDR10 片段和同目录有 Episode 10.mkv 的 Episode 2.mkv。测试截图与 test-settings.json 留在测试工作目录。
