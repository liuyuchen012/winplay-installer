# WinPlay 安装器

在小米澎湃 OS「PC 引擎 / WinPlay」上安装任意 Windows 软件的 Android 应用。
支持 exe / msi / zip 三种安装包：自动静默安装、引擎图形安装向导、便携版解压，并一键创建桌面快捷方式（含 Steam 快捷方式）。

用 .NET 10 (net10.0-android / MAUI 非 UI 部分) 编写，APK 约 20 MB。界面采用 [LiquidGlassUI](https://github.com/Wei-Zhang09/LiquidGlassUI) 同源设计 Token 的液态玻璃材质，并按 [ui-motion](https://github.com/linyi-ui/ui-motion-skill) 规范实现按压回弹、水滴标签、页面转场与列表错峰浮现。

![ic](assets/icon_preview.png)

---

## 背景 / 原理

小米平板（Pad 6S Pro / 7 / 8 Pro 等）澎湃 OS 内置「PC 引擎」(包名 `com.xiaomi.winplay`)，是系统级 Windows 兼容层：
**Wine (experimental wow64) + FEX-Emu (x86/x64 转译 ARM64) + DXVK**。桌面上的「WPS Office PC」「CAJViewer PC」、游戏中心的 PC 游戏都运行在它之上。

但官方只开放了游戏中心入口，普通用户无法安装自己的 exe。本工具通过逆向引擎 APK 找到并复用了它的两个内部能力：

- **启动任意 exe**：向 `com.xiaomi.winplay/.WineActivity` 发送带 `app_info` 的 Intent。该参数是小米私有 Parcelable `WinAppInfo`，本工具在自己的 APK 中声明了**同全限定名**的 `com.xiaomi.winplay.bean.WinAppInfo`（`WinAppInfo.cs`），按真实 `writeToParcel` 字节序（`String exePath → Int env.size → (key,value)* → Int isUnixPath`）逐字段写入，接收方引擎会用它自己的 CREATOR 正常解包。
- **引擎官方初始化入口**：`winplay://opensteam?appid=0&devmode=1` deep link 会引导引擎完成首启初始化、组件下载与 Wine 会话创建——这是最稳定的启动路径，本工具的「Steam 一键快捷方式」即路由到它。
- **桌面快捷方式**：`ShortcutManager.RequestPinShortcut` 的 `PersistableBundle` 不允许自定义 Parcelable，因此快捷方式只携带字符串参数，由应用内透明路由 Activity (`LaunchWinActivity`) 现场拼装 Intent 转发给引擎。
- **设备适配**：按运行时探测到的 WinPlay 数据目录、`drive_c`、Wine 可执行文件和目录属主选择配置，不依赖手工选机型。不同 Android 用户目录及常见 prefix 布局会自动尝试；日志同时记录机型、系统和引擎版本，便于诊断未初始化或不支持的布局。

## 功能

| 功能 | 说明 |
|---|---|
| ① 选择安装包 | SAF 文件选择，自动存入 `Download/`（引擎的 `D:\` 盘） |
| ② 自动安装（root 首选） | 自动嗅探安装器类型：**NSIS** (`/S`)、**MSI** (`msiexec /qn`)、未知兜底；安装前后 diff 容器内 exe 清单自动识别主程序；主程序路径带空格会自动创建无空格符号链接（解决引擎 `runNewApp` 截断 `C:\Program Files` 的 bug）；失败自动提示切 ③ |
| ③ 引擎图形安装向导 | 通过引擎 UI 会话弹出 Windows 安装向导，图形化点完即可（Inno Setup 等安装器的兼容路径） |
| ④ zip 便携版解压 | 用容器内的 7-Zip 解压到 `C:\apps\名称`，自动扫描主程序（如 VSCode） |
| ⑤⑥⑦ | 主程序路径、(手动)创建快捷方式、直接启动 |
| ⑧ 一键 Steam 快捷方式 | 零 root，路由到引擎官方 deep link，点击即启动 Steam |
| ⑨ 目录映射 | 给容器加 `E:` 及以后盘符，指向 SD 卡/U 盘任意目录（写入 wine 的 `dosdevices`，需 root） |
| ⑩ 应用管理（包管理器） | 「应用」页按 `apps.json` 管理 Wine 应用：一键运行、创建快捷方式、参数调整、**重新安装**（复用安装包）与**删除**（清理容器 C: 盘安装目录并移除记录）；支持「＋ 安装安装包」与「扫描容器应用」 |
| ⑪ 最近使用 | 自动记录启动过的程序，可一键再次启动、单条删除 |
| ⑫ Root 权限校验 | 启动时检测 root；未授权时全屏提示「软件不可用」，授权后可点击「重新检测」 |

## 程序清单（apps.json）

放置位置：`/sdcard/WinPlay/apps.json`（读不到时回退应用私有目录）。首次运行会自动生成带注释的示例文件。

```jsonc
{
  "debug": false,                 // true = 详细诊断日志（路径重写/盘符/Env/脚本全文）
  "autoScrollLog": true,          // 日志面板是否自动滚到底
  "defaultLang": "zh_CN.UTF-8",   // 玩日文游戏填 ja_JP.UTF-8
  "recentLimit": 20,              // 「最近使用」最多保留条数
  "iconScanLimit": 5,             // 自动扫描同目录 exe 提取图标时最多尝试几个
  "storageMode": "auto",          // auto = 有全盘权限直读、否则回退 root；direct；root

  "mounts": [
    { "drive": "E:", "android": "/storage/1A2B-3C4D/ROMs" }
  ],

  "apps": [
    { "name": "示例游戏", "exe": "D:\\Games\\Sample\\sample.exe" },
    { "name": "某会社游戏", "exe": "D:\\Games\\A\\boot.exe", "icon": "D:\\Games\\A\\game.exe" },
    { "name": "日文 Galgame", "exe": "E:\\gal\\game.exe", "args": "-windowed", "lang": "ja_JP.UTF-8" },
    { "name": "便携工具", "exe": "D:\\Tools\\tool.exe", "args": "-silent", "workdir": "D:\\Tools" },

    // 包管理器安装后会自动补上 installer / installerType / installDir / installedAt / updatedAt
    { "name": "7-Zip", "exe": "C:\\Program Files\\7-Zip\\7zFM.exe", "installer": "/sdcard/Download/7z-setup.exe", "installerType": "nsis", "installDir": "C:\\Program Files\\7-Zip" }
  ]
}
```

`installer`、`installerType`、`installDir`、`installedAt`、`updatedAt` 是包管理器使用的可选字段，旧 `apps.json` 不需要手写，应用会继续兼容。

取值优先级：

| 字段 | 缺省链 |
|---|---|
| 显示名 | `name` → 父目录名 → exe 文件名去扩展名（用于区分多个 `boot.exe`） |
| 工作目录 | `workdir` → **exe 所在文件夹** |
| 语言 | 项 `lang` → `defaultLang` → `zh_CN.UTF-8` |
| 图标 | `icon`（png/jpg，或某个带图标的 exe）→ exe 同目录 `icon.png`/`logo.png`/`cover.png` → 同目录 exe 自动提取 → 渐变图 + 名字首字 |

注意：

- 盘符从 `E:` 开始，`c:`（容器系统盘）与 `d:`（`/sdcard`）由引擎占用，配置里写了也会被忽略。
- 目录映射需要 root；无 root 时只做路径重写，不会新增盘符。
- **工作目录传给引擎用的 `WINPLAY_WORKDIR`/`PWD` 是从引擎接口反推的键名**。若实测游戏仍找不到自身文件，勾选应用页的「强制脚本方式运行」，改用 root 脚本 `cd` 到目录再启动，必定生效。
- 桌面快捷方式会带上工作目录与语言；但快捷方式 id 仍按创建时间生成，**修改名字或图标需要先长按删除旧快捷方式再重新创建**。

### 应用管理（包管理器）

底部「应用」页（原程序清单页）支持管理 Wine 容器内应用：

- **＋ 安装安装包**：选择 exe / msi / zip。可自动静默安装的走 NSIS/MSI 流程，zip 解压到 `C:\apps\名称`；需要图形向导的安装器会打开引擎安装向导，完成后点「扫描容器应用」登记。安装成功后自动把安装包路径、类型与安装目录写入 `apps.json`。
- **🔍 扫描容器应用**：扫描 `C:\` 下已安装的 exe（跳过 Windows 系统目录与卸载器/更新器），按目录登记为应用；已存在项只补充缺失的安装目录信息。
- **▶ 运行 / 快捷 / 参数**：与原来清单页一致，运行时会记录到「最近使用」。
- **↻ 重新安装**：复用记录的 `installer` 重新执行安装流程，保留应用参数、工作目录、语言与图标，并更新主程序路径。若安装包被移动/删除或扫描得到时没有记录安装包，会提示重新选择安装包。
- **🗑 删除**：删除容器 `C:` 盘内该应用的安装目录，并从 `apps.json` 与「最近使用」中移除记录。目录不在 `C:`（例如 `D:` 盘共享存储）或没有 root 时，只移除管理记录，不删除原文件；如果目录内检测到 `unins*.exe`/`uninstall*.exe`，对话框会额外提供「运行卸载器」入口。

### root 说明

② 自动静默安装、④ 便携解压需要 **root**（SukiSU / KernelSU），方式：以自动探测到的引擎数据目录属主（默认 uid `7100`）调用引擎自带的 `wine` 执行安装器（注入引擎的 `WINEPREFIX`、`LD_LIBRARY_PATH`、`WINEDLLPATH` 环境）。应用启动时会检测 root 并引导到 SukiSU Superuser 页授权。③⑤⑥⑦⑧ 不需要 root。

## 环境要求

- 小米平板（或任意集成 PC 引擎的 HyperOS 设备）—— 在 **Xiaomi Pad 8 Pro / HyperOS 4.0.0.31 内测** 实测通过
- 至少已解锁 Bootloader（需要 root 时）
- 编译：.NET 10 SDK + `maui-android` workload + JDK 21 + Android SDK 36

## 构建

> 本机没有 Android 编译环境？见 [搭建本机 Android 编译环境](BUILD-ENV.md)（含 4 件依赖的安装命令与常见报错对照）。

```bash
dotnet build -c Release
# 产物: bin/Release/net10.0-android/com.winplay.installer-Signed.apk
adb install -r bin/Release/net10.0-android/com.winplay.installer-Signed.apk
```

> 注意：修改源码后请 `rm -rf bin obj` 再构建（增量构建偶尔生成损坏的程序集存储，导致启动时 `UnsatisfiedLinkError`）；首次切换到固定签名 keystore 时旧版本签名不同，需要先 `adb uninstall com.winplay.installer` 一次，之后可覆盖安装。

### 版本与发布配置（config-build.json）

项目根目录的 [config-build.json](config-build.json) 控制 GitHub Actions 的构建版本与 Release 信息：

| 字段 | 说明 |
|---|---|
| `versionName` | Android `versionName`，也用于默认 tag / 标题 |
| `versionCode` | Android `versionCode`（正整数） |
| `prerelease` | 是否发布为预发布版本 |
| `draft` | 是否保存为草稿 |
| `releaseName` | Release 标题；省略时为 `WinPlay Installer v{versionName}` |
| `tagName` | Release tag；省略时为 `v{versionName}` |
| `releaseNotes` | 版本说明，字符串或字符串数组；构建发布时自动写入 Release 描述 |

修改 `config-build.json` 并推送到 `main` 即可触发对应版本、预发布标记与 Release 说明；构建信息（版本、commit、workflow run）也会自动附加到描述中。发布新版本时请同步递增 `versionName`、`versionCode` 及 `tagName`（或留空由 `versionName` 推导），避免与已有 Release tag 冲突。

### 固定签名

仓库不再使用 Actions cache 里的临时 debug keystore。CI 构建使用以下 GitHub Actions Secrets：

- `ANDROID_KEYSTORE_BASE64`
- `ANDROID_KEYSTORE_PASSWORD`
- `ANDROID_KEY_ALIAS`
- `ANDROID_KEY_PASSWORD`

本地构建可放置未入库的 `signing.props`（MSBuild 属性 `AndroidKeyStore` / `AndroidSigningKeyStore` / `AndroidSigningKeyAlias` / `AndroidSigningKeyPass` / `AndroidSigningStorePass`）以及 `signing/` 目录中的固定 keystore，项目会自动导入；请妥善备份 keystore 与密码。

Fork 仓库配置相同签名、生成独立 keystore、校验指纹、覆盖安装/签名冲突处理及跨分支用户数据无损迁移建议见 [Fork 仓库签名指南](FORK-SIGNING.md)。

## 使用示例（实测截图）

**Steam**（桌面快捷方式一键启动，引擎官方入口）：
![steam](assets/steam_running.png)

**VSCode 1.135.0 便携版**（④ zip 解压后运行——Electron 多进程在 Wine+FEX 下完整工作）：
![vscode](assets/vscode_running.png)

## 已知限制 / 排坑

- 引擎的 `runNewApp` 不处理带空格的路径（会把 `C:\Program Files` 截断为 `C:\Program`）——本工具已自动建无空格符号链接，手动路径请选无空格目录
- **Inno Setup（如 VSCode 安装器）**：引擎的 wow64+FEX 无法运行其 64 位引导器（报「该版本的计算机不支持」），请走 ③ 图形向导或 zip 便携版 ④
- 引擎冷启动前若存在残留 `wineserver`/`wine` 进程，会触发引擎自身的时序 NPE（`WineWindow.client_rect` null）导致启动崩溃——启动引擎前先 `pkill wine`（工具与 README 均已记录此坑）
- MIUI「桌面快捷方式」权限需要手动设为「始终允许」（设置 → 应用 → 其他权限 → 桌面快捷方式），重装应用后会重置
- 每次卸载重装 App，SukiSU 的 root 授权需要重新添加

## 声明 / License

工具仅调用小米官方引擎的既有接口，全部本地运行，仅供学习交流，请勿用于盗版软件分发。

[MIT License](LICENSE)

## 致谢

- FEX-Emu / Wine 转译层本身
- [LiquidGlassUI](https://github.com/Wei-Zhang09/LiquidGlassUI)（MIT）— 液态玻璃设计 Token 与组件语义，本项目在 .NET Android 中按同源参数移植实现
- [ui-motion](https://github.com/linyi-ui/ui-motion-skill)（MIT）— 交互动效规范（水滴导航、毛玻璃底栏、依次浮现、按压回弹等）
- 社区逆向资料与测试设备支持
