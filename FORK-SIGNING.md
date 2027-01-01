# Fork 仓库签名指南

本仓库发布的 APK 使用固定 keystore 签名（不再是 Actions 临时 debug 签名）。Android 只允许**相同签名证书**的新 APK 覆盖安装；因此 Fork 仓库需要根据自己的目标选择签名方案：

| 方案 | 适用场景 | 与官方 APK 的关系 |
|---|---|---|
| A. 复用官方固定签名（推荐用于需要无损互刷的分支） | 获得上游维护者明确授权、需要让用户直接从官方版覆盖升级到 Fork 版 | 签名一致，可覆盖安装（`versionCode` 不能低于已安装版本） |
| B. 使用自己的固定签名 | 独立 Fork、二次开发、未获官方签名授权 | 签名不同，首次安装前必须卸载官方版一次（会清空应用私有数据，需按下方流程备份迁移） |

> 官方签名密钥属于敏感凭据，**不会也不应该提交到仓库**。未获授权请不要索要或传播官方 keystore；独立 Fork 请使用方案 B，或修改 `WinPlayInstaller.csproj` 中的 `ApplicationId` 与官方版并存。

## 官方 APK 签名信息（公开校验值）

以下信息可由发布 APK 直接验证，可安全写入文档：

- 证书 DN：`CN=WinPlay Installer, O=WinPlay, C=CN`
- 证书 SHA-256：`792a8693c140b17566ecec51a84ae7ee578d03c5fb20b5da4b6b6f10e93b73a8`

## 推荐版：保证用户数据在各分支之间完整、安全转换

如果希望用户可以在官方版、主分支与各个 Fork 分支之间来回切换而不丢数据，按以下约定执行。

### 1. 需要无损互刷的分支必须满足的兼容条件

以下条件缺一不可：

| 条件 | 要求 | 不满足的后果 |
|---|---|---|
| `ApplicationId` | 所有互刷分支都保持 `com.winplay.installer` | 包名不同会被系统视为另一个应用，数据不共享 |
| 签名证书 | 所有互刷分支使用**同一 keystore**（推荐的官方签名，或由可信分支组统一维护的共享 keystore） | 签名不同无法覆盖安装，必须卸载旧版 |
| `versionCode` | 所有分支的发版号**全局单调递增**，不能只在本分支内递增 | 切到 `versionCode` 更低的分支会被系统拒绝（`INSTALL_FAILED_VERSION_DOWNGRADE`） |
| 数据格式 | `apps.json` 只能做向后兼容的字段扩展，不能删除/重命名已有字段 | 从新分支切回旧分支时，旧分支可能丢掉新字段 |

推荐的分支模型：

- **稳定版 / 预发布版 / 可信 Fork**：共用官方固定签名，发布前统一协调 `versionCode`，用户可直接覆盖升级，应用私有数据与 `/sdcard/WinPlay` 都会保留；
- **独立实验分支**：如果坚持使用自己的 keystore，必须视为“另一个签名体系”，在 Release 说明中明确首次切换需要备份、卸载、迁移；不建议让普通用户把不同 keystore 的分支当作可直接互刷的版本；
- **不建议每个分支各自生成一份 keystore**：那样所有跨分支切换都会触发签名冲突，既无法保证数据，也会频繁要求用户卸载。

### 2. 本应用的用户数据实际存放在哪里

切换前先分清哪些数据卸载后会保留、哪些会丢失：

| 数据 | 路径 | 卸载后是否保留 | 说明 |
|---|---|---|---|
| 应用清单、全局设置、盘符映射 | `/sdcard/WinPlay/apps.json` | 保留 | 首选且主要的数据文件，位于共享存储 |
| 最近使用记录 | `/sdcard/WinPlay/recent.json` | 保留 | 首选位置；但若 `/sdcard/WinPlay` 不可写，会自动回退到私有目录 |
| 图标缓存 | `/sdcard/WinPlay/icons/cache/` | 保留（可重建） | 非关键数据，丢失会自动重新提取 |
| 清单私有回退 | `/data/user/0/com.winplay.installer/files/apps.json` | **卸载即删除** | `/sdcard/WinPlay` 不可写时使用 |
| 最近使用私有回退 | `/data/user/0/com.winplay.installer/files/recent.json` | **卸载即删除** | 当前设备上很常见，切换前务必检查并备份 |
| Wine 容器与已安装游戏 | `/data/user/0/com.xiaomi.winplay/files/`、D: 映射的外部目录 | 不随安装器卸载删除 | 属于 WinPlay 引擎/共享存储数据；卸载安装器不会清理它们 |
| 桌面快捷方式 | 系统桌面 | 可能被系统移除 | 重装后通过应用页重新创建 |
| SukiSU / KernelSU 授权 | root 管理器 | 需重新授权 | 卸载重装后系统 UID 变化，需在 root 管理器中重新授予 |

