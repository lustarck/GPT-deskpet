# GPT-deskpet

Windows 版 Codex 的桌面小白龙。开始任务时，她召唤桌椅、打开笔记本。只要还有一个会话在执行，她就坐在桌前工作。最后一个任务结束后，她合上电脑、伸个懒腰，回到待机。

| 摸头、工作与收工 | 放下后继续工作 | 放下后回到待机 |
| :---: | :---: | :---: |
| ![摸头后开工，最后合上电脑伸懒腰](assets/Work.png) | ![被拎起，整理仪容，坐下敲代码](assets/Motion.png) | ![被拎起，整理仪容，恢复待机](assets/Idle.png) |

预览为透明 APNG。为了方便观看，第一段提前展示了托腮、眨眼和灵感动作，实际工作时每隔 20～60 秒随机出现一次。

## 鼠标互动

| 操作 | 待机时 | 工作时 |
| --- | --- | --- |
| 快速扫过 | 保持待机，避免反复起跳 | 继续打字 |
| 短暂经过或停稳 1.5 秒 | 先看向光标，停稳后好奇地抬头一次 | 继续打字 |
| 单击脸部或身体中央 | 完整跳跃一次 | 继续打字 |
| 不按键，在头顶小范围来回轻扫 | 歪头、脸红 | 坐在电脑前微笑 |
| 按住拖动 | 被拎起时挥动四肢 | 暂时离开电脑桌，优先响应拖动 |

放下后，她会用约 1.64 秒理好头发、发饰和裙摆，再根据最新任务状态决定是否回到电脑前。整理到一半也能再次拎起。

## 直接下载

适用于 Windows 11 x64，需要 .NET Framework 4.8 和已启用智能伙伴的 Codex 桌面应用。无需自行编译。

