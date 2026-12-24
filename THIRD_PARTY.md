# 來源與第三方權利聲明 · v1.6.0

管理器程式依 GNU GPL v3 發布。原作者及所有貢獻者保有各自權利。2026-12-24 至 25 由 rray1003 維護的修改涉及下載與前置模組、隔離解壓、安全掃描、封鎖、驗證、存檔、相容性提示、測試、圖像及安裝程式。此分支自行負責變更。上游歷史文件中舊版本號和通用範本僅供追溯，下列清單對應本次發行。

- 原作 [TekkaGB/DivaModManager](https://github.com/TekkaGB/DivaModManager) v1.3.1 及其貢獻者。
- 直接來源 [enomoto-r02/DivaModManager-by-Enomoto](https://github.com/enomoto-r02/DivaModManager-by-Enomoto/tree/0d3e5f78b56f5a85c360dd696b6b1c5e76271bd1) 1.3.1.35，包含 WPF 介面、管理邏輯、資料夾結構與 BASE 路徑索引。索引僅記錄檔名與路徑。
- [本分支](https://github.com/rray1003/Safe-Diva-Mod-Manager) 的 make_assets.py 產生公開版全部 PNG、GIF 及 ICO，保留部分舊檔名供程式引用。隨附 Anek Latin 字型未修改。

## 元件清單

| 來源及作者 | 用途 | 授權 |
|---|---|---|
| [7-Zip 26.01](https://www.7-zip.org/) © 1999–2026 Igor Pavlov | 未修改的外部 7z.exe 和 7z.dll，處理壓縮檔。[對應原始碼](https://github.com/ip7z/7zip/releases/download/26.01/7z2601-src.tar.xz) | [GNU LGPL、BSD、unRAR 限制等](notices/7-Zip.txt) · [LGPL 全文](notices/DOC/copying.txt) |
| [Ben.Demystifier 0.4.1](https://www.nuget.org/packages/Ben.Demystifier/0.4.1) · Ben Adams | 例外資訊 | [Apache 2.0](notices/Ben.txt) |
| [FontAwesome5 2.1.11](https://www.nuget.org/packages/FontAwesome5/2.1.11) · MartinTopfstedt、© 2021 Codinion | WPF 圖示支援 | [MIT](notices/FontAwesome5.txt) |
| [Font Awesome Free](https://fontawesome.com/license/free) · Fonticons, Inc. | 圖示與字型資源 | [CC BY 4.0、SIL OFL 1.1、MIT](notices/Font-Awesome-Free.txt) |
| [Anek Latin](https://github.com/EkType/Anek) · © 2021 The Anek Project Authors | 顯示字型及圖像文字 | [SIL OFL 1.1](notices/Anek.txt) |
| [gong-wpf-dragdrop 4.0.0](https://www.nuget.org/packages/gong-wpf-dragdrop/4.0.0) · Jan Karger、Steven Kirk 及貢獻者 | 拖放 | [BSD 3-Clause](notices/gong.txt) |
| [Octokit 14.0.0](https://www.nuget.org/packages/Octokit/14.0.0) · GitHub, Inc. | GitHub 資料 | [MIT](notices/Octokit.txt) |
| [SharpCompress 0.50.12](https://www.nuget.org/packages/SharpCompress/0.50.12) · © 2025 Adam Hathcock | 壓縮檔清單檢查 | [MIT](notices/SharpCompress.txt) |
| [Tomlyn 0.19.0](https://www.nuget.org/packages/Tomlyn/0.19.0) · Alexandre Mutel | TOML 設定 | [BSD 2-Clause](notices/Tomlyn.txt) |
| [WpfAnimatedGif 2.0.2](https://www.nuget.org/packages/WpfAnimatedGif/2.0.2) · Thomas Levesque | GIF 顯示 | [Apache 2.0](notices/WpfAnimatedGif.txt) |
| [.NET / Windows Desktop 10.0.16](https://github.com/dotnet/dotnet/tree/70751fcf866e05a69b085a8d9e233b5da81aef80) · Microsoft 及貢獻者 | 自包含執行環境 | MIT 及第三方條款，安裝目錄 Licenses 下的 dotnet.txt、dotnet-notices.txt、windowsdesktop.txt |
| [Windows SDK .NET 10.0.22621.57](https://www.nuget.org/packages/Microsoft.Windows.SDK.NET.Ref/10.0.22621.57) · Microsoft | Windows API、WinRT 支援 | [Windows SDK 條款](https://aka.ms/WinSDKLicenseURL) · [CsWinRT MIT](notices/CsWinRT.txt) |
| [Inno Setup 6.7.3](https://jrsoftware.org/isinfo.php) · Jordan Russell、Martijn Laan | 安裝及解除安裝 | [Inno Setup License](notices/Inno-Setup.txt) |
| [ChineseTraditional.isl](https://github.com/jrsoftware/issrc/blob/main/Files/Languages/ChineseTraditional.isl) · GoneTone、Anbang LI、Enfong Tsao、Samuel Lee | 安裝介面翻譯 | 保留檔頭署名及 Inno Setup 條款 |

## 連線與相容性

[GameBanana](https://gamebanana.com/) 與 [DivaModArchive](https://divamodarchive.com/) 提供線上模組資訊及下載。[DivaModLoader](https://github.com/blueskythlikesclouds/DivaModLoader) 另行取得。這些服務的內容、作者上傳的檔案及 SEGA、Crypton Future Media 等權利人的遊戲和角色資產均不由本專案授權。Windows Hello、Microsoft Defender 由使用者的作業系統提供。存檔路徑參考 [SteamDB](https://steamdb.info/app/1761390/ufs/) 與 [GameBanana 社群指南](https://gamebanana.com/tuts/15701)。
