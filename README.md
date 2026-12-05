# PCL2 玄剑公会定制版

<img src="docs/images/icon.png" width="96" align="right" alt="PCL2 玄剑公会定制版图标">

**PCL2 Xuanjian Guild Edition** — 基于 [Plain Craft Launcher 2](https://github.com/Meloong-Git/PCL) 的第三方修改版，由玄剑公会主持、北域工作室 （Northland Studio）负责开发与维护。

本项目与龙腾猫跃及 PCL 官方项目**无关**。名称、版本标识与界面提示均已标明这是第三方修改版。

| | |
| --- | --- |
| 当前版本 | `v3.1.0`（正式版） |
| 官网 | <https://xuanjian.top> |
| 下载 | [Releases](https://github.com/northland-studio/PCL2-XuanjianEdition/releases) |
| 产物 | `PCL2-XuanjianEdition.exe`（需连同同目录 DLL 一起使用） |
| 运行环境 | Windows 10 / 11，.NET Framework 4.8 |

---

## 界面一览

**启动页**——左侧是原版启动流程，右侧常驻公会卡片（账号概览与在线人数、更新提醒、玄剑姬、最新投影）：

![启动页](docs/images/launch.png)

**「玄剑」一级页面**——账号 / 玄剑姬 / 投影库三个子页：

![账号](docs/images/guild-account.png)

![玄剑姬](docs/images/guild-ask.png)

![投影库](docs/images/guild-projection.png)

**未登录时的门禁**——登录前只显示登录引导，登录后解锁下载、启动与公会功能：

![登录门禁](docs/images/login-gate.png)

**自定义下载源**——内置源含公会自建 CDN，可排序、启停、测试：

![下载源](docs/images/download-source.png)

启动画面与程序图标使用公会主题（蓝色六边体 + 黄金剑角标）：

<img src="docs/images/splash.png" width="160" alt="开屏图标">

---

## 这是什么

上游 2.99.0.0 关闭了 Minecraft 原版游戏与整合包的下载功能。本分支恢复了下载能力，并在此基础上围绕公会日常使用做了定制。

### 恢复与修补

- **恢复原版游戏下载**：与 2.98 及更早版本一致，可正常获取版本列表、安装任意版本
- **恢复整合包安装**：整合包页可从清单地址拉取并安装
- **可配置的自定义下载源**：内置 Mojang 官方、BMCLAPI 与公会 CDN（`XuanjianAPI`）三个源，支持增删、排序、启停与测试
- **正版登录**：内置自建的微软应用 Client ID，支持使用正版账号登录

### 公会定制

- **玄剑账号登录**：使用公会网站（xuanjian.top）账号，在浏览器内完成 OAuth 2.0（PKCE）授权，令牌以 Windows DPAPI 加密存放于本机
- **未登录门禁**：未登录时启动器只显示登录引导层，无法进入主界面；登录后解锁下载、启动与公会功能
- **「玄剑」一级页面**：顶部导航新增「玄剑」，左侧为三个子页
  - **账号**：昵称、游戏 ID、当前头衔、累计贡献点、成员状态、任务进度（进行中 / 已完成 / 可领取）、启动器与游戏内在线人数、更新提醒
  - **玄剑姬**：公会知识库问答，回答附带来源词条，可直接跳转官网
  - **投影库**：搜索与下载公会投影（`.litematic`），按当前所选版本的版本隔离目录落盘
- **启动页公会卡片**：启动页右侧常驻账号概览、在线人数、更新提醒、玄剑姬与最新 4 个投影
- **更新红点**：公告、日报、决策与 Wiki 有更新时，「玄剑」导航项标题显示未读数，如「玄剑（8）」
- **品牌化**：窗口标题、程序图标、开屏画面、导航字标（`PCL-XJE`）、界面主色（`#004AAD`）与关于页署名均按公会定制

### 相对上游的行为差异

| 功能 | 上游 2.99.0.0 | 本项目 |
| --- | --- | --- |
| 原版游戏下载 | 关闭 | 恢复 |
| 整合包安装 | 关闭 | 恢复 |
| 下载源 | 写死 Mojang / BMCLAPI | 可增删排序，内置公会 CDN |
| 正版登录 | 需自行申请 Client ID | 已内置 |
| 主题切换 | 赞助解锁 | 移除入口，仅保留不透明度与背景自定义 |
| 百宝箱 | 未提供 | 已移除（保留「你知道吗」提示文本） |
| 更新检查、联网公告 | 有 | 不包含（开源实现中未提供） |
| 公会账号 / 玄剑页 | 无 | 有，且未登录不可用 |
| 界面主色 | PCL 默认蓝 | 公会蓝 `#004AAD` |

---

## 使用

### 直接使用

从 [Releases](https://github.com/northland-studio/PCL2-XuanjianEdition/releases) 或 GitHub Actions 的 Artifacts 下载编译产物，解压后运行 `PCL2-XuanjianEdition.exe`。

> 请将整个文件夹一起使用，`exe` 依赖同目录下的 `MeloongCore.dll`、`PCLCS.dll` 等文件。

**建议**：把启动器放在单独文件夹，不要与其他版本的 PCL 混放。各版本的设置共用注册表路径 `HKCU\Software\PCLDebug`，混放容易互相覆盖。

### 登录玄剑账号

首次启动会显示登录引导层，点击「登录玄剑账号」后会在默认浏览器中打开公会网站的授权页，点击「同意授权」后自动回到启动器。

- 授权地址：`https://xuanjian.top/api/oauth/authorize`
- 回调地址：`http://127.0.0.1:17666/oauth/callback`（本机回环，固定端口，需 PKCE S256）
- 申请权限：`read:user`、`read:member`、`cdn:read`
- 令牌存放：`%APPDATA%\PCL\guild-auth.dat`，使用 Windows DPAPI（当前用户）加密，其他用户无法读取
- 令牌续期：访问令牌默认 2 小时，过期前自动用刷新令牌静默续期；断网时保留 7 天宽限
- 退出登录：「玄剑 → 账号 → 退出登录」，会同时撤销服务端令牌

### 切换下载源

「下载 → 自定义下载源」中可以：

- 三个内置源：`Mojang 官方源`、`XuanjianAPI`（`https://mc-cdn.xuanjian.top`）、`BMCLAPI`
- 添加自定义源：填写名称与根地址
- 调整顺序：列表顺序即优先级，靠前的源会先被尝试
- 启停源：取消勾选即可临时停用（内置源不可删除）
- 测试源：拉取第一个启用源的版本清单，报告耗时与版本数

版本列表加载完成后，若来源不是 Mojang 官方源，页面顶部会提示当前解析自哪个源。

#### 自定义源的目录约定

内置源（BMCLAPI）与自定义源采用**不同的解析模型**：

- **内置源**：按域名替换，`https://piston-data.mojang.com/...` → `https://bmclapi2.bangbang93.com/...`
- **自定义源**：只提供版本清单，其余地址**沿用清单与版本 JSON 中携带的原始 URL**

因此自定义源需要满足：

1. 版本清单可访问，地址为 `{根地址}/mc/game/version_manifest_v2.json`
   （取不到时会回退 `version_manifest.json`；也可直接填写完整的 `.json` 地址）
2. 清单中 `versions[].url` 指向的版本 JSON 可访问
3. 版本 JSON 中的 `downloads.client.url`、`libraries[].downloads.artifact.url`、`assetIndex.url` 等地址**指向该 CDN 自身**

满足以上条件时，整个下载链路（版本 JSON → 客户端 → 库文件 → 资源文件）会全部走该 CDN。

### 公会投影下载到哪

投影文件按「当前所选启动版本」的版本隔离设置落盘：

- 该版本启用了版本隔离 → `versions\<版本名>\schematics\`
- 未启用版本隔离 → `.minecraft\schematics\`

与 mod、存档的存放策略保持一致，请在「版本设置 → 高级 → 版本隔离」中确认当前状态。版本隔离的判定沿用上游逻辑（该版本存在 `mods` 或 `saves` 目录时自动开启）。

### 公会整合包

「下载 → 公会整合包」默认指向公会 CDN 上的整合包清单：

```
https://mc-cdn.xuanjian.top/mods/packs/index.json
```

可在该页修改清单地址（需以 `http://` 或 `https://` 开头），支持任意符合上游格式的清单。

---

## 构建

### 环境要求

- Windows 10 / 11
- [.NET SDK](https://dotnet.microsoft.com/download)（用于还原 `PCLCS` 的 NuGet 依赖）
- [Visual Studio 2022 Build Tools](https://visualstudio.microsoft.com/downloads/) 或 Visual Studio，需包含：
  - **.NET 桌面开发**工作负载
  - **.NET Framework 4.8 目标包**与 **.NET Framework 4.8 SDK**

> 仅安装 .NET SDK 是不够的：主工程是 `.vbproj`（.NET Framework 4.8 + WPF），需要 Build Tools 提供的 MSBuild 与 VB 编译器。

### 构建步骤

```powershell
# 1. 拉取子模块（MeloongCore 是必需的依赖）
git submodule update --init --recursive

# 2. 还原 NuGet 包
dotnet restore PCLCS\PCLCS.csproj

# 3. 编译
msbuild "Plain Craft Launcher 2\Plain Craft Launcher 2.vbproj" -p:Configuration=Release
```

产物位于 `Plain Craft Launcher 2\bin\PCL2-XuanjianEdition.exe`。

> 编译失败并提示文件被占用时，请先关闭正在运行的 `PCL2-XuanjianEdition.exe`。

### 通过 GitHub Actions 构建

`.github/workflows/build.yml` 会在推送 `main` 分支、推送 `v*` 标签或手动触发时构建 Debug 与 Release 两个配置：

- `XuanjianEdition-<配置>`：单个 exe
- `full-<配置>`：含依赖 DLL 与 `Resources` 的完整目录，用于本地冒烟测试

### 发布

推送形如 `v3.1.0` 的标签会自动构建并创建 GitHub Release：

- 正式版（标签**无后缀**，如 `v3.1.0`）：标题 `PCL2 Xuanjian Guild Edition v3.1.0（正式版）`，标记为 Latest，`prerelease=false`
- 预发布（标签带 `-alpha` / `-beta` / `-rc`，如 `v3.2.0-beta1`）：标题括号写频道，`prerelease=true`，不计入 Latest
- 附件：`PCL2-XuanjianEdition.exe`

```bash
git tag v3.1.0 && git push origin v3.1.0
```

---

## 项目结构

```
Plain Craft Launcher 2/
├── Images/
│   ├── icon.ico                  程序图标（多尺寸：256/128/64/48/32/24/16）
│   ├── Splash.png                开屏画面（256×256）
│   └── Heads/Logo.png            关于页与资源包用的标志
├── Modules/
│   ├── Guild/
│   │   ├── ModGuild.vb           公会账号：OAuth PKCE、DPAPI 令牌、续期、心跳、API 封装
│   │   ├── ModGuildUi.vb         未登录遮挡层与导航红点
│   │   └── ModGuildData.vb       账号概览、更新提醒、投影库的数据读取与下载
│   ├── Minecraft/
│   │   ├── DlSourceRule.vb       单个下载源的规则定义
│   │   ├── DlSourceRegistry.vb   内置源（Mojang 官方、XuanjianAPI、BMCLAPI）
│   │   ├── DlSourceConfig.vb     下载源配置的读写与解析
│   │   ├── ModDownload.vb        下载逻辑与源调度
│   │   ├── ModPackList.vb        整合包清单与安装
│   │   └── ...
│   └── ModSecret.vb              版本信息、请求头、主题色、正版登录 Client ID
├── Pages/
│   ├── PageGuild/                玄剑一级页：左栏 + 账号 / 玄剑姬 / 投影库
│   ├── PageLaunch/PageLaunchRight 启动页右侧的公会卡片
│   ├── PageDownload/
│   │   ├── PageDownloadSource.xaml  自定义下载源配置页面
│   │   ├── PageDownloadGuildPack.xaml 公会整合包页面
│   │   └── PageDownloadInstall.xaml 原版游戏下载页
│   ├── PageOther/PageOtherAbout.xaml 关于与鸣谢（含公会与北域工作室署名）
│   └── ...
└── FormMain.xaml                 顶部导航、窗口标题与一级页切换
```

服务端对应实现位于公会网站仓库（不在本仓库）：`routes/launcher-api.js`（`/api/launcher/profile|heartbeat|sync|ask`）与 `routes/oauth.js`（授权、令牌、撤销、会员判定）。

---

## 已知限制

- **必须登录才能使用**：未登录时主界面被遮挡层覆盖，这是有意为之的设计（公会 CDN 与公会功能仅对成员开放）。
- **自定义源的版本数量**：自定义源不校验版本数量，只要求版本列表非空。若源返回了错误页面但被解析为合法 JSON，可能显示异常的空列表。
- **部分镜像的防盗链**：项目已移除向所有请求附加的伪造 `Referer`，但如果镜像方另有 UA 或 IP 限制，仍可能返回 403。
- **更新检查与联网公告**：上游这两部分依赖未公开的实现，本项目不包含。启动器不会自动更新。
- **主题切换**：为遵守上游的许可要求（界面主要色相应保持蓝色），移除了主题切换入口。
- **玄剑姬依赖服务端**：问答由公会网站提供，服务端模型额度用尽时会返回「额度不足」提示，客户端会转换为可读文案。
- **开屏图标缩放**：WPF 的 `SplashScreen` 不接受尺寸参数，256 图像在 125% 缩放下会轻微模糊。
- **仅 Windows**：工程为 .NET Framework 4.8 + WPF，不提供跨平台构建。

---

## 许可证与致谢

本项目是 **Plain Craft Launcher 2** 的修改版本，遵循上游的 [PCL 分发有限许可](./LICENCE) 与《PCL 存储库合理使用指南》。

- 修改内容以「PCL」开头命名（`PCL2-XuanjianEdition`），并标注为第三方修改
- 保留作者龙腾猫跃的署名、赞助链接与正版游戏劝导
- 本项目开源，继续使用同一许可文件

**原始项目**：[Meloong-Git/PCL](https://github.com/Meloong-Git/PCL)　|　**PCL 下载**：[meloong.com/pcl](https://meloong.com/pcl)　|　**赞助作者**：[爱发电](https://meloong.com/afd/a/LTCat)

依赖 [MeloongCore](https://github.com/Meloong-Git/MeloongCore)（子模块）、[PCLCS](PCLCS/) 及各第三方库，版权归原作者所有。

本项目由 **玄剑公会** 主持开发、**北域工作室（Northland Studio）** 负责开发实现，公会官网 <https://xuanjian.top>，工作室主页 <https://github.com/northland-studio>。

---

## 注意

- 本项目的编译产物**未提供官方支持**，遇到问题请在本仓库提 issue，不要打扰 PCL 原作者
- 请支持正版游戏，通过本启动器使用正版账号登录需拥有有效的 Minecraft: Java Edition 授权
- 下载功能仅提供获取渠道，不构成对游戏本体的任何授权
