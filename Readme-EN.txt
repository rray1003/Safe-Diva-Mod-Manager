Safe Diva Mod Manager 1.7.5

Windows 11 22H2+ x64 with Microsoft Defender. 1.7.5 fixes a crash (`Method requires System.Windows.Forms.`) when launching a second instance while the manager is already running. Click Translate and approve the optional Qwen3-1.7B and engine download (about 1.87 GB) for offline translation. Switch languages in Options and restart. Machine translations may be incorrect. Check installation order and save instructions against the original. Checks include conflicting DLL builds, song audio IDs and declared serious conflicts. No guarantee of compatibility. Startup and periodic background checks monitor this fork’s GitHub releases and pop up an Update / Later prompt when a new version is available; choosing Later displays a red upward arrow on the Option tab. Updates verify signatures, install when idle and restart the manager. Disable in Options.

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