实际路径可在应用内确认：

- **应用页**顶部「包数据库」；
- **最近页**顶部「记录文件」。

如果「记录文件」显示 `/data/user/0/com.winplay.installer/files/recent.json`，说明已经回退到私有目录，跨签名切换前**必须**执行下面的私有文件备份/恢复；如果只显示 `/sdcard/WinPlay/recent.json`，卸载通常不会删除该文件。

> 不要依赖系统云备份/换机助手来跨签名恢复：不同签名或不同安装来源可能无法恢复应用私有数据。重要数据请按下面步骤手动备份。

### 3. 用户跨签名分支切换的标准流程

仅当新旧版本签名不同（例如官方版 ↔ 自签名 Fork，或两个不同 keystore 的 Fork）时才需要卸载；同签名且 `versionCode` 不降级时直接 `adb install -r` 即可。

**步骤 1：切换前检查并备份**

先尽量在应用内确认数据已写入 `/sdcard/WinPlay`，然后把私有回退文件和安全备份目录复制到共享存储：

```bash
adb shell su -c 'mkdir -p /sdcard/WinPlay/backup/private && if [ -d /data/user/0/com.winplay.installer/files ]; then cp -af /data/user/0/com.winplay.installer/files/. /sdcard/WinPlay/backup/private/; fi'
```

再把整个 `/sdcard/WinPlay` 打包到 Download 并拉到电脑/云端（即使卸载通常保留共享存储，也建议留一份外部备份）：

```bash
adb shell su -c 'tar -cf /sdcard/Download/WinPlay-backup.tar -C /sdcard WinPlay'
adb pull /sdcard/Download/WinPlay-backup.tar .
```

如果有需要留存的日志或问题现场，先在「日志」页导出日志；备份包含本机路径等隐私信息，不要上传到公开 Issue。

**步骤 2：卸载旧版本并安装新分支 APK**

```bash
adb uninstall com.winplay.installer
adb install com.winplay.installer-Signed.apk
```

始终只安装带 `-Signed` 的 APK。

**步骤 3：恢复数据**

检查 `/sdcard/WinPlay/apps.json` 是否存在；如果共享存储被清理过，先恢复 tar：

```bash
adb push WinPlay-backup.tar /sdcard/Download/
adb shell su -c 'tar -xf /sdcard/Download/WinPlay-backup.tar -C /sdcard'
```

如果之前备份过私有回退文件，先启动一次新版本让系统创建应用数据目录（若目录已存在可跳过），然后**强制停止**，再恢复并修正属主/SELinux 上下文：

```bash
adb shell am force-stop com.winplay.installer
adb shell su -c 'mkdir -p /data/user/0/com.winplay.installer/files && cp -af /sdcard/WinPlay/backup/private/. /data/user/0/com.winplay.installer/files/ && chown -R $(stat -c %u:%g /data/user/0/com.winplay.installer) /data/user/0/com.winplay.installer/files && restorecon -R /data/user/0/com.winplay.installer/files'
```

然后启动应用，确认应用列表、盘符映射、最近使用记录都在；最后按提示重新授予 root 权限并重建需要的桌面快捷方式。若 `restorecon` 在个别 ROM 上不存在，可忽略该条，但 `chown` 必须执行，否则应用无权读取恢复的文件。

### 4. 分支维护者发布前检查清单

- [ ] 本次发布是否保持 `ApplicationId=com.winplay.installer`？
- [ ] 是否明确本次 APK 的签名归属（官方签名 / 共享 Fork 签名 / 独立签名），并在 Release 说明中告知用户能否直接覆盖升级？
- [ ] `versionCode` 是否高于所有支持平滑升级的既有分支版本？不要只在本分支内比较；
- [ ] 是否验证过 `apksigner verify --print-certs` 指纹符合预期？
- [ ] 若改动过 `apps.json` 字段：是否只新增可选字段、保持旧字段兼容？是否提醒用户“新分支保存后切回旧分支可能丢弃新字段”，并要求先备份？
- [ ] 是否确认数据优先落盘到 `/sdcard/WinPlay/apps.json` 与 `/sdcard/WinPlay/recent.json`，且测试过卸载/重装后仍可恢复？
- [ ] 是否在 Release 说明中写明签名变更/需要卸载重装的提示，并提醒备份 `/sdcard/WinPlay` 与私有回退文件？

