# Safe Diva Mod Manager

**給《初音未來 Project DIVA Mega Mix+》Windows 玩家的非官方模組管理器。** 在模組寫入遊戲資料夾前檢查下載內容，協助找出缺少的前置模組，並保留可還原的本機存檔版本。

[下載 Windows x64 安裝檔與原始碼](https://github.com/rray1003/Safe-Diva-Mod-Manager/releases) · [繁體中文使用說明](Readme-TW.txt) · [建置及測試](BUILD.md) · [作者與第三方授權](THIRD_PARTY.md)

## 這個版本從哪裡來

1. **TekkaGB 與貢獻者** 開發了 [Diva Mod Manager](https://github.com/TekkaGB/DivaModManager)。原作提供模組管理與下載的基礎。
2. **Enomoto（enomoto-r02）與貢獻者** 從原作 v1.3.1 延伸出 [DivaModManager-by-Enomoto](https://github.com/enomoto-r02/DivaModManager-by-Enomoto)，增加多選、排序、篩選與多項修正。詳見[上游原始說明](dmm/README.md)。
3. **rray1003** 維護這個獨立分支，直接基於 Enomoto 1.3.1.35 的 [0d3e5f7](https://github.com/enomoto-r02/DivaModManager-by-Enomoto/tree/0d3e5f78b56f5a85c360dd696b6b1c5e76271bd1)。2026-12-24 以 AI 協助修改下載、解壓、掃描、安裝、更新、提示和存檔保護流程。2026-12-25 公開版更換圖示、預覽及載入圖，補充授權與打包文件。

本專案與 SEGA、Crypton Future Media、原作及上游維護者、模組網站均無官方隸屬或背書關係。請將此分支的問題回報到[本專案 Issues](https://github.com/rray1003/Safe-Diva-Mod-Manager/issues)，並移除帳號、個人路徑和存檔內容。

## 用法與限制

1. 準備 Windows 11 22H2 以上 x64、已啟用的 Microsoft Defender，以及合法取得的遊戲。安裝前請先另存一份離線備份。選用一鍵安裝會更改目前使用者的 divamodmanager 連結關聯。
2. 從 Releases 下載安裝檔，核對 SHA-256。此版本自簽，Windows 可能顯示未知發行者。安裝後執行「防護自我檢查」，從 Safe Diva Mod Manager 開啟，必要時選取 DivaMegaMix.exe。
3. 可從 GameBanana、DivaModArchive 取得模組或匯入壓縮檔。符合條件的大檔支援分段和續傳。可檢視缺少的前置模組、複製名稱或一鍵下載支援的項目。未宣告的依賴可能無法辨識。
4. 安裝前檢查壓縮檔與暫存內容。可封鎖模組或作者。嘗試刪除風險檔案後會完整複掃。部分警告須經 Windows Hello 驗證才可略過，Defender 確認的威脅不能略過。
5. 從本管理器啟動遊戲並保持開啟，才能在執行期間監看支援的存檔。還原前關閉遊戲與 Steam，在 Option → 存檔備份 選擇正確的帳號及版本。

**掃描有誤判和漏判的可能，未證實 99% 攔截率。** 靜態檢查無法預測所有當機、惡意行為或同大小的存檔重置。本機備份可能與原檔一起受損。尚未完成遊戲與 Steam 實機驗證。請用本頁 Releases 更新防護版，內建上游更新檢查仍指向 Enomoto。

## 授權與用途

管理器與本分支修改依 [GNU GPL 第 3 版](LICENSE) 提供，無任何擔保。再散布時請保留作者、授權和修改日期，並依 GPL 提供對應原始碼。第三方元件保留各自條款。原始碼與建置腳本見對應版本標籤及安裝目錄的 SafeDivaModManager-source.zip。

僅供管理有權使用的模組與備份個人存檔。未附遊戲本體、角色立繪、音樂、DLC、玩家存檔或第三方模組。遊戲、角色、服務名稱及商標歸各權利人所有，僅用於說明相容性及來源。模組下載或再散布須另遵守作者與平台條款。

**English** • Unofficial GPLv3 fork of TekkaGB’s Diva Mod Manager via Enomoto 1.3.1.35, maintained by rray1003. Adds pre-install checks, dependency assistance and local save backups. No endorsement or security guarantee. See the credits and build instructions linked above.
