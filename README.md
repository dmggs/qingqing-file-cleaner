<div align="center">
  <img src="./app-icon.png" width="88" height="88" alt="轻清文件清理工具图标" />
  <h1>轻清 · 微信与浏览器文件清理工具</h1>
  <p>QingQing File Cleaner — 零依赖、单文件、纯本地的 Windows 重复文件与回收站可视化清理工具</p>
  <p>
    <a href="https://github.com/dmggs/qingqing-file-cleaner/releases/latest"><img src="https://img.shields.io/github/v/release/dmggs/qingqing-file-cleaner?style=flat-square&label=Release&color=1c1d21" alt="Latest Release" /></a>
    <img src="https://img.shields.io/badge/Platform-Windows%2010%2F11%20x64-1c1d21?style=flat-square" alt="Platform" />
    <img src="https://img.shields.io/badge/Engine-.NET%20Framework%204.x%20Native-2f5ea8?style=flat-square" alt="Engine" />
    <img src="https://img.shields.io/badge/Dependencies-Zero-247a5e?style=flat-square" alt="Dependencies" />
    <img src="https://img.shields.io/badge/License-MIT-52525b?style=flat-square" alt="License" />
  </p>
  <p>
    <strong><a href="https://github.com/dmggs/qingqing-file-cleaner/releases/latest/download/QingQingFileCleaner-win-x64.exe">⬇️ 直接下载最新版（.exe）</a></strong>
    &nbsp;·&nbsp;
    <a href="https://github.com/dmggs/qingqing-file-cleaner/releases">全部版本 Releases</a>
    &nbsp;·&nbsp;
    <a href="./CHANGELOG.md">更新日志</a>
  </p>
</div>

---

## 为什么做这个工具？

微信收到的文件（安装包、压缩包、文档）和浏览器下载内容往往散落在 C 盘深处，还会不断产生 `file(1).zip`、`file(2).zip` 这样的重复副本。手动翻找既费时又容易误删，而系统自带回收站在清理含大量小文件的前端/开发目录（如 `node_modules`）时非常缓慢。

**轻清** 是一个约 330 KB 的单文件原生 Windows 桌面工具：零外部运行库、零联网、不触碰微信聊天记录数据库，帮你快速看清空间占用、精准去重、安全迁出 C 盘，并用多线程引擎极速清理回收站。

---

## 界面预览

> 以下截图使用脱敏示例数据渲染。

### 空间概览（浅色主题）
![空间概览（浅色主题）](./docs/screenshots/overview-light.png)

### 重复文件清理与一步直达操作栏
![重复文件清理与一步直达操作栏](./docs/screenshots/duplicates-dock.png)

### 回收站管理（多盘符汇总与极速清理）
![回收站管理](./docs/screenshots/recycle-bin.png)

### 空间概览（深色主题）
![空间概览（深色主题）](./docs/screenshots/overview-dark.png)

---

## 核心特性

