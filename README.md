# 威海 · 青屿湾 ｜ Qingyu Bay

[**下载地图 0.7.0 · ZIP（230 MiB）**](https://github.com/PrivateLiang/rf4-qingyu-bay/releases/download/v0.7.0/fieldlab.qingyu-0.7.0.zip)　·　[在线读钓场手记](docs/GUIDE.md)　·　[下载交互图鉴 · HTML（57 MiB）](https://github.com/PrivateLiang/rf4-qingyu-bay/releases/download/v0.7.0/Qingyu-Bay-Field-Guide-0.7.0.html)　·　[作者工程](docs/AUTHORING.md)

> 个人可免费游玩，也可出于非商业目的学习和本地修改。**商业使用须事先取得作者明确的书面同意。** [使用许可与授权申请](LICENSE.md)

![青屿港的海草房、红白灯塔和小艇泊位](docs/images/Qingyu.png)

在胶东半岛东端的虚构海湾，从北栈桥向外抛一枚亮片，或沿松林下的海滨路去西边的渔排。想试试深水，就在东泊位登上「青屿号」，穿过礁石驶向鲅鱼沟。

这是一张为 **RF4 单机环境**制作的独立水域。13 处钓区里混栖着 18 种新鱼和 8 种原有鱼，港口有 6 处店铺与服务点，天气按 168 小时循环。地图、鱼、渔具、食品、车船和默认投放均在同一个包里。

## 安装

> **先看版本：** Windows x64，RF4 `4.0.25034`，[RF4 Hub](https://github.com/OpenFisherCommunity/RF4_HUB/releases) 需包含 [独立地图支持](https://github.com/OpenFisherCommunity/RF4_HUB/pull/3)，[OFCM](https://github.com/OpenFisherCommunity/OFCM/releases) 客户端和增强服务端均选 **API 0.9.0**。Hub v0.4.3 和只支持 0.8.0 的环境无法加载本图。遇到版本缺口，见[版本与安装说明](docs/INSTALL.md)。

1. 下载上方 `fieldlab.qingyu-0.7.0.zip`，保持压缩状态。GitHub 自动附带的 `Source code` 是作者工程。
2. 在 Hub 新建增强环境或编辑已有环境，开启双端增强。在选择 MOD 时点「导入本地包」，选中这个 ZIP，勾选「威海 · 青屿湾」。
3. 点「检查并预览」，确认两端匹配后创建或应用。启动单机环境，在选图页直接进入 **威海 · 青屿湾**，1 级免费。

## 第一次到港

| 北栈桥出发 | 沿海滨路向西 |
| :--- | :--- |
| ![青屿港栈桥与店面](docs/images/Landing.png) | ![松林渔排外的礁岛](docs/images/Pine.png) |
| 往管理中心买一张海图，按 `M` 看等深线。到渔具社挑轻型路亚，在桩脚试一试许氏平鲉。 | 骑四轮摩托到松林角，把沙蚕轻拖过沙砾底。想找星康吉鳗，可等天黑后驾船去东碛。 |

靠近小艇或四轮摩托按 `E` 驾驶，`W/S` 进退，`A/D` 转向，空格减速，停稳后按 `E` 离座。想换地方，直接选任一已解锁水域，等级和旅费按目的地计算。

[钓场手记](docs/GUIDE.md)列出了每种新鱼的习性和重量档位。下载上方 HTML，用浏览器打开即可离线试探水深，查看时段、航线和配装，列一张出海购物清单。

## 给服主和作者

- **默认投放**：启用本包即可用本图的鱼群与各家店铺库存。要引入另一个作者的鱼包或竿包，在增强服务端的「投放管理中心」选择来源，再指定钓区或具体柜台。海水、淡水由管理员判断。
- **作者工程**：[从数据到地图](docs/AUTHORING.md)解释了配置、Unity 烘焙和发布校验。仅调整数值时可直接用发行包恢复资源。地图标识为 `fieldlab.qingyu`，水域键为 `level_qingyu_bay`。
- **下载核对**：[SHA256SUMS.txt](SHA256SUMS.txt) 对应本版地图和图鉴。运行包里只有 `mod.json`、两份内容声明和两份资源包。游戏、Hub、OFCM 及本机运行组件由玩家另行准备。

[报告问题](https://github.com/PrivateLiang/rf4-qingyu-bay/issues)时请写明游戏版本、Hub 版本、双端 API、所在钓区和复现步骤。截图请遮住昵称、聊天和本机路径。
