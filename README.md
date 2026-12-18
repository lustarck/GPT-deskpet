<p align="center">
  <img src="assets/Preview.png" width="154" alt="银发小白龙坐在桌前敲代码">
</p>

# GPT-deskpet

给 Windows 版 Codex 智能伙伴加一段会跟着任务进度播放的动画。只要本机还有一个会话正在执行，小白龙就会坐在桌前敲代码。最后一个任务完成、取消或失败后，原来的伙伴重新出现，继续待机和跟随视线。

动画窗口贴着伙伴移动，点击和拖动会穿透到下方。小程序可以跟随 Codex 启动和退出，Windows 登录时不会单独启动。

## 直接下载

适用于 Windows 11 x64，需要 .NET Framework 4.8 和已启用智能伙伴的 Codex 桌面应用。无需自行编译。

| 版本 | 使用方式 |
| --- | --- |
| [下载安装版 EXE](https://github.com/lustarck/GPT-deskpet/releases/latest/download/GPT-deskpet-Setup-x64.exe) | 填入当前伙伴的显示名，点击「安装」。小程序会随 Codex 启动和退出。 |
| [下载免安装 ZIP](https://github.com/lustarck/GPT-deskpet/releases/latest/download/GPT-deskpet-Portable-x64.zip) | 完整解压，在 pet-name.txt 中填写伙伴名。打开 Codex 后运行 GPTFocusPet.exe。 |

两种版本都包含小白龙的敲代码动画。程序只在任务进行时覆盖原伙伴。要改名，请先退出托盘程序，编辑主程序旁的 pet-name.txt 并保存为 UTF-8，然后重新启动小程序。安装版位于 %LOCALAPPDATA%\GPTFocusPet。

卸载安装版时，先右键托盘小白龙并选择「退出本次运行」，再打开安装程序点击「卸载」。免安装版退出后移除解压目录即可。

当前版本未做代码签名。可在 [Releases](https://github.com/lustarck/GPT-deskpet/releases/latest) 下载 SHA256SUMS.txt 核对文件。

## 从源码构建

准备一台 Windows 11 x64 电脑，安装带智能伙伴功能的 Codex 桌面应用和 .NET Framework 4.8。先在 Codex 中打开伙伴悬浮窗，记下伙伴的显示名。

在项目目录打开 PowerShell。假设你的伙伴叫 `Luna`，运行下面两行，按实际名称替换 `Luna`。

```powershell
.\build.ps1 -PetName 'Luna'
.\bin\GPTFocusPet.exe
```

现在让 Codex 执行一个任务。敲代码动画会覆盖在 Luna 的位置，任务结束后 Luna 会恢复。参数选择的是要跟随的伙伴，动画使用仓库中的小白龙。原来的角色和设置不会被改写。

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
- 仅能跟随本机记录的任务。此项目由社区维护，依赖客户端内部的窗口结构、事件和数据库格式。客户端更新后若未触发，请先确认伙伴显示名、托盘状态和计划任务是否匹配。

## 开发

```powershell
.\build.ps1 -PetName 'Luna' -Test
```

测试使用临时 SQLite 数据和独立进程，覆盖并发任务、旧记录、取消、失败及主进程退出。不会关闭正在运行的 Codex。

运行 .\package.ps1 -Test 可生成安装程序、免安装包和 SHA-256 校验文件，输出到 bin\release。打包测试会检查嵌入的程序、中文名称配置和卸载文件范围。

要换动画，请将 `assets/Typing.png` 换成一张 **1152 × 208** 的透明 PNG，横排 6 帧，每帧 **192 × 208**，然后重新构建。星空背景和播放节奏分别在 `src/Art.cs` 和 `src/FocusPet.cs` 中调整。

## 许可

程序代码与文档采用 [MIT 许可证](LICENSE)。`assets/` 中的角色插画和预览图单独提供，不包含在代码许可内。公开分发衍生版本时，请使用你有权分发的素材。