- **安全目录自动探测**：自动识别浏览器默认下载目录、微信 4.0（`xwechat_files\<账号>\msg\file` / `msg\video`）以及微信 3.x（`WeChat Files\<账号>\FileStorage\File` / `Video`），视频目录默认不勾选；严格排除 `db_storage`、`config`、`Backup`。
- **空间可视化概览**：提供来源占比环形图（双向悬停高亮、点击直达筛选）、文件类型排行条形图、重复空间对比条及占用 Top 10 大文件排行。
- **多线程两阶段 SHA-256 去重**：按大小初筛 → 首尾 64 KB 快速指纹 → 碰撞组完整 SHA-256（最多 8 线程并发），支持最小文件门槛（`≥100KB` / `全部` / `≥1MB` / `≥10MB`）、中途停止扫描与本地秒开缓存。
- **同名副本系列**：将 `dist(2).zip`、`dist(5).zip` 等内容略有不同但主名一致的历史版本单独聚合，清理前一目了然。
- **Win32 长路径安全扫描**：基于 `FindFirstFileW` / `FindNextFileW` 与 `\\?\` 扩展路径前缀遍历，遇到 `≥248/260` 字符的超长路径会安全跳过并统计，不会中断整个扫描或漏扫同目录正常文件。
- **原生多线程回收站管理**：直接读取 Windows `$Recycle.Bin\<SID>` 的 `$I*` / `$R*` 元数据，支持按盘符/类型筛选、安全还原、批量极速直删与**异步清空回收站**（支持实时进度条、`node_modules` 等海量小文件并发删除、超长路径清理、随时停止）。
- **跨盘符安全迁移**：一键把大文件迁出 C 盘到其他盘符；跨盘迁移先复制并校验大小一致后再删除源文件，同名文件自动追加序号防覆盖。
- **Fluent 2 浅雾 Mica 双主题与一步直达交互**：支持 Windows 11 浅雾 Mica / 同源深色云母（Dark Mica）双主题切换、半透明玻璃层级、4–8px 克制小圆角与发丝控件、带历史返回栈（`Alt + ←`）的视图跳转、自定义现代下拉菜单；底部操作栏直接提供「迁移到其他盘」「移入回收站」「彻底删除」与 `× 取消选择`，减少误操作。

---

## 安全与隐私设计

- **100% 离线本地运行**：无遥测、无联网上传、无任何第三方 SDK；所有界面资源（HTML/CSS/JS/图标）均内嵌在单个 `.exe` 中。
- **最小权限与白名单校验**：本地 HTTP 服务仅绑定 `127.0.0.1` 随机端口，所有修改型 `POST` 请求均校验启动随机生成的 `X-Cleaner-Token`；删除/迁移/预览严格校验目标路径位于已扫描根目录白名单内。
- **不触碰聊天数据库**：默认仅探测接收文件目录，绝不读写微信聊天记录数据库与备份目录。
- **符号链接安全防护**：目录遍历与回收站强删遇到重解析点（符号链接 / 目录联接点）时绝不递归进入，仅移除链接本身。
- **防误退出与防阻塞**：前端定时发送 `/api/ping` 心跳保活，缓存序列化在锁外异步写入，永久删除遇到被占用/无权限文件会立即返回中文错误原因而不卡死。

---

## 使用与构建

### 方式一：直接下载发布版（推荐）
- **一键下载最新版**：[QingQingFileCleaner-win-x64.exe](https://github.com/dmggs/qingqing-file-cleaner/releases/latest/download/QingQingFileCleaner-win-x64.exe)
- **校验文件**：[SHA256SUMS.txt](https://github.com/dmggs/qingqing-file-cleaner/releases/latest/download/SHA256SUMS.txt)
- **历史版本与发布说明**：[GitHub Releases 页面](https://github.com/dmggs/qingqing-file-cleaner/releases)

下载后双击即可运行，链接会自动指向最新发布版本。

> **运行要求**：Windows 10 / 11（64 位），系统自带 `.NET Framework 4.x` 与 Microsoft Edge（或 Chrome）即可，无需额外安装任何运行时。

### 方式二：本地源码零依赖一键编译
仓库内置 Windows 自带 `csc.exe` 构建脚本（C# 5.0 语法，无需安装 Visual Studio 或 .NET SDK）：

- **双击运行**：直接双击 `build.bat`
- **PowerShell 命令行**：
  ```powershell
  .\build.ps1
  ```
编译产物默认输出至 `dist\微信与浏览器文件清理工具.exe`（约 330 KB）。也可自定义输出路径：
```powershell
.\build.ps1 -OutFile "dist\QingQingFileCleaner-win-x64.exe"
```

### 自动化发布 Release（GitHub Actions）
推送以 `v` 开头的版本标签后，工作流会自动在 `windows-latest` 上编译单文件 `.exe`、生成 `SHA256SUMS.txt` 并创建 Release：
```bash
git tag v1.0.0
git push origin v1.0.0
```

---

## 架构与目录结构

```text
.
├── Program.cs                  # 原生 64 位后端服务、Win32 长路径引擎、多线程去重与回收站管理（C# 5.0）
├── ui.html                     # 单页前端界面（浅/深双主题、SVG 图表、交互逻辑，内嵌进 exe）
├── app.ico                     # 多尺寸应用程序图标（16px–256px，嵌入 exe 与 /favicon.ico）
├── app-icon.png                # 256×256 高清图标（嵌入 /app-icon.png 与 README 展示）
├── build.ps1 / build.bat       # 零依赖本地一键编译脚本（调用系统 built-in csc.exe）
├── .github/workflows/
│   └── release.yml             # 打 tag 自动构建并发布 GitHub Release 工作流
├── CHANGELOG.md                # 版本更新记录
├── LICENSE                     # MIT 开源协议
└── .gitignore                  # Git 忽略规则（不提交构建产物与本地缓存）
```

桌面窗口通过本机 Edge / Chrome 的 `--app` 独立模式渲染，使用独立隔离配置目录（`%LOCALAPPDATA%\WeChatFileCleaner\edge_profile`），关闭窗口后后端自动退出。

---

## 常见问题（FAQ）

**Q：会删除我的微信聊天记录吗？**  
不会。工具默认仅扫描接收文件目录（如 `msg\file` / `FileStorage\File`），不触碰任何聊天数据库。删除前均弹出预览确认弹窗，且默认推荐「移入回收站」。

**Q：为什么扫描结果里提示“跳过 N 个超长路径”？**  
某些解压后的代码工程或超长文件名会超过 Windows 传统 `MAX_PATH`（目录 248 / 文件 260 字符）。为了保证后续预览、定位与移入回收站等系统接口稳定不报错，扫描器会使用 Win32 长路径安全跳过并统计这些条目，不影响同目录其余正常文件。

**Q：打开时 Windows 杀毒软件提示未知发布者怎么办？**  
由于个人开源工具未购买商业代码签名证书，新下载的未签名 `.exe` 可能触发 SmartScreen 提示。你可以核对 `SHA256SUMS.txt` 或直接审阅源码并使用 `build.bat` 自行本地编译。

---

## 免责声明与许可

- 文件清理与永久删除属于高风险操作，请在确认弹窗中核对文件列表后再执行；如不确定，请优先选择「移入回收站」或「迁移到其他盘」。
- 本项目基于 [MIT License](./LICENSE) 开源。
