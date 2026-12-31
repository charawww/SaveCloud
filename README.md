# SaveCloud

SaveCloud 在启动游戏前检查本机和 OneDrive 的存档，退出后同步进度，并在 Steam 游戏库显示云状态。v1.4.0 仅支持《黑暗之魂 II 原罪学者》和《黑暗之魂 III》，只装一款也能用。安装程序自动识别游戏和账号，无需手动选路径或编辑 JSON。

**[下载 Windows 64 位安装程序](https://github.com/charawww/SaveCloud/releases/latest/download/SaveCloud-Setup.exe)**　·　[版本记录和校验值](https://github.com/charawww/SaveCloud/releases/latest)　·　[下载源码](https://github.com/charawww/SaveCloud/archive/refs/heads/main.zip)

日常使用只需下载 `SaveCloud-Setup.exe`，无需编译。程序未做代码签名。请核对下载来源和发布页的 SHA-256，遇到系统安全警告请先停止安装并检查。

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

## 从旧版升级

**SoulsCloud 从 v1.4.0 起更名为 SaveCloud。** v1.2 和 v1.3 用户先退出 Steam，直接运行新版安装程序，选择「是」更新。无需卸载旧版。安装程序会把本地目录从 `%LOCALAPPDATA%\SoulsCloud` 移到 `%LOCALAPPDATA%\SaveCloud`，保留账号绑定、同步记录和历史备份，并更新两款游戏的启动项和 Millennium 插件。游戏原件和 OneDrive 的 `cloud` 目录不变。若新旧本地目录同时存在，安装程序会停止，避免覆盖。

**从 v1.1 更新**，先退出游戏，等旧电脑的 OneDrive 同步完成，再退出 Steam 并运行新版安装程序。确认使用原来的个人 OneDrive。新版会把旧存档复制到以下目录，保留原文件。账号目录沿用游戏本身的十六进制目录名。

```text
OneDrive/
└── cloud/
    ├── DARK SOULS II Scholar of the First Sin/
    │   └── 存档/<账号目录>/DS2SOFS0000.sl2
    └── DARK SOULS III/
        └── 存档/<账号目录>/DS30000.sl2
```

**仍在使用 v1.1 的电脑都要升级。** v1.1 仍会读写旧的 `SoulsCloud/<账号目录>/<AppID>`，与新版不会互相同步。迁移只在新文件不存在时复制。两边都有文件时保留新目录的文件，旧目录留作备份。升级前如果两台电脑各自玩过，请先分别备份并确认哪份进度需要保留。

## 换电脑与回档

- **换电脑前**，退出游戏，等 OneDrive 显示同步完成。新电脑登录相同的 Steam 和个人 OneDrive 账号，等文件下载完，再按上面的步骤安装。首次启动前会检查云端副本。请勿在两台电脑同时游玩。
- **存档冲突时**，两侧进度都变过，程序会暂停并让你选择。本机和 OneDrive 的修改时间只供参考。不确定时点「取消」，先备份两份存档。
- **想回档时**，退出游戏，在游戏库点击「云状态」，选择本机历史文件，再确认恢复。恢复会更新本机和 OneDrive 的存档。每款游戏在本机最多保留 20 份历史备份。
- **等待同步时**，先查看 OneDrive 是否暂停、断网或空间不足。游戏详情页打开时，插件每隔约 30 秒复查待同步的文件。只有 Windows 报告文件已同步，且本机和副本内容一致，才更新同步记录。「已是最新」表示上次检查通过，无法保证另一台电脑已经下载。直接运行游戏 EXE 会绕过 Steam 启动项。
- **离线时**，如果 OneDrive 已配置但进程没运行，且本机已有存档，可以确认后离线游玩。退出时只做本地备份。下次从 Steam 联网启动前，先等 OneDrive 完成同步。没有本地存档时不会自动开新档。
- **遇到存档异常时**，先保留两边的文件。文件大小不符会阻止同步和自动回档。先把异常文件移到单独的备份目录，再恢复可信的历史版本。遇到 OneDrive 冲突副本时先人工核对。不要猜测进度或直接删除文件。

## 文件与隐私

存档由个人 OneDrive 客户端同步，不使用 Valve 的官方 Steam Cloud 服务。SaveCloud 不向 GitHub 上传存档，也不需要用户输入账号密码。

| 内容 | 位置 |
| --- | --- |
| 当前存档副本 | 个人 OneDrive 下的 `cloud\<游戏英文名>\存档\<账号目录>` |
| 同步程序、账号绑定、配置备份 | `%LOCALAPPDATA%\SaveCloud` |
| 本机历史、状态和错误 | `%LOCALAPPDATA%\SaveCloud\<AppID>` 下的 `history`、`status.txt`、`error.txt` |
| 界面插件 | Steam 安装目录下的 `millennium\plugins\local.savecloud.star` |

首次安装或升级到 1.2 时，程序在本地保存个人 OneDrive 账号标识的摘要。换账号后同步会暂停，切回原账号即可继续。游戏运行期间不会上传存档，强制关机可能导致本次进度尚未同步。

请勿把存档、账号文件或 Steam 配置备份发到公开的 Issue。程序对比文件大小和 SHA-256，无法判断游戏内的角色进度。使用修改过大小的存档会触发保护。

## 更新与卸载

退出 Steam 后重新运行安装程序。选择「是」更新，选择「否」再确认即可卸载。卸载会移除同步程序、界面插件和它添加的启动项，保留游戏存档、OneDrive 副本、账号绑定、本机备份及共享的 Millennium 框架。

安装程序内含 [Millennium 3.10.0](https://github.com/SteamClientHomebrew/Millennium/releases/tag/v3.10.0) 和 [许可声明](Millennium-LICENSE.md)，已有框架时会复用。Millennium 会加载到 Steam 客户端。Steam 更新可能导致云状态图标消失，启动项和界面插件可以分开排查。本项目与 Valve、FromSoftware 和 Bandai Namco 无隶属关系。

## 给开发者

### 项目结构

| 目录 | 用途 |
| --- | --- |
| [Games](Games) | 每款游戏一份 JSON。当前只有[原罪学者](Games/DarkSoulsII.json)和[魂 3](Games/DarkSoulsIII.json)。 |
| [Core](Core) | 解析存档路径，启动游戏，检查 OneDrive 状态，处理冲突、备份和回档。 |
| [Installer](Installer) | 构建时校验配置，安装时识别已安装游戏、备份并更新启动项。 |
| [Plugin](Plugin) | Millennium 界面插件。只在清单内的游戏页添加云状态和回档入口。 |
| [tests](tests) | 用临时目录、模拟存档和测试进程验证安装及同步。 |

### 增加同类游戏

在 `Games/` 下新建一份 JSON，重新构建并安装。下面是魂 3 实际使用的配置。

```json
{
  "name": "DARK SOULS III",
  "appId": 374320,
  "process": "DarkSoulsIII.exe",
  "savePath": "%APPDATA%/DarkSoulsIII/{SteamID}",
  "saveFiles": [
    "DS30000.sl2"
  ],
  "sizeBytes": 9307472
}
```

| 字段 | 约定 |
| --- | --- |
| `name` | 游戏显示名，也是 OneDrive 下的目录名。改名需要迁移已有存档。 |
| `appId` | Steam AppID，必须唯一。 |
| `process` | Steam 直接启动且在游戏期间持续运行的 EXE 文件名。 |
| `savePath` | 存档父目录。支持 `%APPDATA%`、`%LOCALAPPDATA%` 和 `%DOCUMENTS%`。可选的 `{SteamID}` 代表 SteamID64 对应的 16 位十六进制目录名。 |
| `saveFiles` | 当前只接受一个固定文件名，带扩展名，不支持通配符。 |
| `sizeBytes` | 存档的固定字节数。大小不符时暂停同步，防止截断文件覆盖有效进度。 |

[配置生成器](Installer/catalog.py) 从同一组 JSON 生成安装器与同步程序使用的 C# 清单，以及 Steam 插件的 AppID 白名单。清单随安装包发布。已安装的程序不会读本机临时放置的 JSON。多文件、可变大小存档、其他账号目录规则或独立启动器还需要扩展代码。发布新适配前，请确认游戏没有官方云存档，并实测存档格式及进程生命周期。

### 构建与验证

在 Windows x64 上准备 PowerShell、.NET Framework 4.8、Node.js、npm 和 Python 3.9 或更新版本。在源码根目录运行以下命令。

```powershell
.\build.ps1 -Test
```

脚本校验游戏定义，下载并校验 Millennium，使用 Starlight 1.1.7 打包插件，生成 `dist\SaveCloud-Setup.exe`。省略 `-Test` 可跳过测试。构建所需的软件只需在开发电脑上安装。

测试覆盖配置校验、单游戏与双游戏安装、升级卸载、模拟启动与退出、超时、冲突、迁移和回档。测试临时添加的虚构游戏不会进入发布包。尚未在两台实体电脑之间验证接续游玩。