> 最安全、最省事的结论：**让需要互刷的分支共用同一签名（官方签名或统一维护的共享签名）和同一包名，并统一协调 `versionCode`**。做不到共签时，严格按上面的备份/卸载/恢复流程执行，绝不直接让用户卸载后裸装。

## 一、在 Fork 仓库配置 Actions Secrets

GitHub Actions 的 Secrets 不会随 Fork 复制，Fork 仓库必须单独配置。进入 Fork 仓库：

**Settings → Secrets and variables → Actions → New repository secret**

依次添加以下 4 个 Secret（名称必须完全一致）：

| Secret 名称 | 内容 |
|---|---|
| `ANDROID_KEYSTORE_BASE64` | keystore 文件内容的单行 Base64 |
| `ANDROID_KEYSTORE_PASSWORD` | keystore 的 store password |
| `ANDROID_KEY_ALIAS` | 签名密钥 alias |
| `ANDROID_KEY_PASSWORD` | 签名密钥的 key password |

缺少任意一项时，`.github/workflows/build-apk.yml` 会直接失败并列出缺失项。

也可以使用 GitHub CLI（在 Fork 仓库目录执行）：

```bash
gh secret set ANDROID_KEYSTORE_BASE64 < keystore.b64
gh secret set ANDROID_KEYSTORE_PASSWORD
gh secret set ANDROID_KEY_ALIAS
gh secret set ANDROID_KEY_PASSWORD
```

PowerShell 不支持 `<` 重定向，可改用：

```powershell
Get-Content .\keystore.b64 -Raw | gh secret set ANDROID_KEYSTORE_BASE64
gh secret set ANDROID_KEYSTORE_PASSWORD
gh secret set ANDROID_KEY_ALIAS
gh secret set ANDROID_KEY_PASSWORD
```

> 上传完成后删除本地的 `keystore.b64`。`.gitignore` 已忽略 `*.b64`、`signing/` 与 `signing.props`，但仍请用 `git status` 确认没有敏感文件进入提交。

Fork 仓库还需要：

1. 在 **Actions** 页启用 Fork 的工作流；
2. 若希望推送 `main` 时自动创建 Release/tag，在 **Settings → Actions → General → Workflow permissions** 中允许 **Read and write permissions**（或在 Fork 中移除发布 Release 的步骤，仅保留 Artifact 上传）；
3. 每次发新版本同步修改根目录 `config-build.json` 的 `versionName`、`versionCode`、`tagName`，避免与 Fork 中已有 tag 冲突。

## 二、准备签名密钥

### 方案 A：与官方 APK 使用相同签名

联系上游维护者，通过私下、可信任的渠道获取官方固定 keystore 以及对应的 store password、alias、key password，并确认已获得使用授权。然后把这 4 项填入 Fork 的 Actions Secrets。

注意：

- 不要通过 Issue、PR、公开聊天群、仓库文件或 Release 资产传递 keystore 与密码；
- Fork 无法读取上游仓库的 Secrets，必须在上游维护者提供凭据后配置到自己的 Fork；
- 凭据一旦泄露，应立即停止使用并通知上游维护者轮换密钥；更换密钥后所有已安装用户都需要卸载重装。

### 方案 B：生成自己的固定签名（独立 Fork）

使用 JDK 自带的 `keytool` 生成一次，之后长期保存同一份 keystore：

```powershell
mkdir signing -Force
keytool -genkeypair -v -storetype PKCS12 `
  -keystore signing\winplay-release.keystore `
  -alias winplay `
  -keyalg RSA -keysize 4096 -validity 10000 `
  -dname "CN=Your Fork, O=Your Name, C=CN" `
  -storepass "<store-password>" -keypass "<store-password>"
```

> PKCS12 keystore 的 key password 必须与 store password 相同。请把两个密码都替换成自己的强密码，不要直接提交命令中的密码。也可以使用 Android Studio 的 **Build → Generate Signed Bundle / APK → APK** 向导生成。

生成单行 Base64：

```powershell
[Convert]::ToBase64String([IO.File]::ReadAllBytes("signing\winplay-release.keystore")) |
  Set-Content -NoNewline .\keystore.b64
