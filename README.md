# CUT - Custom UAC Tools

![Platform](https://img.shields.io/badge/Platform-Windows%2010%20%7C%2011-0078D4?style=flat-square&logo=windows)
![Framework](https://img.shields.io/badge/.NET%20Framework-4.7.2-512BD4?style=flat-square&logo=dotnet)
![Language](https://img.shields.io/badge/Language-C%23%20WinForms-239120?style=flat-square)

**CUT（Custom UAC Tools）** 是一款專為 Windows 10 與 Windows 11 設計的自訂 UAC 外觀與數位簽章測試工具。透過內嵌範本與 `signtool`，使用者無需安裝 Windows SDK，即可快速自訂 UAC 視窗的顯示名稱、圖示與發行者憑證，並支援一鍵清理系統憑證與測試副本。

---

## 主要功能

* **免安裝開箱即用**：主程式內嵌 `test.exe`、`signtool_w10.exe`、`signtool_w11.exe`，啟動時自動偵測 Windows 10 / 11 版本並挑選對應的簽章工具。
* **一般權限執行 + 按需 UAC 提權**：主視窗以一般使用者權限（`asInvoker`）運行，啟動測試副本時能正常觸發藍色 UAC 視窗；僅在建立、匯入或移除本機系統憑證時透過 UAC 提升指令權限。
* **受保護範本機制**：原始 `test.exe` 與 `signtool` 核心檔案自動設為隱藏並受到保護，每次建立都會自動複製出 `test1.exe`、`test2.exe`... 副本進行修改與簽章。
* **自訂 UAC 外觀**：
  * 自訂 UAC 顯示名稱（寫入 PE `FileDescription` / `ProductName`）。
  * 自訂程式圖示（支援 `.ico`、`.png`、`.jpg`、`.bmp`、`.gif`，自動轉換多尺寸圖示並支援拖曳載入）。
* **副本與憑證右鍵管理**：
  * **副本清單**：支援雙擊執行、右鍵修改名稱與圖示（可自動重新簽章）、開啟檔案位置、刪除單一或清空全部副本。
  * **憑證清單**：支援雙擊檢視憑證、右鍵套用發行者名稱、複製指紋、移除單一憑證或一鍵清理所有追蹤憑證。
* **介面客製化與多語言**：
  * **主題切換**：支援「依照系統設定」、「淺色模式」、「深色模式」（含 Windows 10/11 原生深色標題列）。
  * **按鈕樣式**：Win11 預設開啟圓角按鈕，Win10 預設關閉，皆可隨時於選單切換。
  * **多語言系統**：內建繁體中文（`zh-TW`）與英文（`en-US`），支援匯出語言範本並放入自訂 `.lang` 檔即時切換。

---

## 系統需求

* **作業系統**：Win10 以上（64 位元或 32 位元）
* **執行階段**：.NET Framework 4.7.2 以上（Windows 10 1803+ 與 Windows 11 皆已內建）

> 本版本不支援 Win8.1以下的系統；由於Win7系統需要安裝補丁，Win8的signtool指令不全，故暫不支援，作者有機會會嘗試
做看看
---

## 快速上手

1. 從 [Releases](https://github.com/WESS9900/Custom-UAC-Tools/releases) 下載 `CUT.exe` 並直接雙擊開啟（**請勿**以系統管理員身分執行，否則測試副本不會跳出 UAC 視窗）。
2. 在「**建立簽章**」分頁輸入：
   * **UAC 顯示名稱**：UAC 視窗中顯示的程式名稱。
   * **自訂圖示**：瀏覽或直接將圖片／`.ico` 拖曳進視窗（留空則保留原圖示）。
   * **發行者名稱與憑證密碼**：用來建立自簽程式碼簽署憑證並加入系統受信任根區。
3. 點擊「**建立副本並簽章**」，在跳出的 PowerShell UAC 視窗按「**是**」以完成憑證信任。
4. 點擊「**啟動最新副本**」即可預覽自訂的藍色 UAC 視窗效果。
5. 測試完畢後，點擊「**一鍵清理**」即可移除本工具建立的所有系統憑證與 `testN.exe` 副本。

---

## 工作目錄結構

所有設定、憑證、語言檔與測試副本皆存放於使用者「文件」資料夾下的 `cut_files`（預設不隱藏，僅核心執行檔隱藏防誤刪）：

```text
Documents\cut_files\
├── lang\
│   ├── zh-TW.lang          # 繁體中文語言檔
│   └── en-US.lang          # 英文語言檔
├── UAC_pfx\
│   ├── <Name>_UAC.cer      # 匯出的公鑰憑證
│   ├── <Name>_UAC.pfx      # 匯出的簽章私鑰憑證
│   └── _certs.log          # 本工具追蹤的憑證指紋紀錄（供一鍵清理使用）
├── settings.ini            # 主題、圓角按鈕、語言與資料夾隱藏設定
├── test.exe                # [隱藏] 受保護的原始範本
├── signtool_w10.exe        # [隱藏] Windows 10 簽章工具
├── signtool_w11.exe        # [隱藏] Windows 11 簽章工具
└── test1.exe, test2.exe... # 建立的測試副本
```

---

## 從原始碼建置

1. 使用 Visual Studio 開啟專案，確認目標 Framework 為 **`.NET Framework 4.7.2`**。
2. 確認 `app.manifest` 的執行權限為 `asInvoker`。
3. 確認以下檔案已設為 **內嵌資源（Embedded Resource）**：
   * `Embedded\test.exe`
   * `Embedded\signtool_w10.exe`
   * `Embedded\signtool_w11.exe`
   * `icon_256.ico`
   * `icon_about.ico`
4. 切換至 `Release` 組態並執行 **建置 → 重建方案**。

---

## 作者與連結

* **Author**: **wess_99**
* **GitHub**: [https://github.com/WESS9900/Custom-UAC-Tools](https://github.com/WESS9900/Custom-UAC-Tools)
* **YouTube**: [https://www.youtube.com/@wess_9034](https://www.youtube.com/@wess_9034)
