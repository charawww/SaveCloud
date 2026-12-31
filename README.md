# SoulsCloud

在 Steam 游戏库里查看《黑暗之魂 II 原罪学者》和《黑暗之魂 III》的 OneDrive 存档状态。只装其中一款也能用。

**[下载 Windows 64 位安装程序](https://github.com/charawww/SoulsCloud/releases/latest/download/SoulsCloud-Setup.exe)**　·　[版本记录和校验值](https://github.com/charawww/SoulsCloud/releases/latest)　·　[下载源码](https://github.com/charawww/SoulsCloud/archive/refs/heads/main.zip)

日常使用只需下载 `SoulsCloud-Setup.exe`，无需编译。程序未做代码签名。请核对下载来源和发布页的 SHA-256，遇到系统安全警告请先停止安装并检查。

## 安装

1. 在 Windows 10/11 x64 上登录个人版 OneDrive，等它完成同步。用要玩游戏的账号登录 Steam，安装至少一款支持的游戏。
2. 退出游戏，选择 Steam 左上角的「Steam → 退出」。保持 OneDrive 运行。
3. 双击安装程序，确认账号尾号、游戏和 OneDrive 目录，安装后选择打开 Steam。

以后照常从 Steam 点「开始游戏」。插件检查存档后启动游戏，退出时再同步。首次游玩会显示「尚无存档」。以后装了另一款游戏，再运行一次安装程序，选择「是」更新。

| 支持的游戏 | Steam AppID | 同步文件 |
| --- | --- | --- |
| 黑暗之魂 II 原罪学者 | 335300 | DS2SOFS0000.sl2 |
| 黑暗之魂 III | 374320 | DS30000.sl2 |

不支持《黑暗之魂 II》原版。每个 Windows 用户绑定一个 Steam 账号。使用其他启动器、模组或自定义启动项时，请先检查兼容性。程序遇到已有的非空自定义启动项会停止安装。

## 从 1.1 升级到 1.2

先退出游戏，等旧电脑的 OneDrive 同步完成，再退出 Steam 并运行新版安装程序。确认使用原来的个人 OneDrive。新版会把旧存档复制到以下目录，保留原文件。账号目录沿用游戏本身的十六进制目录名。

```text
OneDrive/
└── cloud/
    ├── DARK SOULS II Scholar of the First Sin/
    │   └── 存档/<账号目录>/DS2SOFS0000.sl2
    └── DARK SOULS III/
        └── 存档/<账号目录>/DS30000.sl2
```

**所有电脑都要升级。** 1.1 仍会读写旧的 `SoulsCloud/<账号目录>/<AppID>`，与新版不会互相同步。迁移只在新文件不存在时复制。两边都有文件时保留新目录的文件，旧目录留作备份。升级前如果两台电脑各自玩过，请先分别备份并确认哪份进度需要保留。

## 换电脑与回档

- **换电脑前**，退出游戏，等 OneDrive 显示同步完成。新电脑登录相同的 Steam 和个人 OneDrive 账号，等文件下载完，再按上面的步骤安装。首次启动前会检查云端副本。请勿在两台电脑同时游玩。
- **存档冲突时**，两侧进度都变过，程序会暂停并让你选择。本机和 OneDrive 的修改时间只供参考。不确定时点「取消」，先备份两份存档。
- **想回档时**，退出游戏，在游戏库点击「云状态」，选择本机历史文件，再确认恢复。恢复会更新本机和 OneDrive 的存档。每款游戏在本机最多保留 20 份历史备份。
- **等待同步时**，先查看 OneDrive 是否暂停、断网或空间不足。游戏详情页打开时，插件每隔约 30 秒复查待同步的文件。只有 Windows 报告文件已同步，且本机和副本内容一致，才更新同步记录。「已是最新」表示上次检查通过，无法保证另一台电脑已经下载。直接运行游戏 EXE 会绕过 Steam 启动项。
- **离线时**，如果 OneDrive 已配置但进程没运行，且本机已有存档，可以确认后离线游玩。退出时只做本地备份。下次从 Steam 联网启动前，先等 OneDrive 完成同步。没有本地存档时不会自动开新档。
- **遇到存档异常时**，先保留两边的文件。文件大小不符会阻止同步和自动回档。先把异常文件移到单独的备份目录，再恢复可信的历史版本。遇到 OneDrive 冲突副本时先人工核对。不要猜测进度或直接删除文件。

## 文件与隐私

存档由个人 OneDrive 客户端同步，不使用 Valve 的官方 Steam Cloud 服务。SoulsCloud 不向 GitHub 上传存档，也不需要用户输入账号密码。

| 内容 | 位置 |
| --- | --- |
| 当前存档副本 | 个人 OneDrive 下的 `cloud\<游戏英文名>\存档\<账号目录>` |
| 同步程序、账号绑定、配置备份 | `%LOCALAPPDATA%\SoulsCloud` |
| 本机历史、状态和错误 | `%LOCALAPPDATA%\SoulsCloud\<AppID>` 下的 `history`、`status.txt`、`error.txt` |
| 界面插件 | Steam 安装目录下的 `millennium\plugins\local.soulscloud.star` |

首次安装或升级到 1.2 时，程序在本地保存个人 OneDrive 账号标识的摘要。换账号后同步会暂停，切回原账号即可继续。游戏运行期间不会上传存档，强制关机可能导致本次进度尚未同步。

请勿把存档、账号文件或 Steam 配置备份发到公开的 Issue。程序对比文件大小和 SHA-256，无法判断游戏内的角色进度。使用修改过大小的存档会触发保护。

## 更新与卸载

退出 Steam 后重新运行安装程序。选择「是」更新，选择「否」再确认即可卸载。卸载会移除同步程序、界面插件和它添加的启动项，保留游戏存档、OneDrive 副本、账号绑定、本机备份及共享的 Millennium 框架。

安装程序内含 [Millennium 3.10.0](https://github.com/SteamClientHomebrew/Millennium/releases/tag/v3.10.0) 和 [许可声明](Millennium-LICENSE.md)，已有框架时会复用。Millennium 会加载到 Steam 客户端。Steam 更新可能导致云状态图标消失，启动项和界面插件可以分开排查。本项目与 Valve、FromSoftware 和 Bandai Namco 无隶属关系。

## 从源码构建

在 Windows x64 上准备 PowerShell、.NET Framework 4.8、Node.js 和 npm。运行测试另需 Python 3。在源码根目录执行以下命令。

```powershell
.\build.ps1 -Test
```

构建脚本下载并校验 Millennium，安装 Starlight 1.1.7，编译插件与启动器，生成 `dist\SoulsCloud-Setup.exe`。测试使用临时目录和模拟存档，不改动实际游戏。只构建时可省略 `-Test`。

- [Games.cs](Games.cs) 集中定义游戏名称、AppID、进程、文件名、大小及目录。添加新游戏时还需要适配 Steam 界面白名单，并测试实际存档格式。
- [Setup.cs](Setup.cs) 负责识别游戏、备份配置、安装和卸载。
- [SoulsCloud.cs](SoulsCloud.cs) 负责启动游戏、比对存档、同步和回档。
- [plugin](plugin) 包含 Steam 界面和 Lua 后端。
- [tests](tests) 覆盖单游戏、双游戏、初次存档、换机、冲突、异常大小、历史版本和卸载。

1.1 版已在一台 Windows 电脑上验证 Steam 界面和 OneDrive 首次备份。1.2 版使用临时目录、模拟存档和测试进程检查安装、迁移、超时、冲突、启动前下载和退出后上传。尚未在两台实体电脑上验证跨机接续进度。