```

Linux：

```bash
base64 -w 0 signing/winplay-release.keystore > keystore.b64
```

macOS：

```bash
base64 -i signing/winplay-release.keystore | tr -d '\n' > keystore.b64
```

把 `keystore.b64` 内容填入 `ANDROID_KEYSTORE_BASE64`，再分别填入 `ANDROID_KEYSTORE_PASSWORD`、`ANDROID_KEY_ALIAS`、`ANDROID_KEY_PASSWORD`。详细 alias 可用以下命令确认：

```bash
keytool -list -v -keystore signing/winplay-release.keystore -alias winplay
```

## 三、本地构建签名（可选）

本地构建时，在项目根目录创建 **不入库** 的 `signing.props`（`.gitignore` 已忽略）：

```xml
<Project>
  <PropertyGroup>
    <AndroidKeyStore>true</AndroidKeyStore>
    <AndroidSigningKeyStore>$(MSBuildProjectDirectory)/signing/winplay-release.keystore</AndroidSigningKeyStore>
    <AndroidSigningKeyAlias>winplay</AndroidSigningKeyAlias>
    <AndroidSigningKeyPass>your-key-password</AndroidSigningKeyPass>
    <AndroidSigningStorePass>your-store-password</AndroidSigningStorePass>
  </PropertyGroup>
</Project>
```

密码中包含 `&`、`<`、`>` 等 XML 特殊字符时需要转义。确认文件被忽略后再构建：

```bash
git check-ignore -v signing/winplay-release.keystore signing.props
```

```powershell
Remove-Item -Recurse -Force .\bin, .\obj -ErrorAction SilentlyContinue
dotnet build -c Release
```

产物应在 `bin\Release\net10.0-android\com.winplay.installer-Signed.apk`，不要使用未带 `-Signed` 的 APK。

## 四、验证签名与安装

使用 Android SDK `build-tools` 中的 `apksigner` 校验：

```powershell
& "$env:LOCALAPPDATA\Android\Sdk\build-tools\36.0.0\apksigner.bat" verify --print-certs `
  .\bin\Release\net10.0-android\com.winplay.installer-Signed.apk
```

macOS / Linux：

```bash
$ANDROID_HOME/build-tools/36.0.0/apksigner verify --print-certs \
  ./bin/Release/net10.0-android/com.winplay.installer-Signed.apk
```

- 方案 A：SHA-256 应为 `792a8693c140b17566ecec51a84ae7ee578d03c5fb20b5da4b6b6f10e93b73a8`；
- 方案 B：应与你自己的 keystore 证书指纹一致；同一 keystore 的后续构建才能互相覆盖。

升级安装：

```bash
adb install -r com.winplay.installer-Signed.apk
```

若提示 `INSTALL_FAILED_UPDATE_INCOMPATIBLE`，说明设备上的旧版与当前 APK 签名不同（例如官方旧 debug 签名、或方案 B 首次覆盖官方版）。需要先卸载一次：

```bash
adb uninstall com.winplay.installer
adb install com.winplay.installer-Signed.apk
```

若提示 `INSTALL_PARSE_FAILED_NO_CERTIFICATES`，通常是在 Artifact/Release 中拿错了未签名 APK；请使用 `*-Signed.apk`。

## 五、常见问题

| 现象 | 原因与处理 |
|---|---|
| Actions 报缺少 GitHub Actions Secrets | Fork 未配置 4 个 Secret，按第一节设置 |
| `base64 --decode` 或签名时报 keystore 错误 | Base64 必须为单行完整 keystore；重新生成 `.b64` 并覆盖 Secret |
| 签名成功但无法覆盖安装 | 签名不一致或 `versionCode` 低于已安装版本；首次跨签名需卸载，或用更高的 `versionCode` |
| Fork 推送后没有 Release | Fork 未启用 Actions、未允许写权限，或没有触发 `main` 分支 push；也可手动触发 `workflow_dispatch` |
| 下载到未签名 APK | 工作流只上传/发布 `publish/**/*-Signed.apk`；请从最新成功运行的 Artifact 或 Release 下载 Signed 包 |
| 更换 keystore 后老用户无法升级 | Android 签名校验不可绕过；必须卸载重装，或改 `ApplicationId` 让新旧版并存 |

## 六、安全清单

- [ ] keystore、`signing.props`、`.b64` 均未入库（`git status` / `git check-ignore` 确认）
- [ ] keystore 与密码离线备份在安全位置；丢失密钥将无法为已安装用户提供覆盖升级
- [ ] 只在可信任的私下渠道接收官方签名凭据，且已获得上游维护者授权
- [ ] 不把密码、Base64 或 keystore 写进日志、Issue、PR、Release 说明或公开文档
- [ ] 只分发 `*-Signed.apk`；换签名后提醒用户需要卸载一次旧版
