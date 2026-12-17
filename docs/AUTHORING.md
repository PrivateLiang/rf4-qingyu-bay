# 作者工程：怎样做一张独立水域

[地图首页](../README.md) · [安装与版本](INSTALL.md) · [本版 OFCM 水域约定](https://github.com/OpenFisherCommunity/OFCM/blob/e1e706263caa40eddc878bf2f0e8061f48f6c7af/docs/INDEPENDENT_WATERS.md)

> 商用本工程、修改版或其中的原创代码、数据和美术素材，须事先取得作者明确的书面同意。详见[使用许可与授权申请](../LICENSE.md)。

**只想玩？** [下载运行包](https://github.com/PrivateLiang/rf4-qingyu-bay/releases/download/v0.7.0/fieldlab.qingyu-0.7.0.zip)，用 Hub 导入即可。下面的步骤供读代码、改数据或重新烘焙的人使用。

青屿湾是虚构的胶东海湾。港区以石墙草顶的海草房、红白灯塔和栈桥为地标。场景、海图、水深和钓区使用同一份坐标定义。`level_qingyu_bay` 同时是选图目的地和服务端水域标识；角色位置、天气与渔获地点都归本图。

沿着 [mod.json](../mod.json) 的 `contentFiles`，可以找到 [物品表](../content/tackle.json) 和 [水域表](../content/island.json)。它们是 [pack.py](../authoring/pack.py) 的输出。运行时由 OFCM 负责注册、场景装配、交互、存档与投放，包内只交付数据和美术。`authoring/Editor` 中的 C# 在制作阶段使用。

## 用发行资源重建 ZIP

在 v0.7.0 的源码根目录运行，使用 Python 3.11 或更高版本。示例中地图 ZIP 放在项目的上一级目录。

```powershell
python -B tools/restore_assets.py ../fieldlab.qingyu-0.7.0.zip
python -B authoring/pack.py
python -B authoring/pack.py --check
```

恢复工具先按 [SHA256SUMS.txt](../SHA256SUMS.txt) 校验下载文件，再按 [bake.json](../authoring/bake.json) 校验两个资源。保留原配置时，`dist/` 中新 ZIP 的 SHA-256 应与发布值相同。做第一个小实验时，可以只修改 `island.json` 里一种鱼的 `rainFactor`，再执行后两条命令，比较生成的水域表。

## 从哪改

| 想改的内容 | 作者文件 | 需要重烘焙 |
| --- | --- | --- |
| 水色、透光与反光 | [island.json](../authoring/island.json) 中的 `optics` | 调数值可直接打包 |
| 温度、风、降雨、鱼的体重档位、活跃度和吃饵偏好 | [island.json](../authoring/island.json) | 调数值可直接打包 |
| 船位、码头、钓区边界、陆地与水深 | [water.json](../authoring/water.json) | 是。只改钓区鱼种权重可直接打包 |
| 商品价格、用途、配套线杯、店铺与饵谱 | [tackle.json](../authoring/tackle.json) | 已有素材可直接引用 |
| 鱼体外观、建筑、车船、纸图、预览模型 | 鱼种的 art 字段、[美术脚本](../authoring/Editor)、[原画](../authoring/Biome)和着色器 | 是 |
| 图鉴钓点、航线与组合清单 | [routes.json](../authoring/guide/routes.json)、[loadouts.json](../authoring/guide/loadouts.json)、[页面](../authoring/guide/page.html) | 重建图鉴即可 |

## 重建场景和图鉴

需要 Windows 版 Unity 2022.3.62f3c1、Windows 构建支持、D3D11，以及 OFCM 0.9.0 的作者工具。`$sdk` 可指向 [OFCM 源码中的 sdk 目录](https://github.com/OpenFisherCommunity/OFCM/tree/e1e706263caa40eddc878bf2f0e8061f48f6c7af/sdk)。确认包含 `unity/Editor` 和 `unity/Shared`。新工程会放在临时目录，输出写回作者工程。

```powershell
$sdk = Read-Host 'OFCM SDK 解压目录'
$unity = Read-Host 'Unity 编辑器可执行文件的完整路径'
$project = Join-Path $env:TEMP ('Qingyu-' + [Guid]::NewGuid().ToString('N'))
python -B authoring/build_art.py $unity $project --sdk $sdk
python -B authoring/pack.py --check
python -B authoring/atlas.py
```

完整烘焙会重建 `authoring/gallery` 的图鉴插图和两份资源包，Unity 重烘焙后摘要可能改变。`--check` 使用本次生成的资源核对源数据和运行包。离线手记输出在 `dist/`。

可以用配套作者 SDK 对照双端声明。以下示例使用空目录，`$sdk` 指向**含 bin 的 SDK 发行包**。

```powershell
$inspect = Join-Path $env:TEMP ('QingyuCheck-' + [Guid]::NewGuid().ToString('N'))
Expand-Archive -LiteralPath ./dist/fieldlab.qingyu-0.7.0.zip -DestinationPath (Join-Path $inspect 'fieldlab.qingyu')
& "$sdk/bin/ofcm-dev.exe" validate $inspect --game-version 4.0.25034 --json
```

## 核对边界

- `waters` 应有本包的一张图、13 个钓区、168 小时天气、26 种鱼、6 个柜台和 2 个载具。18 种扩展鱼和 8 种原生鱼共用水深、时段和天气筛选。模型、商品名、图标和存档都按各自的物品或鱼种标识关联。
- 管理中心只卖本图纸图。渔具社、小灶、绳网行和管理中心分别有 47、9、11、1 件商品。另有 5 个线杯随轮交付。海堤维修铺和鱼市是服务入口，价格和结算由服务端处理。
- 新装备先挑能承载所需动作的客户端类型，再声明槽位、装配、预览、使用效果和商店。新增一种动作要在 OFCM 里接通客户端与服务端并补测试，之后内容包才能引用它。例子见食品的 `consumable.v1`、材料的 `craft.part.v1`。载具由场景提供外形、轮心、舵把、座位和灯标记，客户端通用适配器绑定驾驶组件。
- 跨图复测时优先看当前位置、出发地按钮、天气、柜台、导航图和下车位置。从青屿湾直达埃尔克湖，再由埃尔克湖直达青屿湾，核对鱼护、纸图归属和结算次数。另做一次在湾内正常退出再登录的检查。