| 版本 | 使用方式 |
| --- | --- |
| [下载安装版 EXE](https://github.com/lustarck/GPT-deskpet/releases/latest/download/GPT-deskpet-Setup-x64.exe) | 填入当前伙伴的显示名，点击「安装」。小程序会随 Codex 启动和退出。 |
| [下载免安装 ZIP](https://github.com/lustarck/GPT-deskpet/releases/latest/download/GPT-deskpet-Portable-x64.zip) | 完整解压，在 pet-name.txt 中填写伙伴名。打开 Codex 后运行 GPTFocusPet.exe。 |
| [下载小白龙角色包](https://github.com/lustarck/GPT-deskpet/releases/latest/download/GPT-deskpet-Dragon.zip) | 可选，配合上面任一版本使用，包含小白龙的待机、视线跟随和被拎起的动作。 |

### 第一次使用

1. 想要预览中的整套动作，请把角色包中的 `gpt-dragon` 文件夹解压到 `%USERPROFILE%\.codex\pets\`，确认 `gpt-dragon\pet.json` 和 `gpt-dragon\spritesheet.png` 在同一层。已有同名目录请先备份。
2. 在 Codex 的智能伙伴设置里刷新并选中介绍以「本地版」开头的 **GPT**，开启悬浮窗。也可以使用其他伙伴。远离光标时的待机和拖动来自所选伙伴，靠近光标后的互动、整理和工作动画会切换为小白龙。
3. 选择安装版或免安装版，填写伙伴的显示名。小白龙默认填 `GPT`。安装版随 Codex 启动和退出，Windows 登录时不会单独运行。免安装版需在每次打开 Codex 后手动启动。

### 升级与卸载

从 v1.0.0 或 v1.1.0 升级时，先记下伙伴名，从托盘退出旧版，用旧安装程序卸载后再安装新版。已安装 v1.1.0 小白龙角色包的用户可以继续使用原角色包。免安装版请解压到新目录。要改名，请先退出托盘程序，编辑主程序旁的 `pet-name.txt` 并保存为 UTF-8，然后重新启动。安装版位于 `%LOCALAPPDATA%\GPTFocusPet`。

卸载安装版时，先右键托盘小白龙并选择「退出本次运行」，再打开安装程序点击「卸载」。免安装版退出后移除解压目录即可。

当前版本未做代码签名。可在 [Releases](https://github.com/lustarck/GPT-deskpet/releases/latest) 下载 SHA256SUMS.txt 核对文件。

## 从源码构建

准备一台 Windows 11 x64 电脑，安装带智能伙伴功能的 Codex 桌面应用和 .NET Framework 4.8。先在 Codex 中打开伙伴悬浮窗，记下伙伴的显示名。

在项目目录打开 PowerShell。假设你的伙伴叫 `Luna`，运行下面两行，按实际名称替换 `Luna`。

```powershell
.\build.ps1 -PetName 'Luna'
.\bin\GPTFocusPet.exe
```

现在让 Codex 执行一个任务，再拖动 Luna。放下后，小白龙会先整理仪容，再继续敲代码。程序不会改写原来的角色和设置。

如果使用名为 GPT、标识为 `custom:gpt-dragon` 的本地伙伴，可以直接运行 `.\build.ps1`。其他同名伙伴请显式传入 `-PetName 'GPT'`。

### 从源码安装

试用满意后，右键托盘的小白龙，选择「退出本次运行」，再运行以下命令。

```powershell
.\install.ps1
```

安装脚本将编译结果复制到 `%LOCALAPPDATA%\GPTFocusPet`，并为当前用户创建计划任务 `GPTFocusPet - Codex`。下次启动 Codex 时生效。最小化或关闭到托盘时，Codex 可能仍在运行。完全退出主进程后，伙伴程序会自动结束。

若要卸载，先退出托盘程序，再执行 `.\install.ps1 -Uninstall`。安装和卸载都支持 `-WhatIf` 预览。更新时先卸载，再重新构建并安装。

## 工作原理和隐私

- Windows 应用激活事件 201 提供主进程编号。程序核对应用标识和登录会话，按进程编号防止重复启动，不依赖安装路径里的版本号。
- 程序读取 `%USERPROFILE%\.codex\config.toml` 中的伙伴设置，并以只读方式查询 `thread_history_*.sqlite` 的会话状态。每个会话只计算最新一轮，忽略重启前的旧记录。
- Windows UI Automation 提供伙伴图像的位置。程序不查询聊天正文，不截图，也不联网。
- 小程序播放透明动画时，临时裁剪原生悬浮窗里的角色区域，保留所有帧共有的不透明部分用于拖动。拖动、回到原生待机或正常退出时会还原窗口。
- 任务管理器中通常能看到两个 `GPTFocusPet.exe`。一个显示动画，另一个在主程序意外退出后检查并还原对应的窗口区域。只有一个托盘图标。请从托盘退出，强制结束整个进程树会同时停止恢复进程，若显示不全请完全退出并重新打开 Codex。
- 仅能跟随本机记录的任务。此项目由社区维护，依赖客户端内部的窗口结构、事件和数据库格式。客户端更新后若未触发，请先确认伙伴显示名、托盘状态和计划任务是否匹配。

## 开发

```powershell
.\build.ps1 -PetName 'Luna' -Test
```

测试使用临时 SQLite 数据、独立进程和模拟伙伴窗口，覆盖并发任务、取消、失败、主进程退出、悬停计时、工作坐姿、连续拖动、55 帧透明区域和异常退出恢复。不会关闭正在运行的 Codex。

运行 `.\package.ps1 -Test` 可生成安装程序、免安装包、角色包和 SHA-256 校验文件，输出到 `bin\release`。打包测试会检查嵌入的程序、中文名称配置和卸载文件范围。

自定义动画请使用透明 PNG，每帧 **192 × 208**。`assets/Typing.png` 横排 6 帧，`assets/Groom.png` 横排 9 帧，`assets/Life.png` 横排 16 帧。程序还会从 `assets/gpt-dragon/spritesheet.png` 读取 24 帧待机、跳跃和视线动作。工作和整理时序见 `src/Life.cs`、`src/Motion.cs`，鼠标交互见 `src/Pointer.cs`。为了让鼠标能拖动角色，所有帧的脸部或身体中央需保留足够大的共同不透明区域。

## 许可

程序代码与文档采用 [MIT 许可证](LICENSE)。`assets/` 中的角色插画和预览图单独提供，不包含在代码许可内。公开分发衍生版本时，请使用你有权分发的素材。
