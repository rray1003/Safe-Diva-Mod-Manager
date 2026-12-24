# Safe Diva Mod Manager 1.6
This modified GPL-3.0 fork is based on enomoto-r02/DivaModManager-by-Enomoto at 0d3e5f78b56f5a85c360dd696b6b1c5e76271bd1. All custom changes date to 2026-12-24. See Readme-TW.txt and dmm/LICENSE.

Use Windows 11 x64, .NET SDK 10.0.405, Windows tar, PowerShell and Inno Setup 6.7.3. Install dependencies from NuGet via dotnet restore. From this folder run

    ./Build.ps1 -ISCC "C:\Path\To\ISCC.exe"

The setup executable will be in ../outputs. Production builds must leave MODE_TESTS undefined. The project uses the included original 7-Zip binaries and SharpCompress for manifest checks. Signing is optional. Set SDMM_SIGNING_CERT to the thumbprint of a code signing certificate in CurrentUser/My for a signed build. The Inno language file comes from jrsoftware/issrc Files/Languages/ChineseTraditional.isl.

## QA

    dotnet publish dmm/DivaModManager -c Release -r win-x64 --self-contained true -p:DefineConstants=MODE_TESTS -o qa

Place simple nonempty test archives qa.7z and qa.rar in qa to enable both extra format tests. Run qa/DivaModManager.exe in an isolated test directory. The diagnostic build creates harmless fixtures and simulates dialog button clicks. The final line of qa/qa.txt should read DONE. Do not distribute the diagnostic build. The production --check option separately runs a harmless Defender and Windows Hello availability check. Optional diagnostic flags --live and --eicar verify GameBanana transfers and the official harmless EICAR test ZIP. The latter may create a Defender alert. Never run the sample. The archive list, API and test availability may change.

Run the QA build with --speed for simulated range transfers, validation, cancellation and truncation checks. Add --lighting to time a GameBanana lighting archive download and the subsequent scan in the isolated QA workspace.

The --speed suite includes ArchiveTests with mock endpoints for interrupted transfers, corrupt cache data, alternate mirrors and changed validators. The production large-file path is used for eligible GameBanana downloads of 32 MiB and above.

Public packaging revision 2026-12-25 replaces artwork and adds notices. Prebuilt graphics are included. Optional regeneration uses Python 3 with Pillow and make_assets.py. Use the matching release tag for the corresponding source. The 7-Zip executables are unmodified official 26.01 files. See THIRD_PARTY.md.
