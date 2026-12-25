# Safe Diva Mod Manager 1.7.5
This modified GPL-3.0 fork is based on enomoto-r02/DivaModManager-by-Enomoto at 0d3e5f78b56f5a85c360dd696b6b1c5e76271bd1. Custom changes date to 2026-12-24 and 2026-12-25. See Readme-TW.txt and dmm/LICENSE.

Use Windows 11 x64, .NET SDK 10.0.405, Windows tar, PowerShell and Inno Setup 6.7.3. Install dependencies from NuGet via dotnet restore. From this folder run

    ./Build.ps1 -ISCC "C:\Path\To\ISCC.exe"

The setup executable will be in ../../outputs/v1.7.5. Production builds must leave MODE_TESTS undefined. The project uses the included original 7-Zip binaries and SharpCompress for manifest checks. Signing is optional. Set SDMM_SIGNING_CERT to the thumbprint of a code signing certificate in CurrentUser/My for a signed build. The Inno language file comes from jrsoftware/issrc Files/Languages/ChineseTraditional.isl.

## QA

    dotnet publish dmm/DivaModManager -c Release -r win-x64 --self-contained true -p:DefineConstants=MODE_TESTS -o qa

Place simple nonempty test archives qa.7z and qa.rar in qa to enable both extra format tests. Run qa/DivaModManager.exe in an isolated test directory. The diagnostic build creates harmless fixtures and simulates dialog button clicks. The final line of qa/qa.txt should read DONE. Do not distribute the diagnostic build. The production --check option separately runs a harmless Defender and Windows Hello availability check. Optional diagnostic flags --live and --eicar verify GameBanana transfers and the official harmless EICAR test ZIP. The latter may create a Defender alert. Never run the sample. The archive list, API and test availability may change.

Run the QA build with --speed for simulated range transfers, validation, cancellation and truncation checks. Add --lighting to time a GameBanana lighting archive download and the subsequent scan in the isolated QA workspace.

The --speed suite includes ArchiveTests with mock endpoints for interrupted transfers, corrupt cache data, alternate mirrors and changed validators. The production large-file path is used for eligible GameBanana downloads of 32 MiB and above.

1.7.5 keeps the original assets from Enomoto 1.3.1.35 without regeneration. QA verifies all 17 packaged image hashes and the default preview in each UI language. Use the matching release tag for the corresponding source. The 7-Zip executables are unmodified official 26.01 files. See THIRD_PARTY.md.

## 1.7.5 local translation and updates (2026-12-25)

The optional translation model and native backends are fetched on demand and verified against SHA-256 in TranslationAssets.cs and LocalTranslation.cs. Do not bundle these files. Include Japanese language support in Inno Setup. Output is ../../outputs/v1.7.5. Publish both the installer and the .exe.sig detached signature on the matching stable vX.Y.Z release. ManagerUpdate pins the release signing public key. Independent forks must configure their own key and repository. When bumping versions update the project, installer and signing payload in Build.ps1.

Compatibility recognizes optional TOML [conflicts] entries keyed by mod name or ID and valued crash, startup_failure, save_loss or softlock. This is an extension of this fork. Generic conflicts alone do not establish severity.

2026-12-25 (1.7.1): Smaller installer, optional translation downloads and automatic update handoff. Test upgrades only in an isolated Windows profile. Verify restart, preserved settings, no task or protocol changes and no Windows reboot.

2026-12-25 (1.7.2): Restore upstream miku.ico and check existing files before upgrading. Test with Accessibility.dll locked and unlocked in an isolated folder.

2026-12-25 (1.7.4): Baby blue accents. Background release checks every five minutes (with ETag) pop up an Update / Later dialog even while the manager remains open; deferring shows a red upward arrow on the Option tab and update button.

2026-12-25 (1.7.5): Fix duplicate-instance startup crash (`Method requires System.Windows.Forms.`) by replacing `Microsoft.VisualBasic.Interaction.AppActivate` with Win32 window activation, and cleanly exit the duplicate process.
