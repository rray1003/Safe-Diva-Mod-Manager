# Safe Diva Mod Manager

<a id="zh-tw"></a>

[繁體中文](#zh-tw) · [English](#en) · [日本語](#ja)

## 繁體中文 · Safe Diva Mod Manager 1.7.5

1.7.5 修正重複開啟管理器時因缺少 `System.Windows.Forms` 而崩潰的問題，改以 Win32 API 還原並聚焦已開啟的視窗，並正常結束重複行程。保留 1.7.4 的寶寶藍主題、啟動時與每 5 分鐘更新檢查，以及「稍後」的紅色上箭頭提示。

安裝及防護介面可切換繁中、英文、日文。選項中變更語言後請重新啟動。首次按翻譯並同意後才下載 Qwen3-1.7B 和運算元件（共約 1.87 GB），後續可離線使用，請核對原文。相容性檢查會比對兩個模組的同名 DLL 版本、同一歌曲 ID 的相異音訊與明列重大衝突。啟動時與開啟期間會檢查防護版 GitHub 更新，發現新版本時跳出「更新 / 稍後」提示框，確認後下載、驗證簽章、安裝並重啟管理器。可在選項關閉。

**給《初音未來 Project DIVA Mega Mix+》Windows 玩家的非官方模組管理器。** 在模組寫入遊戲資料夾前檢查下載內容，協助找出缺少的前置模組，並保留可還原的本機存檔版本。

[下載 Windows x64 安裝檔與原始碼](https://github.com/rray1003/Safe-Diva-Mod-Manager/releases) · [安裝程式內附說明](Readme-TW.txt) · [建置及測試](BUILD.md) · [作者與第三方授權](THIRD_PARTY.md#zh-tw)

### 這個版本從哪裡來

1. **TekkaGB 與貢獻者** 開發了 [Diva Mod Manager](https://github.com/TekkaGB/DivaModManager)。原作提供模組管理與下載的基礎。
2. **Enomoto（enomoto-r02）與貢獻者** 從原作 v1.3.1 延伸出 [DivaModManager-by-Enomoto](https://github.com/enomoto-r02/DivaModManager-by-Enomoto)，增加多選、排序、篩選與多項修正。詳見[上游原始說明](dmm/README.md)。
3. **rray1003** 維護這個獨立分支，直接基於 Enomoto 1.3.1.35 的 [0d3e5f7](https://github.com/enomoto-r02/DivaModManager-by-Enomoto/tree/0d3e5f78b56f5a85c360dd696b6b1c5e76271bd1)。2026-12-24 以 AI 協助修改下載、解壓、掃描、安裝、更新、提示和存檔保護流程。2026-12-25 公開版還原原版圖示、預覽及載入圖，補充授權與打包文件。

本專案與 SEGA、Crypton Future Media、原作及上游維護者、模組網站均無官方隸屬或背書關係。請將此分支的問題回報到[本專案 Issues](https://github.com/rray1003/Safe-Diva-Mod-Manager/issues)，並移除帳號、個人路徑和存檔內容。

### 用法與限制

1. 準備 Windows 11 22H2 以上 x64、已啟用的 Microsoft Defender，以及合法取得的遊戲。安裝前請先另存一份離線備份。選用一鍵安裝會更改目前使用者的 divamodmanager 連結關聯。
2. 從 Releases 下載安裝檔，核對 SHA-256。此版本自簽，Windows 可能顯示未知發行者。安裝後執行「防護自我檢查」，從 Safe Diva Mod Manager 開啟，必要時選取 DivaMegaMix.exe。
3. 可從 GameBanana、DivaModArchive 取得模組或匯入壓縮檔。符合條件的大檔支援分段和續傳。可檢視缺少的前置模組、複製名稱或一鍵下載支援的項目。未宣告的依賴可能無法辨識。
4. 安裝前檢查壓縮檔與暫存內容。可封鎖模組或作者。嘗試刪除風險檔案後會完整複掃。部分警告須經 Windows Hello 驗證才可略過，Defender 確認的威脅不能略過。
5. 從本管理器啟動遊戲並保持開啟，才能在執行期間監看支援的存檔。還原前關閉遊戲與 Steam，在 Option → 存檔備份 選擇正確的帳號及版本。

**掃描有誤判和漏判的可能，未證實 99% 攔截率。** 靜態檢查無法預測所有當機、惡意行為或同大小的存檔重置。本機備份可能與原檔一起受損。尚未完成遊戲與 Steam 實機驗證。核心更新仍提供 Enomoto 上游檢查，請勿用上游版覆蓋防護版。

### 授權與用途

管理器與本分支修改依 [GNU GPL 第 3 版](LICENSE) 提供，無任何擔保。再散布時請保留作者、授權和修改日期，並依 GPL 提供對應原始碼。第三方元件保留各自條款。原始碼與建置腳本見對應版本標籤及安裝目錄的 SafeDivaModManager-source.zip。

僅供管理有權使用的模組與備份個人存檔。未附遊戲本體、音樂、DLC、玩家存檔或第三方模組。遊戲、角色、服務名稱及商標歸各權利人所有，僅用於說明相容性及來源。模組下載或再散布須另遵守作者與平台條款。

下載 `Safe-Diva-Mod-Manager-Setup.exe` 後，請用 `SHA256SUMS.txt` 核對雜湊。

### 開始使用

1. 關閉其他版本的 Diva Mod Manager。Safe Diva Mod Manager 會安裝在目前使用者的獨立資料夾，使用自己的設定。遊戲的 mods 資料夾與舊版共用。
2. 如需從網站一鍵安裝，請保留安裝時的的一鍵安裝選項。若之後開啟舊版，舊版可能重新設定連結。此時請按管理器的一鍵安裝設定按鈕重新關聯。
3. 安裝後先執行「防護自我檢查」。它會建立無害的模擬壓縮檔並檢查 Defender、攔截規則及 Windows Hello 可用性，不會安裝模組。
4. 從 Safe Diva Mod Manager 捷徑開啟。若找不到遊戲，請選取 DivaMegaMix.exe。首次安裝 DivaModLoader 也可能因含 dinput8.dll 被攔截，請先核對來源。
5. 可在管理器內下載或更新，亦可拖入 ZIP、7Z、RAR。保留原版的模組目錄與多份 config.toml 確認流程。安裝前請預留足夠的磁碟空間。加密、分卷或不支援的壓縮方式可能被拒絕。

### 下載與前置模組

- 符合條件的 GameBanana 大檔（至少 32 MiB，已知大小、強 ETag、HTTPS 且支援分段）會用四條獨立 HTTP/1.1 連線下載。一般小檔保持自動單線或分段。若下載站無法支援，會改用相容方式。
- 大檔下載中按視窗右上角 × 可暫停。再次選取同一下載檔即可續傳。下載完成前不會安裝。程式先比對來源、大小、版本標記與每段的 SHA-256，再接續未完成部分。已改版的檔案會重新下載。清除未完成資料可在管理器關閉後移除安裝資料夾 Downloads 下的 Partial 資料夾。請預留約兩倍檔案大小，另需解壓縮空間。
- 大檔下載時會偵測持續低速的連線，嘗試重連並重新查詢官方分流。只有官方提供相符的其他節點時才可測試切換。下載站、版本資料與網路狀態會影響可用功能和速度。
- 掃描前會讀取目前遊戲的模組清單。安裝前對照 GameBanana 要求、DivaModArchive 前置資料，以及 config.toml 的 dependencies、requires、required_mods。缺少時可選取名稱按「複製名稱」搜尋。暫停會保留下載檔。未宣告的需求、別名、版本及實際啟用狀態仍需自行確認。
- 在前置模組提示窗按「一鍵下載全部」會重新檢查已安裝項目，再依序下載、掃描並安裝。支援 GameBanana Mods 與 DivaModArchive 文章連結。只有名稱時會搜尋 GameBanana，僅有一個同名結果時仍會請你核對。DivaModLoader 走原有的載入器安裝流程。
- 需要選檔或驗證時請照提示操作。取消、封鎖、來源不明或相依循環時會列出未完成項目，已安裝的前置模組會保留。全部完成後繼續原安裝。選「略過缺少項目」只會略過前置需求，不會解除安全攔截。
- 在警告中勾「封鎖此模組」或「封鎖此作者」，按「確認刪除」或「取消安裝」儲存。勾選期間不允許清理或放行。可到 Option → 封鎖清單解除。依來源平台的模組和作者 ID 辨識，GameBanana 以投稿者為準。無可靠 ID 時不提供該選項。此功能不會移除已安裝的模組。

### 遊戲與存檔保護

- 安裝與更新前會檢查存檔路徑、疑似刪改操作、啟動設定及執行或退出相關跡象。文字與程式庫標記可能誤判，無法判定作者動機，也不能保證遊戲行為。載入器及管理器更新另走原有的安全檢查。
- 安裝或從管理器啟動遊戲前，會備份支援的本機存檔並核對 SHA-256。存檔消失、變成空檔、相較上次縮小超過 25% 或備份失敗時，會暫停操作。首次遊玩尚無存檔時，會在啟動前詢問。25% 是提醒門檻，正常的格式轉換也可能觸發，等長重置則可能無法察覺。
- 檢查 %APPDATA% 下 SEGA\Project DIVA MEGA39's\Steam、DIVA、EDEN、MMFX 各自的 .dat、.ldat、.sav、.bin 檔。自訂位置、其他副檔名、雲端版本及遊戲內的實際進度未涵蓋。存檔位置參考 https://steamdb.info/app/1761390/ufs/ 與 https://gamebanana.com/tuts/15701 。
- 從管理器啟動後請保持管理器開啟。每 5 秒比對一次啟動前已存在檔案的大小，連續兩次同一檔案異常才提醒。遊戲結束後再次核對。找不到遊戲程序、很快退出或結束代碼異常時會提示。從其他捷徑或 Steam 直接啟動不會啟用本次監看。
- 在 Option → 存檔備份 可立即備份、開啟資料夾或選版本及檔案還原。請先關閉遊戲和 Steam，核對帳號與版本。還原會再次驗證內容，原檔存在時會保留 .before-restore- 副本。不得混用其他帳號或存檔格式。若遊戲使用多個存檔，請一併核對同一時間的相關檔案。
- 備份位於 %LOCALAPPDATA%\SafeDivaModManager\SaveBackups，內容不變時沿用舊版本，不自動刪除舊備份。定期確認空間與另存離線副本。同一使用者可寫入的備份不能抵禦所有惡意刪除。管理器不會自動還原或強制結束遊戲。

### 警告與刪除

- 「嘗試刪除風險檔案」會重掃暫存副本，移除風險規則標出的檔案，再完整掃描原始壓縮檔與剩餘內容，重新核對檔案清單、風險規則及存檔和啟動相容性。關鍵 DLL 被刪除但設定仍引用時會停止。確認後才會安裝清理版，可能失去部分功能。若 Defender 已明確報毒，會維持攔截，重掃仍確認威脅時會刪除本次管理器下載的整包檔案。無法完整掃描時停止安裝。手動匯入原檔一律保留。

- 防護會先掃描壓縮檔，再掃描暫存區。含 DLL、執行檔、指令碼、可疑檔頭或巢狀壓縮檔時會顯示原因。正常模組也可能觸發警告。
- 只有風險規則警告允許選「無視警告繼續安裝」。需透過 Windows Hello 驗證當前使用者，僅限這一次。實際方式由 Windows 決定，可能使用 PIN、指紋或臉部辨識。程式不接收密碼或 PIN。取消、失敗或驗證不可用都不會放行。
- 若 Defender 通報威脅、未明確回報掃描通過或結構有問題，無法略過。可在 Windows 安全性查看保護歷程記錄。即時防護可能已先隔離檔案。
- 「確認刪除」只刪除本次管理器下載的壓縮檔。取消會保留下載，位置顯示在警告中。手動拖入的原始檔一律保留。解除安裝會保留遊戲、模組及程式產生的個人資料。
- 舊版管理器、外部安裝器、手動複製及既有模組不在保護範圍內。掃描不保證檔案安全，尚未證實 99% 攔截率。請先備份遊戲設定與模組。更新管理器時請使用防護版安裝程式。

管理器更新檢查沿用 Enomoto 發行來源，下載後只解壓到獨立資料夾，請勿用原版覆蓋本防護版。此安裝檔採本機自簽，Windows 不會自動信任此發行者。安裝程式不會修改憑證信任設定。

<a id="en"></a>

[繁體中文](#zh-tw) · [English](#en) · [日本語](#ja)

## English · Safe Diva Mod Manager 1.7.5

1.7.5 fixes a duplicate-instance startup crash (`Method requires System.Windows.Forms.`) by activating and restoring the existing window via Win32 APIs and exiting the duplicate process cleanly. Retains 1.7.4's baby blue accents, startup and 5-minute update checks, and red arrow reminders.

Choose Traditional Chinese, English or Japanese in Options and restart. Click Translate and approve the optional Qwen3-1.7B and engine download (about 1.87 GB) for offline translation. Check the original. Compatibility checks compare conflicting DLL builds, song IDs with different audio and declared serious conflicts. Startup and periodic background checks monitor this fork’s GitHub Releases and prompt you to Update or defer Later; confirmed updates download, verify signatures, install when idle and restart the manager. Disable in Options.

[Download for Windows x64 and get the source](https://github.com/rray1003/Safe-Diva-Mod-Manager/releases) · [Credits and licenses](THIRD_PARTY.md#en) · [Build and test](BUILD.md)

This unofficial mod manager for **Hatsune Miku: Project DIVA Mega Mix+** checks downloaded files before they enter the game folder, helps find missing dependencies and keeps local save versions you can restore. The main interface is largely in English and Japanese.  Match the labels below to the buttons on screen.

**Keep an offline backup of saves, settings and mods.** Scans can miss threats or flag legitimate mods. A 99% detection rate has not been demonstrated. Testing with the live game and Steam is incomplete. Static checks cannot predict every crash, malicious action or save reset.

### Install and update

1. Use Windows 11 22H2 or later (x64), Microsoft Defender Antivirus enabled and a legally obtained copy of the game. Download `Safe-Diva-Mod-Manager-Setup.exe` from this project's Releases. Compare its SHA-256 with `SHA256SUMS.txt`. The installer includes .NET. It is self-signed, so Windows may show an unknown publisher. Setup leaves certificate trust settings unchanged.
2. Close other versions of Diva Mod Manager. This version installs in a separate folder for your Windows account and keeps separate settings. All versions share the game's `mods` folder. The optional one-click install setting assigns `divamodmanager` links to this app for your account. If an older manager takes over, use the one-click settings button here to restore the association.
3. Run **防護自我檢查** (protection self-check). It creates a harmless test archive and checks Defender, blocking rules and Windows Hello availability without installing mods. Open the Safe Diva Mod Manager shortcut. Select `DivaMegaMix.exe` if prompted. The first DivaModLoader install may trigger a warning about `dinput8.dll`. Check the source first.
4. Update this fork using its own installer. The built-in manager update check still points to Enomoto and extracts that download separately. Do not overwrite this fork with it. Uninstalling leaves the game, mods and personal data created by the app in place.

### Download and resume

Download or update mods from GameBanana or DivaModArchive, or drag in ZIP, 7Z or RAR files. Follow the original manager's prompts to confirm folders or choose among multiple `config.toml` files. Encrypted, split or unsupported archives may be rejected.

- GameBanana downloads of at least 32 MiB can use four independent HTTP/1.1 connections when HTTPS, a known size, a strong ETag and range requests are available. Smaller files use automatic single or segmented transfers. The manager falls back when necessary. Sustained slow transfers may trigger reconnection and a fresh mirror lookup. Switching requires a matching official mirror. Speed depends on the host, version metadata and network.
- Allow about twice the file size plus extraction space. Select **×** in the download window to pause an eligible large transfer. Select the same file again to resume. The manager checks the source, size, version identifier and SHA-256 of saved segments. Changed files restart from scratch. Installation waits for completion. To discard partial data, close the manager and remove `Downloads\Partial` in its installation folder.

### Find missing dependencies

The manager reads the installed mod list before scanning. Before installation it checks GameBanana requirements, DivaModArchive metadata and the `dependencies`, `requires` and `required_mods` entries in `config.toml`. Check undeclared dependencies, aliases, versions and enabled status yourself.

- Select a missing item and use **複製名稱** (copy name) to search. Pausing keeps the download.
- **一鍵下載全部** (download all) rechecks installed items, then downloads, scans and installs dependencies in order. It recognizes GameBanana Mods and DivaModArchive post links. With only a name, it searches GameBanana and asks you to confirm even a single exact match. DivaModLoader uses its own installer.
- Choose files or authenticate when prompted. Cancellation, blocked items, unclear sources or circular dependencies leave a list of unfinished items. Installed dependencies stay in place. The original installation resumes once all are ready. **略過缺少項目** (skip missing items) skips dependency checks only. Security blocks remain in effect.

### Respond to warnings

The manager scans the archive and then the extracted files in a temporary folder. Warnings explain findings such as DLLs, executables, scripts, suspicious file headers or nested archives. These protections do not cover older managers, external installers, manual copies or existing mods.

- **封鎖此模組** (block this mod) or **封鎖此作者** (block this author) takes effect when you select **確認刪除** (confirm deletion) or **取消安裝** (cancel installation). While checked, cleanup and override are unavailable. Manage entries under **Option → 封鎖清單** (blocklist). Matching uses platform IDs, including the submitter on GameBanana. Options are hidden when reliable IDs are unavailable. Installed mods remain in place.
- **嘗試刪除風險檔案** (try removing risky files) rescans the temporary copy, removes flagged files there and fully rescans the original archive and remaining contents. It rechecks the file list, risk rules, startup and save compatibility. Installation stops if a required DLL is still referenced after removal or a scan cannot finish. Confirm before installing the cleaned copy. Some features may be lost.
- **無視警告繼續安裝** (ignore warning and install) applies only to eligible rule warnings. Windows Hello verifies the current user once using a method chosen by Windows, such as a PIN, fingerprint or face. The app never receives your password or PIN. Cancelled, failed or unavailable verification prevents installation.
- A Defender threat, missing clean verdict or structural error cannot be overridden. If a rescan confirms a threat, the manager deletes the entire archive it just downloaded. Check Windows Security's Protection history for files already quarantined.
- **確認刪除** deletes only the current manager download. Cancelling keeps it at the location shown. The manager preserves manually imported originals.

### Monitor and restore saves

Before mod installation or updates, checks look for save paths, possible deletion or overwrite operations, launch settings and signs of runtime or exit problems. Text and library signatures can be misleading and cannot establish intent. Loader and manager updates have separate checks.

- Before installation or launching through the manager, supported local saves are backed up and verified with SHA-256. A missing or empty save, a size drop of more than 25% since the last check, or a failed backup pauses the operation. If there are no saves on first launch, the manager asks before continuing. Format changes can trigger the threshold, and a reset of the same size can go unnoticed.
- Under `%APPDATA%`, the manager checks `SEGA\Project DIVA MEGA39's\Steam`, `DIVA`, `EDEN` and `MMFX` for `.dat`, `.ldat`, `.sav` and `.bin`. Custom locations, other extensions, cloud versions and actual in-game progress are outside its scope. See [SteamDB](https://steamdb.info/app/1761390/ufs/) and the [community guide](https://gamebanana.com/tuts/15701).
- Launch from the manager and keep it open. It checks sizes of pre-existing saves every five seconds and warns after two consecutive anomalies for the same file. It checks again after exit and reports a missing game process, early exit or abnormal exit code. Launching directly from Steam or another shortcut skips monitoring.
- Under **Option → 存檔備份** (save backups), back up now, open the folder or select a version and file to restore. Close the game and Steam first. Verify the account, format and version. For multi-file saves, check all related files from the same time. Restoration verifies the contents again and keeps a `.before-restore-` copy of any existing file.
- Unchanged files reuse the previous backup in `%LOCALAPPDATA%\SafeDivaModManager\SaveBackups`. Old backups are retained indefinitely. Check free space and keep offline copies because software running under your account may also delete local backups. The manager never automatically restores saves or forces the game to close.

### Project history and rights

[TekkaGB and contributors](https://github.com/TekkaGB/DivaModManager) created the original manager and download features. [Enomoto and contributors](dmm/README.md) extended v1.3.1 with multiple selection, sorting, filtering and fixes. **rray1003** maintains this independent fork of [Enomoto 1.3.1.35](https://github.com/enomoto-r02/DivaModManager-by-Enomoto/tree/0d3e5f78b56f5a85c360dd696b6b1c5e76271bd1). AI-assisted changes on 2026-12-24 covered downloads, extraction, scanning, installation, updates, prompts, authentication and save protection. On 2026-12-25 the public build restored the original icons, previews and loading graphics and expanded licensing and packaging documentation.

This fork has no official affiliation with or endorsement from SEGA, Crypton Future Media, upstream authors or mod sites. [Report issues here](https://github.com/rray1003/Safe-Diva-Mod-Manager/issues) after removing account details, personal paths and save contents.

The manager and modifications are distributed under [GNU GPL v3](LICENSE) without warranty. Preserve credits, licenses and modification dates when redistributing and provide corresponding source as required by the GPL. See the release tag and installed `SafeDivaModManager-source.zip` for source and build scripts. Third-party terms remain in effect. See `Licenses/THIRD_PARTY.md` and `Licenses/notices` in the installation folder or the [English component list](THIRD_PARTY.md#en) for SharpCompress, 7-Zip, Inno Setup and other components.

Use this tool for mods you have permission to use and for your personal saves. No game, music, DLC, player saves or third-party mods are bundled. Names and trademarks belong to their owners and identify compatibility and sources. Follow each author's and platform's terms for downloads and redistribution.

<a id="ja"></a>

[繁體中文](#zh-tw) · [English](#en) · [日本語](#ja)

## 日本語 · Safe Diva Mod Manager 1.7.5

1.7.5 では二重起動時に `Method requires System.Windows.Forms.` でクラッシュする不具合を修正し、Win32 API で既存ウィンドウを復元・前面表示したうえで重複プロセスを正常終了するようにしました。1.7.4 のベビーブルー配色、起動時・5 分ごとの更新確認、赤い上矢印表示を引き継ぎます。

オプションで繁体字中国語、英語、日本語を選んで再起動してください。初回の翻訳時に同意すると Qwen3-1.7B と実行用ファイル（約 1.87 GB）を取得します。以降はオフラインで翻訳できます。原文も確認してください。同名 DLL の相違、同じ楽曲 ID に対する異なる音源、明記された重大な競合を確認します。起動時および起動中も定期的に本フォークの更新を確認し、「更新 / 後で」の通知を表示します。更新を選ぶと署名検証後、待機時にインストールして管理ツールを再起動します。オプションで無効にできます。

[Windows x64 版とソースコードをダウンロード](https://github.com/rray1003/Safe-Diva-Mod-Manager/releases) · [クレジットとライセンス](THIRD_PARTY.md#ja) · [ビルドとテスト（英語）](BUILD.md)

『**初音ミク Project DIVA MEGA39’s+**』の Windows 向け非公式 MOD 管理ツールです。ゲームフォルダーにファイルを書き込む前にダウンロード内容を検査し、不足している前提 MOD の確認を支援します。ローカルのセーブデータは世代別に保存し、必要なときに復元できます。以下では、画面上のボタン名に日本語の意味を添えています。

**セーブデータ、設定、MOD はあらかじめオフラインの媒体にもバックアップしてください。** 誤検知や見逃しがあり、検出率 99% は実証されていません。ゲーム本体と Steam を使った実機検証も完了していません。静的な検査だけですべてのクラッシュ、悪意のある動作、セーブデータの初期化を予測することはできません。

### インストールと更新

1. Windows 11 22H2 以降の x64 環境で Microsoft Defender ウイルス対策を有効にし、正規に入手したゲームを用意します。このプロジェクトの Releases から `Safe-Diva-Mod-Manager-Setup.exe` をダウンロードし、SHA-256 を `SHA256SUMS.txt` と照合してください。.NET ランタイムは同梱されています。自己署名のため、Windows で「不明な発行元」と表示されることがあります。証明書の信頼設定は変更しません。
2. ほかの Diva Mod Manager を終了します。本ツールはユーザーごとに別のフォルダーにインストールされ、設定も独立しています。ゲームの `mods` フォルダーは旧版と共通です。ワンクリックインストールを選ぶと、現在のユーザーの `divamodmanager` リンクが本ツールに関連付けられます。旧版を開いて関連付けが変わった場合は、本ツールのワンクリック設定ボタンで再設定できます。
3. インストール後に **防護自我檢查**（保護機能のセルフチェック）を実行します。無害なテスト用アーカイブを作成し、Defender、ブロック規則、Windows Hello の利用可否を確認します。MOD はインストールされません。Safe Diva Mod Manager のショートカットから起動し、ゲームが見つからない場合は `DivaMegaMix.exe` を選択します。DivaModLoader の初回導入時に `dinput8.dll` が警告の対象になることがあります。先に入手元を確認してください。
4. この保護版の更新には本プロジェクトのインストーラーを使います。管理画面の更新確認先は引き続き Enomoto 版です。ダウンロードした上流版は別フォルダーに展開されます。保護版を上書きしないでください。アンインストール後もゲーム、MOD、本ツールが作成した個人データは残ります。

### ダウンロードと再開

GameBanana や DivaModArchive から MOD をダウンロード・更新できます。ZIP、7Z、RAR のドラッグ＆ドロップにも対応しています。従来どおり、画面の案内に従って MOD フォルダーを確認し、`config.toml` が複数ある場合は対象を選択してください。暗号化、分割、未対応形式のアーカイブは拒否されることがあります。

- GameBanana の 32 MiB 以上のファイルで、サイズが既知、強い ETag があり、HTTPS と範囲リクエストに対応している場合は、独立した 4 本の HTTP/1.1 接続を使います。小さいファイルは単一接続と分割方式を自動で切り替えます。サーバーが対応していない場合は互換性のある方式に切り替えます。低速状態が続くと再接続し、公式ミラーを再照会します。同じファイルを提供する別の公式ミラーがある場合のみ切り替えを試みます。速度は配信元、バージョン情報、回線状況に左右されます。
- ファイルサイズの約 2 倍に加え、展開用の空き容量を確保してください。再開に対応した大容量ファイルはダウンロード画面の **×** で一時停止し、同じファイルを選び直すと再開できます。配信元、サイズ、バージョン識別子、保存済みの各部分の SHA-256 を照合します。配信内容が変わっていれば最初から取得します。完了するまでインストールは始まりません。途中のデータを削除するには、管理ツールを閉じてインストール先の `Downloads\Partial` を削除します。

### 前提 MOD が不足している場合

スキャン前に導入済みの MOD 一覧を読み込みます。インストール前に GameBanana の要件、DivaModArchive の依存情報、`config.toml` の `dependencies`、`requires`、`required_mods` を照合します。記載のない依存関係、別名、バージョン、有効化の状態は別途確認してください。

- 不足している項目を選び、**複製名稱**（名前をコピー）で検索できます。一時停止してもダウンロード済みファイルは残ります。
- **一鍵下載全部**（すべてダウンロード）を押すと、導入済みの項目を再確認してから、順にダウンロード、スキャン、インストールを行います。GameBanana の Mods と DivaModArchive の投稿リンクに対応します。名前しかない場合は GameBanana で検索し、完全一致が 1 件だけでも確認を求めます。DivaModLoader は専用の導入手順に従います。
- ファイル選択や本人確認を求められたら案内に従ってください。キャンセル、ブロック、入手元不明、循環参照があると未完了の項目が表示されます。導入済みの前提 MOD は保持されます。完了すると元のインストールに戻ります。**略過缺少項目**（不足項目をスキップ）を選んでも安全上のブロックは解除されません。

### 警告が表示されたら

アーカイブを検査してから、一時フォルダーに展開した内容を検査します。DLL、実行ファイル、スクリプト、不審なファイルヘッダー、入れ子のアーカイブなど、警告の理由が表示されます。旧版の管理ツール、外部インストーラー、手動コピー、すでに導入済みの MOD は保護の対象外です。

- **封鎖此模組**（この MOD をブロック）または **封鎖此作者**（この作者をブロック）にチェックを入れ、**確認刪除**（削除を確定）または **取消安裝**（インストールを中止）で保存します。チェック中は除去処理や警告の無視はできません。解除は **Option → 封鎖清單**（ブロック一覧）から行います。配信サイトの ID を使用し、GameBanana では投稿者を基準にします。信頼できる ID がなければ該当の選択肢は表示されません。導入済み MOD は削除されません。
- **嘗試刪除風險檔案**（危険と判定されたファイルの削除を試みる）では、一時コピーを再検査して該当ファイルを取り除き、元のアーカイブと残った内容をすべて再スキャンします。ファイル一覧、リスク判定、起動とセーブへの影響も再確認します。削除済みの必須 DLL が設定から参照されている場合や検査が完了しない場合は停止します。除去後の MOD は確認後にのみインストールされ、一部の機能が失われる場合があります。
- **無視警告繼續安裝**（警告を無視して続行）は一部の規則による警告でのみ選択できます。Windows Hello で現在のユーザーをその都度確認します。PIN、指紋、顔認証などの方法は Windows が決定します。本ツールがパスワードや PIN を受け取ることはありません。認証のキャンセル、失敗、利用不可の場合は続行できません。
- Defender が脅威を検出した場合、安全なスキャン結果が得られない場合、ファイル構造に問題がある場合は解除できません。再スキャンでも脅威が確認されると、今回本ツールがダウンロードしたアーカイブ全体を削除します。すでに隔離されたファイルは Windows セキュリティの「保護の履歴」で確認できます。
- **確認刪除** の対象は今回本ツールで取得したアーカイブだけです。キャンセルすると警告画面に示された場所に残ります。手動で取り込んだ元ファイルは保持されます。

### セーブデータの監視と復元

MOD の導入・更新前に、セーブ先のパス、削除や上書きの可能性、起動設定、実行中や終了時の問題を示す手がかりを確認します。文字列やライブラリの特徴だけでは誤判定が起こり、作者の意図も断定できません。ローダーと管理ツールの更新には別の安全確認があります。

- インストール前と本ツールからゲームを起動する前に、対応するローカルセーブをバックアップし、SHA-256 を照合します。ファイルの消失、空ファイル化、前回より 25% を超えるサイズ減少、バックアップ失敗があれば操作を一時停止します。初回プレイでセーブが存在しない場合は起動前に確認します。正常な形式変更でも警告が出ることがあり、同じサイズのまま初期化された場合は見逃す可能性があります。
- `%APPDATA%` 配下の `SEGA\Project DIVA MEGA39's\Steam`、`DIVA`、`EDEN`、`MMFX` にある `.dat`、`.ldat`、`.sav`、`.bin` が対象です。独自の保存先、ほかの拡張子、クラウド上のデータ、ゲーム内の進行状況は確認できません。保存先の参考資料は [SteamDB](https://steamdb.info/app/1761390/ufs/) と[コミュニティガイド](https://gamebanana.com/tuts/15701)です。
- 本ツールから起動し、プレイ中も管理画面を閉じないでください。起動前から存在したファイルのサイズを 5 秒ごとに確認し、同一ファイルで 2 回連続して異常があれば通知します。終了後にも再確認します。プロセスが見つからない場合、起動直後の終了、異常な終了コードも通知します。Steam や別のショートカットから直接起動した場合は監視されません。
- **Option → 存檔備份**（セーブデータのバックアップ）から、今すぐバックアップ、フォルダーを開く、世代とファイルを選んで復元する操作ができます。復元前にゲームと Steam を閉じ、アカウント、形式、世代を照合してください。複数のファイルを使う場合は同時期の関連ファイルをまとめて確認します。復元時に内容を再検証し、既存ファイルがあれば `.before-restore-` を含む名前でコピーを残します。
- 保存先は `%LOCALAPPDATA%\SafeDivaModManager\SaveBackups` です。内容が同じなら前の世代を再利用し、古いバックアップは自動削除しません。空き容量を定期的に確認してください。同じユーザー権限で動くソフトウェアにバックアップも削除される可能性があるため、オフラインのコピーも保管してください。自動復元やゲームの強制終了は行いません。

### 開発の経緯と権利関係

[TekkaGB とコントリビューター](https://github.com/TekkaGB/DivaModManager) が原版の MOD 管理・ダウンロード機能を開発しました。[Enomoto とコントリビューター](dmm/README.md) は原版 v1.3.1 に複数選択、並べ替え、絞り込み、各種修正を加えました。**rray1003** が [Enomoto 版 1.3.1.35](https://github.com/enomoto-r02/DivaModManager-by-Enomoto/tree/0d3e5f78b56f5a85c360dd696b6b1c5e76271bd1) を基に本フォークを管理しています。2026 年 12 月 24 日に AI を活用してダウンロード、展開、スキャン、導入、更新、通知、認証、セーブ保護を変更しました。翌 25 日に原版のアイコン、プレビュー、読み込み画像を復元し、ライセンスと配布手順の説明を追加しました。

SEGA、クリプトン・フューチャー・メディア、原作者、上流の開発者、MOD 配信サイトから公式の承認や推奨を受けているものではありません。このフォークの不具合はアカウント情報、個人用パス、セーブ内容を除いて[本プロジェクトの Issues](https://github.com/rray1003/Safe-Diva-Mod-Manager/issues) にご報告ください。

管理ツールと本フォークの変更部分は [GNU GPL 第 3 版](LICENSE) に基づき無保証で提供します。再配布時は作者名、ライセンス、変更日を保持し、GPL に従って対応するソースコードを提供してください。ソースコードとビルドスクリプトはリリースタグとインストール先の `SafeDivaModManager-source.zip` にあります。SharpCompress、7-Zip、Inno Setup などには各自の条件が適用されます。[日本語の構成要素一覧](THIRD_PARTY.md#ja) とインストール先の `Licenses/THIRD_PARTY.md`、`Licenses/notices` を参照してください。

利用権限のある MOD の管理と個人のセーブデータのバックアップにお使いください。ゲーム本体、音楽、DLC、プレイヤーのセーブデータ、第三者の MOD は同梱していません。名称と商標は各権利者に帰属し、互換性と出典を示すために使用しています。ダウンロードと再配布には各作者およびサイトの条件が適用されます。
