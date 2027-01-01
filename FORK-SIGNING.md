# Fork 仓库签名指南

本仓库发布的 APK 使用固定 keystore 签名（不再是 Actions 临时 debug 签名）。Android 只允许**相同签名证书**的新 APK 覆盖安装；因此 Fork 仓库需要根据自己的目标选择签名方案：

| 方案 | 适用场景 | 与官方 APK 的关系 |
|---|---|---|
| A. 复用官方固定签名 | 获得上游维护者明确授权、需要让用户直接从官方版覆盖升级到 Fork 版 | 签名一致，可覆盖安装（`versionCode` 不能低于已安装版本） |
| B. 使用自己的固定签名 | 独立 Fork、二次开发、未获官方签名授权 | 签名不同，首次安装前必须卸载官方版一次（会清空应用数据） |

> 官方签名密钥属于敏感凭据，**不会也不应该提交到仓库**。未获授权请不要索要或传播官方 keystore；独立 Fork 请使用方案 B，或修改 `WinPlayInstaller.csproj` 中的 `ApplicationId` 与官方版并存。

## 官方 APK 签名信息（公开校验值）

以下信息可由发布 APK 直接验证，可安全写入文档：

- 证书 DN：`CN=WinPlay Installer, O=WinPlay, C=CN`
- 证书 SHA-256：`792a8693c140b17566ecec51a84ae7ee578d03c5fb20b5da4b6b6f10e93b73a8`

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
