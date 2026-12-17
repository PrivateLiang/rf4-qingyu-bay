# 安装与版本

[返回首页](../README.md) · [正式下载 ZIP](https://github.com/PrivateLiang/rf4-qingyu-bay/releases/download/v0.7.0/fieldlab.qingyu-0.7.0.zip) · [Hub 指南](https://github.com/OpenFisherCommunity/RF4_HUB/blob/2a1ce8175747ff21aef0bfd918dd97b781939a92/docs/guide.md)

青屿湾 0.7.0 用于 Windows x64 的 RF4 本地单机环境。初次体验建议新建独立环境，使用已有环境前先做备份。

| 组件 | 选择 |
| --- | --- |
| 游戏 | 自备 RF4 `4.0.25034`。导入含 `rf4_x64.exe` 和 `package.conf` 的目录。 |
| [RF4 Hub](https://github.com/OpenFisherCommunity/RF4_HUB/releases) | 需要包含 [#3](https://github.com/OpenFisherCommunity/RF4_HUB/pull/3) 的版本。v0.4.3 的发布包早于这次变更。 |
| [OFCM](https://github.com/OpenFisherCommunity/OFCM/releases) | 客户端和增强服务端均为 `0.9.0`，需支持独立水域（[主线集成 #100](https://github.com/OpenFisherCommunity/OFCM/pull/100)）。基础模拟器选 `v0.1.13`。 |
| 本机组件 | 第一次配置增强客户端时，在 Hub 选用同版本的增强客户端或 `BepInEx/interop` 目录。游戏、互操作文件、账号和存档都保存在本机。 |
| 地图 | `fieldlab.qingyu-0.7.0.zip`。该版本单包自足，0.6 系列请留在原测试环境。 |

## 用 Hub 导入

1. 在「环境配置」中开启客户端和服务端增强，点「检查增强版本」。确认选择的增强版本支持双端 API 0.9.0。
2. 进入 MOD 选择页，点「导入本地包」，选择原样下载的 ZIP，再勾选「威海 · 青屿湾」。如果社区名录中已能搜到 `fieldlab.qingyu`，可直接从社区选取，两种方式任选一种。
3. 点「检查并预览」，确认地图 ID、版本和两端组件，然后创建环境或应用。首次构建增强服务端需联网并等待数分钟。
4. 进入单机环境，从选图页直接前往青屿湾。回到任意已解锁水域走相同流程。游戏中按 `Esc` 应看到青屿湾卡片。

## 只有老版 Hub 或找不到 0.9.0 时

适合已准备好互操作文件、希望在社区发行包更新前试用的玩家。下面的**可选源码工具**在一个新目录生成便携 Hub 和自己的资料库，预装地图及匹配的两端组件。使用它需要联网下载并编译上游源码。它与地图 ZIP 分开发放。

**准备**：Windows x64、Git、PowerShell 7.2+、.NET SDK 10.0.400、带 pip 的 Python 3.11 x64。Hub 可自行下载 Go 1.27.3，已有此版本时可传 `-GoExe` 指定 `go.exe`。预留短路径和充足空间用于编译。

下载 [v0.7.0 作者源码](https://github.com/PrivateLiang/rf4-qingyu-bay/archive/refs/tags/v0.7.0.zip) 并解压，在有 `README.md` 的根目录打开 PowerShell。下面的 `$dest` 必须是尚不存在的独立目录，放在源码、现有 Hub、游戏和资料库之外。

```powershell
$dest = Read-Host '新建目录的完整路径'
$interop = Read-Host '本机同版本 BepInEx/interop 目录'
$zip = Read-Host 'fieldlab.qingyu-0.7.0.zip 的完整路径'
$py = Read-Host 'Python 3.11 的 python.exe 完整路径'
./tools/preview/Prepare.ps1 -Output $dest -Interop $interop -Package $zip -Python $py
```

看到 `Ready` 后打开输出目录的 `Hub/RF4Hub.exe`，使用随附的 `Hub/Library`。导入本机游戏，新建双端增强环境，点「分别选择」：

- 客户端：`0.9.0 · 本地导入`，显示「已就绪」。
- 服务端：基础版本 `v0.1.13`，选 `源码 · e1e70626 · API 0.9.0`，显示「已就绪」。
- MOD：从本地储备勾选 `威海 · 青屿湾 0.7.0`，检查并预览后创建。

工具锁定 [RF4_HUB 2a1ce817](https://github.com/OpenFisherCommunity/RF4_HUB/commit/2a1ce8175747ff21aef0bfd918dd97b781939a92)、[OFCM e1e70626](https://github.com/OpenFisherCommunity/OFCM/commit/e1e706263caa40eddc878bf2f0e8061f48f6c7af) 和 [模拟器 97d95121](https://github.com/OpenFisherCommunity/rf4_server_simulator/commit/97d95121be2724dc0bca185eca5158e42c9a9227)。源码构建的 Hub 仍沿用上游的 0.4.3 程序版本号，以提交及双端 API 为准。**输出目录含本机组件，留在自己电脑上。** 分享地图请转发 [Release](https://github.com/PrivateLiang/rf4-qingyu-bay/releases/tag/v0.7.0)。

## 核对下载和常见问题

- **找不到 mod.json**：检查文件名，选择 `fieldlab.qingyu-0.7.0.zip`，避免把作者源码、图鉴或外层目录当作 MOD。
- **提示缺少本机组件**：使用同版本游戏生成的 `BepInEx/interop` 文件夹。工具会读取其中的 DLL。
- **与其他包合用**：先单独启用本图，再按需加入其他作者的包。投放中心只用于调整默认内容或跨包投放。
- **更新或停用**：备份原环境，每个环境只启用一个青屿湾版本。若存档正使用包内物品，先回游戏处理这些物品再停用。

在下载目录查看文件摘要，和 [SHA256SUMS.txt](../SHA256SUMS.txt) 逐项比对：

```powershell
Get-FileHash -Algorithm SHA256 ./fieldlab.qingyu-0.7.0.zip
```
