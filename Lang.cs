using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace CUT
{
    internal class LangEntry
    {
        public string Code { get; set; }
        public string DisplayName { get; set; }
        public string FilePath { get; set; }
    }

    internal static class Lang
    {
        public const string DefaultCode = "zh-TW";
        public const string EnglishCode = "en-US";
        public static string CurrentCode { get; private set; } = DefaultCode;

        private static readonly Dictionary<string, string> _zhTW = BuildZhTW();
        private static readonly Dictionary<string, string> _enUS = BuildEnUS();
        private static Dictionary<string, string> _base = _zhTW;
        private static Dictionary<string, string> _overrides = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        private static Dictionary<string, string> BuildZhTW()
        {
            return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "_lang_name", "繁體中文" },

                { "app.title", "CUT - 自訂 UAC 工具" },
                { "msg.unsupported.title", "不支援的作業系統" },
                { "msg.unsupported.win7", "此版本（.NET Framework 4.7.2）不支援 Windows 7，僅支援 Windows 10 與 Windows 11。\n\n如需在 Windows 7 使用，請改用 .NET Framework 3.5 專用版本。" },
                { "msg.unsupported.other", "目前作業系統：{0}\n此版本僅支援 Windows 10 與 Windows 11。" },

                { "menu.file", "檔案(&F)" },
                { "menu.file.import", "匯入 / 更換範本 test.exe..." },
                { "menu.file.openWork", "開啟工作資料夾 (cut_files)" },
                { "menu.file.openCert", "開啟憑證資料夾 (UAC_pfx)" },
                { "menu.file.exit", "離開(&X)" },

                { "menu.manage", "管理(&M)" },
                { "menu.manage.create", "建立副本並簽章" },
                { "menu.manage.launchLatest", "啟動最新副本" },
                { "menu.manage.refresh", "重新整理清單" },
                { "menu.manage.roundedButtons", "按鈕圓角樣式" },
                { "menu.manage.hideWorkDir", "隱藏工作資料夾 (cut_files)" },
                { "menu.manage.hideCoreFiles", "重新隱藏核心檔案 (test / signtool)" },

                { "menu.clean", "清理(&C)" },
                { "menu.clean.clearCopies", "清空所有副本 (保留 test.exe)" },
                { "menu.clean.removeCurrentCert", "移除目前發行者名稱憑證" },
                { "menu.clean.clearAllCerts", "清空全部自訂憑證" },
                { "menu.clean.all", "一鍵清理（憑證 + 副本）" },

                { "menu.lang", "語言(&L)" },
                { "menu.lang.exportTemplate", "匯出目前語言範本..." },
                { "menu.lang.openDir", "開啟語言資料夾 (lang)" },

                { "menu.theme", "主題(&T)" },
                { "menu.theme.system", "依照系統設定" },
                { "menu.theme.light", "淺色模式" },
                { "menu.theme.dark", "深色模式" },

                { "menu.about", "關於(&A)" },
                { "menu.about.software", "關於此軟體(&A)..." },
                { "menu.about.system", "關於系統(&S)..." },

                // 右鍵選單
                { "ctx.copy.run", "執行" },
                { "ctx.copy.edit", "修改 UAC 名稱與圖示..." },
                { "ctx.copy.openLoc", "開啟檔案位置" },
                { "ctx.copy.delete", "刪除副本" },

                { "ctx.cert.view", "檢視憑證內容" },
                { "ctx.cert.usePublisher", "套用至發行者欄位" },
                { "ctx.cert.copyThumb", "複製指紋" },
                { "ctx.cert.openLoc", "開啟檔案位置" },
                { "ctx.cert.remove", "移除憑證" },

                // 修改副本視窗
                { "edit.title", "修改副本名稱與圖示" },
                { "edit.target", "目標檔案：{0}" },
                { "edit.iconHint", "留空則保留目前圖示（支援 .ico / .png / .jpg / .bmp / .gif）" },
                { "edit.resign", "修改後自動重新簽章（否則原簽章會失效）" },
                { "edit.certSelect", "簽章憑證：" },
                { "edit.noPfx", "（UAC_pfx 中找不到 .pfx，無法自動重新簽章）" },
                { "edit.btnSave", "套用修改" },
                { "edit.btnCancel", "取消" },

                { "tab.build", "建立簽章" },
                { "tab.manage", "副本與憑證" },
                { "tab.log", "執行記錄" },

                { "btn.importTemplate", "匯入範本" },
                { "btn.browse", "瀏覽..." },
                { "btn.clear", "清除" },
                { "btn.create", "建立副本並簽章" },
                { "btn.launchLatest", "啟動最新副本" },
                { "btn.cleanAll", "一鍵清理" },
                { "btn.runSelected", "執行選取" },
                { "btn.deleteSelected", "刪除選取" },
                { "btn.clearCopies", "清空副本" },
                { "btn.refresh", "重新整理" },
                { "btn.removeSelected", "移除選取" },
                { "btn.removeByName", "移除目前名稱憑證" },
                { "btn.clearCerts", "清空全部憑證" },
                { "btn.copyLog", "複製記錄" },
                { "btn.clearLog", "清空記錄" },
                { "btn.ok", "確定" },
                { "btn.copyInfo", "複製資訊" },
                { "btn.close", "關閉" },

                { "sec.appear", "UAC 外觀設定" },
                { "sec.cert", "數位簽章憑證" },
                { "sec.copies", "測試副本（不含受保護的 test.exe，雙擊可啟動、右鍵可編輯）" },
                { "sec.certs", "已建立憑證（{0}）" },

                { "lbl.desc", "UAC 顯示名稱：" },
                { "lbl.icon", "自訂圖示：" },
                { "lbl.iconHint", "支援 .ico / .png / .jpg / .bmp / .gif，可直接拖曳進視窗" },
                { "lbl.certName", "發行者名稱：" },
                { "lbl.certPwd", "憑證密碼：" },

                { "chk.showPwd", "顯示密碼" },
                { "chk.launchAfter", "建立完成後立即啟動測試" },
                { "chk.timestamp", "加入網路時間戳記" },

                { "col.fileName", "檔名" },
                { "col.uacDesc", "UAC 顯示名稱" },
                { "col.size", "大小" },
                { "col.modified", "修改時間" },
                { "col.certFile", "憑證檔名" },
                { "col.subject", "發行者 Subject" },
                { "col.thumbprint", "指紋 (Thumbprint)" },

                { "tpl.ready", "範本 test.exe 已就緒（{0} KB，核心檔已隱藏保護）" },
                { "tpl.missing", "找不到範本 {0}（請點擊匯入）" },
                { "tpl.nextLine", "下次輸出：{0}  |  簽章工具：{1}" },
                { "tpl.toolMissing", "未找到" },

                { "tool.src.w11", "內建 Win11 ({0})" },
                { "tool.src.w11App", "同目錄 Win11 ({0})" },
                { "tool.src.w10", "內建 Win10 ({0})" },
                { "tool.src.w10App", "同目錄 Win10 ({0})" },
                { "tool.src.fallback", "備援 ({0})" },
                { "tool.src.fallbackApp", "同目錄備援 ({0})" },
                { "tool.src.workDir", "工作目錄 ({0})" },
                { "tool.src.appDir", "同目錄 ({0})" },
                { "tool.src.sdk", "Windows SDK ({0})" },
                { "tool.src.sdkX86", "Windows SDK x86 ({0})" },

                { "status.ready", "就緒" },
                { "status.readyWithTool", "就緒（{0}）" },
                { "status.copies", "副本：{0}" },
                { "status.logTooltip", "點擊可檢視完整執行記錄" },
                { "status.logCopied", "已複製執行記錄到剪貼簿。" },
                { "status.logCleared", "已清空執行記錄。" },

                { "about.sw.title", "關於此軟體" },
                { "about.sw.header", "CUT - 自訂 UAC 與數位簽章工具" },
                { "about.sw.ver", "版本：v{0}（.NET Framework 4.7.2 Windows Forms）" },
                { "about.sw.body", "主要功能：\r\n• 支援系統：Windows 10 / Windows 11（自動偵測並切換對應 signtool）。\r\n• 一般權限執行：主視窗預設不提權，啟動 testN.exe 可正常觸發藍色 UAC 視窗；建立與移除憑證時才透過 UAC 提升指令權限。\r\n• 受保護範本：原始 test.exe 與 signtool 設為隱藏且不修改，每次自動複製出 test1 / test2... 副本。\r\n• 外觀與主題：自訂 UAC 名稱與圖示，支援深色／淺色／跟隨系統主題與圓角按鈕。\r\n• 多語言擴充：內建 zh-TW 與 en-US，可於 lang 資料夾加入其他 *.lang 並即時切換。\r\n\r\n工作目錄：{0}\r\n語言目錄：{1}" },
                { "about.sw.by", "By {0}" },

                { "about.sys.title", "關於系統" },
                { "about.sys.header", "系統環境與簽章工具偵測" },
                { "sys.os", "作業系統：" },
                { "sys.build", "系統組建：" },
                { "sys.arch", "系統架構：" },
                { "sys.proc", "處理程序：" },
                { "sys.net", ".NET 版本：" },
                { "sys.admin", "管理員權限：" },
                { "sys.workDir", "工作目錄：" },
                { "sys.rounded", "按鈕圓角：" },
                { "sys.theme", "介面主題：" },
                { "sys.lang", "介面語言：" },
                { "sys.w10Tool", "內建 Win10 工具：" },
                { "sys.w11Tool", "內建 Win11 工具：" },
                { "sys.activeTool", "目前選用工具：" },
                { "sys.activeToolPath", "工具完整路徑：" },

                { "sys.x64", "64 位元 (x64)" },
                { "sys.x86", "32 位元 (x86)" },
                { "sys.bit64", "64 位元" },
                { "sys.bit32", "32 位元" },
                { "sys.yesAdmin", "是（高權限，testN.exe 可能不會跳出 UAC）" },
                { "sys.noAdminNormal", "否（一般權限，啟動 testN.exe 可正常觸發 UAC）" },
                { "sys.hidden", "[隱藏]" },
                { "sys.visible", "[顯示]" },
                { "sys.on", "開啟" },
                { "sys.off", "關閉" },
                { "sys.toolReady", "已就緒 ({0})" },
                { "sys.toolMissing", "未放置" },
                { "sys.notFound", "找不到 signtool.exe" },

                { "dlg.confirm", "確認" },
                { "dlg.tip", "提示" },
                { "dlg.infoCopied", "已複製系統資訊到剪貼簿。" },
                { "dlg.replaceTpl.title", "確認更換範本" },
                { "dlg.replaceTpl.body", "{0} 已存在。\n確定要用 \"{1}\" 覆蓋範本嗎？" },
                { "dlg.deleteCopy.title", "確認刪除" },
                { "dlg.deleteCopy.body", "確定要刪除副本 \"{0}\" 嗎？" },
                { "dlg.clearCopies.title", "確認清空副本" },
                { "dlg.clearCopies.body", "確定要刪除全部 {0} 個測試副本嗎？\n（test.exe 與 signtool 核心檔案皆會保留）" },
                { "dlg.removeNameCert.title", "確認移除憑證" },
                { "dlg.removeNameCert.body", "確定要移除本機「個人」與「受信任的根憑證授權單位」中所有 CN={0} 的憑證嗎？\n（執行時將透過 UAC 提升指令權限）" },
                { "dlg.removeCert.title", "確認移除" },
                { "dlg.removeCert.body", "確定要移除憑證 \"{0}\" 嗎？\n（執行時將透過 UAC 提升指令權限）" },
                { "dlg.clearCerts.title", "確認清空憑證" },
                { "dlg.clearCerts.body", "確定要清除本工具建立的所有憑證嗎？\n將同時從系統憑證庫與 UAC_pfx 資料夾移除。" },
                { "dlg.cleanAll.title", "確認一鍵清理" },
                { "dlg.cleanAll.body", "確定要執行「一鍵清理」嗎？\n\n• 移除所有自訂憑證（系統個人區、受信任根區、UAC_pfx）\n• 刪除所有測試副本（目前 {0} 個 test1/2/3...）\n\n※ 核心檔案 test.exe 與 signtool 將安全保留。" },
                { "dlg.exportLang.ok", "已匯出語言範本至：\n{0}\n\n可複製改名為其他語言（例如 ja-JP.lang），修改等號右側文字後即可在「語言」選單中切換。" },

                { "ofd.exe.filter", "執行檔 (*.exe)|*.exe" },
                { "ofd.exe.title", "選擇要匯入作為範本 (test.exe) 的執行檔" },
                { "ofd.img.filter", "圖示與圖片 (*.ico;*.png;*.jpg;*.jpeg;*.bmp;*.gif)|*.ico;*.png;*.jpg;*.jpeg;*.bmp;*.gif|所有檔案 (*.*)|*.*" },
                { "ofd.img.title", "選擇自訂圖示或圖片" },
                { "sfd.lang.title", "匯出語言範本檔" },
                { "sfd.lang.filter", "語言檔 (*.lang)|*.lang|所有檔案 (*.*)|*.*" },

                { "log.osDetected", "系統偵測：{0} (Build {1})" },
                { "log.adminState", "權限狀態：{0}" },
                { "log.adminElevatedHint", "[提示] 目前主程式以管理員身分執行，直接啟動 testN.exe 可能不會跳出 UAC 視窗；建議改以一般權限啟動。" },
                { "log.toolSelected", "簽章工具：{0} -> {1}" },
                { "log.toolMissingWarn", "[警告] 找不到 signtool，請放入 {0}\\signtool_w10.exe 或 signtool_w11.exe。" },
                { "log.tplMissingHint", "[提示] 尚未偵測到範本 {0}，請按「匯入範本」。" },
                { "log.refreshed", "已重新整理清單。" },
                { "log.roundedChanged", "按鈕圓角樣式已切換為：{0}" },
                { "log.themeChanged", "介面主題已切換為：{0}" },
                { "log.langChanged", "介面語言已切換為：{0}" },
                { "log.coreHidden", "已重新將核心檔案設為隱藏。" },
                { "log.dirHiddenOn", "已將 {0} 設為隱藏。" },
                { "log.dirHiddenOff", "已取消 {0} 的隱藏屬性。" },
                { "log.dirHiddenErr", "[錯誤] 切換隱藏狀態失敗：{0}" },
                { "log.openDirErr", "[錯誤] 無法開啟資料夾：{0}" },
                { "log.coreAlready", "[提示] 所選檔案已經是受保護的核心檔案。" },
                { "log.tplImported", "已匯入並隱藏範本：{0}" },
                { "log.tplImportErr", "[錯誤] 匯入範本失敗：{0}" },
                { "log.fileNotFound", "[錯誤] 找不到檔案：{0}" },
                { "log.launched", "已啟動：{0}" },
                { "log.uacCanceled", "使用者已取消 UAC 授權：{0}" },
                { "log.launchErr", "[錯誤] 啟動失敗：{0}" },
                { "log.noCopies", "[提示] 目前尚未建立任何 test1/2/3... 副本。" },
                { "log.selectCopyFirst", "[提示] 請先在副本清單中選取一筆項目。" },
                { "log.deletedCopy", "已刪除副本：{0}" },
                { "log.deleteCopyErr", "[失敗] 無法刪除 {0}：{1}" },
                { "log.clearCopiesEmpty", "[提示] 目前沒有 test1/2/3... 副本需要清理。" },
                { "log.clearCopiesDone", "已刪除副本 {0} 個（失敗 {1} 個，核心檔已保留）。" },
                { "log.errNoTpl", "[錯誤] 找不到範本 {0}，請先匯入 test.exe！" },
                { "log.errEmptyCert", "[錯誤] 請填寫「發行者名稱」與「憑證密碼」！" },
                { "log.errBadCertName", "[錯誤] 發行者名稱不可包含引號、檔名禁用字元或憑證特殊符號！" },
                { "log.errBadCertPwd", "[錯誤] 憑證密碼請勿包含雙引號 (\")！" },
                { "log.errNoIcon", "[錯誤] 找不到圖示來源檔案：{0}" },
                { "log.stepUseTool", "使用簽章工具：{0}" },
                { "log.step1Copy", "[1/4] 複製範本 test.exe -> {0}" },
                { "log.step2Res", "[2/4] 正在套用 UAC 外觀設定至 {0} ..." },
                { "log.step2Skip", "[2/4] 沿用範本原描述與圖示。" },
                { "log.step2Err", "[失敗] 更新 EXE 資源失敗：{0}" },
                { "log.step3Cert", "[3/4] 建立憑證 ({0}) 並加入系統信任區..." },
                { "log.uacElevatingCert", "      正在透過 UAC 請求管理員權限以建立並信任憑證..." },
                { "log.uacCertCanceled", "[取消] 使用者已取消 UAC 授權，未建立或匯入憑證。" },
                { "log.step3CertErr", "[失敗] 建立或匯入憑證失敗：{0}" },
                { "log.step3NoFiles", "[失敗] 未偵測到匯出的憑證檔 (.pfx / .cer)。" },
                { "log.step3Ok", "      憑證已信任，指紋：{0}" },
                { "log.step4Sign", "[4/4] 正在簽署 {0} ..." },
                { "log.step4Err", "[失敗] 數位簽章失敗：{0}" },
                { "log.createDone", "[完成] 已建立並簽署 {0}（範本 test.exe 未受影響）" },
                { "log.editStart", "正在修改副本：{0} ..." },
                { "log.editDone", "[完成] 已更新 {0} 並重新簽章。" },
                { "log.editDoneUnsigned", "[完成] 已更新 {0}（未重新簽章，UAC 將顯示未知發行者）。" },
                { "log.editErr", "[失敗] 修改副本失敗：{0}" },
                { "log.certApplied", "已套用發行者名稱：{0}" },
                { "log.thumbCopied", "已複製憑證指紋：{0}" },
                { "log.openCertErr", "[錯誤] 無法開啟憑證檔案：{0}" },
                { "log.exception", "[錯誤] {0}" },
                { "log.cleanupPartial", "已自動刪除未完成的副本：{0}" },
                { "log.errInputCertName", "[錯誤] 請先於「發行者名稱」輸入要移除的憑證名稱。" },
                { "log.uacElevatingRemove", "正在透過 UAC 請求管理員權限以移除系統憑證..." },
                { "log.uacRemoveCanceled", "[取消] 使用者已取消 UAC 授權，系統憑證與本機紀錄已保留。" },
                { "log.removeNameDone", "移除 CN={0} 完成：個人 {1} 張、根憑證 {2} 張。" },
                { "log.removeCertErr", "[失敗] 移除憑證失敗：{0}" },
                { "log.selectCertFirst", "[提示] 請先在憑證清單中選取一筆項目。" },
                { "log.removeCertDone", "已移除憑證 {0}（個人 {1} 張、根憑證 {2} 張）。" },
                { "log.clearCertsSummary", "個人 {0} 張、根憑證 {1} 張、憑證檔 {2} 個" },
                { "log.clearCertsDone", "清空憑證完成：{0}" },
                { "log.clearCertsErr", "[失敗] 清空憑證失敗：{0}" },
                { "log.cleanAllCertOk", "[一鍵清理] 憑證：{0}" },
                { "log.cleanAllCertErr", "[一鍵清理][警告] 憑證清理失敗：{0}" },
                { "log.cleanAllCanceled", "[一鍵清理] 已取消 UAC 授權，系統憑證與測試副本皆未刪除。" },
                { "log.cleanAllCopyDone", "[一鍵清理] 副本：已刪除 {0} 個（失敗 {1} 個，核心檔已保留）。" },
                { "log.iconLoaded", "已載入圖示來源：{0}" },
                { "log.exportLangErr", "[錯誤] 匯出語言範本失敗：{0}" },
                { "log.psLaunchFail", "無法啟動提升權限的 PowerShell。" },

                //版本更新
                { "menu.manage.autoCheckUpdate", "啟動時自動檢查更新" },
                { "menu.about.checkUpdate", "檢查更新(&U)..." },
                { "upd.title", "檢查更新" },
                { "upd.checking", "正在連線 GitHub 檢查最新版本..." },
                { "upd.available", "發現新版本：{0}" },
                { "upd.upToDate", "目前已是最新版本！" },
                { "upd.noRelease", "GitHub 上目前尚未發布任何版本。" },
                { "upd.failed", "檢查更新失敗：{0}" },
                { "upd.verLine", "目前版本：v{0}   |   最新版本：{1}" },
                { "upd.preTag", "（預覽版 Pre-release）" },
                { "upd.published", "發布時間：{0}" },
                { "upd.notes", "更新說明：" },
                { "upd.noNotes", "（此版本未填寫更新說明）" },
                { "upd.btnOpenPage", "前往 Releases 頁面" },
                { "upd.btnDownloadExe", "下載 {0}" },
                { "log.autoUpdateChanged", "啟動時自動檢查更新已切換為：{0}" },
                { "log.updChecking", "正在檢查更新..." },
                { "log.updFound", "發現新版本：{0}（目前 v{1}）" },
                { "log.updLatest", "目前版本 v{0} 已是最新。" },
                { "log.updErr", "[警告] 檢查更新失敗：{0}" },
            };
        }

        private static Dictionary<string, string> BuildEnUS()
        {
            return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "_lang_name", "English" },

                { "app.title", "CUT - Custom UAC Tool" },
                { "msg.unsupported.title", "Unsupported Operating System" },
                { "msg.unsupported.win7", "This build (.NET Framework 4.7.2) does not support Windows 7. Only Windows 10 and Windows 11 are supported.\n\nPlease use the dedicated .NET Framework 3.5 build for Windows 7." },
                { "msg.unsupported.other", "Current OS: {0}\nThis version only supports Windows 10 and Windows 11." },

                { "menu.file", "File(&F)" },
                { "menu.file.import", "Import / Replace test.exe Template..." },
                { "menu.file.openWork", "Open Work Folder (cut_files)" },
                { "menu.file.openCert", "Open Certificates Folder (UAC_pfx)" },
                { "menu.file.exit", "Exit(&X)" },

                { "menu.manage", "Manage(&M)" },
                { "menu.manage.create", "Create Copy & Sign" },
                { "menu.manage.launchLatest", "Launch Latest Copy" },
                { "menu.manage.refresh", "Refresh Lists" },
                { "menu.manage.roundedButtons", "Rounded Buttons" },
                { "menu.manage.hideWorkDir", "Hide Work Folder (cut_files)" },
                { "menu.manage.hideCoreFiles", "Re-hide Core Files (test / signtool)" },

                { "menu.clean", "Clean(&C)" },
                { "menu.clean.clearCopies", "Clear All Copies (keep test.exe)" },
                { "menu.clean.removeCurrentCert", "Remove Current Publisher Cert" },
                { "menu.clean.clearAllCerts", "Clear All Custom Certs" },
                { "menu.clean.all", "Clean All (Certs + Copies)" },

                { "menu.lang", "Language(&L)" },
                { "menu.lang.exportTemplate", "Export Current Language Template..." },
                { "menu.lang.openDir", "Open Language Folder (lang)" },

                { "menu.theme", "Theme(&T)" },
                { "menu.theme.system", "Follow System" },
                { "menu.theme.light", "Light Mode" },
                { "menu.theme.dark", "Dark Mode" },

                { "menu.about", "About(&A)" },
                { "menu.about.software", "About Software(&A)..." },
                { "menu.about.system", "About System(&S)..." },

                // Context menus
                { "ctx.copy.run", "Run" },
                { "ctx.copy.edit", "Edit UAC Name & Icon..." },
                { "ctx.copy.openLoc", "Open File Location" },
                { "ctx.copy.delete", "Delete Copy" },

                { "ctx.cert.view", "View Certificate" },
                { "ctx.cert.usePublisher", "Use as Publisher Name" },
                { "ctx.cert.copyThumb", "Copy Thumbprint" },
                { "ctx.cert.openLoc", "Open File Location" },
                { "ctx.cert.remove", "Remove Certificate" },

                // Edit Copy Dialog
                { "edit.title", "Edit Copy Name & Icon" },
                { "edit.target", "Target File: {0}" },
                { "edit.iconHint", "Leave blank to keep current icon (.ico/.png/.jpg/.bmp/.gif)" },
                { "edit.resign", "Auto re-sign after editing (recommended)" },
                { "edit.certSelect", "Certificate:" },
                { "edit.noPfx", "(No .pfx found in UAC_pfx for re-signing)" },
                { "edit.btnSave", "Apply" },
                { "edit.btnCancel", "Cancel" },

                { "tab.build", "Build & Sign" },
                { "tab.manage", "Copies & Certs" },
                { "tab.log", "Log" },

                { "btn.importTemplate", "Import" },
                { "btn.browse", "Browse..." },
                { "btn.clear", "Clear" },
                { "btn.create", "Create Copy & Sign" },
                { "btn.launchLatest", "Launch Latest" },
                { "btn.cleanAll", "Clean All" },
                { "btn.runSelected", "Run" },
                { "btn.deleteSelected", "Delete" },
                { "btn.clearCopies", "Clear Copies" },
                { "btn.refresh", "Refresh" },
                { "btn.removeSelected", "Remove" },
                { "btn.removeByName", "Remove by Name" },
                { "btn.clearCerts", "Clear All Certs" },
                { "btn.copyLog", "Copy Log" },
                { "btn.clearLog", "Clear Log" },
                { "btn.ok", "OK" },
                { "btn.copyInfo", "Copy Info" },
                { "btn.close", "Close" },

                { "sec.appear", "UAC Appearance" },
                { "sec.cert", "Code Signing Certificate" },
                { "sec.copies", "Test Copies (double-click to run, right-click to edit)" },
                { "sec.certs", "Created Certificates ({0})" },

                { "lbl.desc", "UAC Name:" },
                { "lbl.icon", "Custom Icon:" },
                { "lbl.iconHint", "Supports .ico/.png/.jpg/.bmp/.gif (drag & drop)" },
                { "lbl.certName", "Publisher:" },
                { "lbl.certPwd", "Password:" },

                { "chk.showPwd", "Show" },
                { "chk.launchAfter", "Launch copy after signing" },
                { "chk.timestamp", "Add network timestamp" },

                { "col.fileName", "File" },
                { "col.uacDesc", "UAC Display Name" },
                { "col.size", "Size" },
                { "col.modified", "Modified" },
                { "col.certFile", "Cert File" },
                { "col.subject", "Subject" },
                { "col.thumbprint", "Thumbprint" },

                { "tpl.ready", "Template test.exe ready ({0} KB, core files hidden)" },
                { "tpl.missing", "Template not found: {0} (click Import)" },
                { "tpl.nextLine", "Next output: {0}  |  SignTool: {1}" },
                { "tpl.toolMissing", "Not found" },

                { "tool.src.w11", "Bundled Win11 ({0})" },
                { "tool.src.w11App", "App Dir Win11 ({0})" },
                { "tool.src.w10", "Bundled Win10 ({0})" },
                { "tool.src.w10App", "App Dir Win10 ({0})" },
                { "tool.src.fallback", "Fallback ({0})" },
                { "tool.src.fallbackApp", "App Dir Fallback ({0})" },
                { "tool.src.workDir", "Work Dir ({0})" },
                { "tool.src.appDir", "App Dir ({0})" },
                { "tool.src.sdk", "Windows SDK ({0})" },
                { "tool.src.sdkX86", "Windows SDK x86 ({0})" },

                { "status.ready", "Ready" },
                { "status.readyWithTool", "Ready ({0})" },
                { "status.copies", "Copies: {0}" },
                { "status.logTooltip", "Click to view full log" },
                { "status.logCopied", "Log copied to clipboard." },
                { "status.logCleared", "Log cleared." },

                { "about.sw.title", "About Software" },
                { "about.sw.header", "CUT - Custom UAC & Signing Tool" },
                { "about.sw.ver", "Version: v{0} (.NET Framework 4.7.2 Windows Forms)" },
                { "about.sw.body", "Features:\r\n• Supports Windows 10 / Windows 11 with automatic signtool selection.\r\n• Runs unprivileged by default so testN.exe triggers UAC normally; elevates via UAC only for certificate operations.\r\n• Protected template: test.exe & signtool stay hidden and untouched while copies (test1, test2...) are created.\r\n• Customize UAC display name and icon; supports Light / Dark / Follow System themes and rounded buttons.\r\n• Built-in zh-TW and en-US with live *.lang switching.\r\n\r\nWork Dir: {0}\r\nLang Dir: {1}" },
                { "about.sw.by", "By {0}" },

                { "about.sys.title", "About System" },
                { "about.sys.header", "System Environment & SignTool Detection" },
                { "sys.os", "OS:" },
                { "sys.build", "Build:" },
                { "sys.arch", "OS Arch:" },
                { "sys.proc", "Process:" },
                { "sys.net", ".NET Version:" },
                { "sys.admin", "Elevated:" },
                { "sys.workDir", "Work Dir:" },
                { "sys.rounded", "Rounded Btns:" },
                { "sys.theme", "Theme:" },
                { "sys.lang", "Language:" },
                { "sys.w10Tool", "Win10 SignTool:" },
                { "sys.w11Tool", "Win11 SignTool:" },
                { "sys.activeTool", "Selected Tool:" },
                { "sys.activeToolPath", "Tool Path:" },

                { "sys.x64", "64-bit (x64)" },
                { "sys.x86", "32-bit (x86)" },
                { "sys.bit64", "64-bit" },
                { "sys.bit32", "32-bit" },
                { "sys.yesAdmin", "Yes (elevated; testN.exe may skip UAC prompt)" },
                { "sys.noAdminNormal", "No (standard user; testN.exe triggers UAC normally)" },
                { "sys.hidden", "[Hidden]" },
                { "sys.visible", "[Visible]" },
                { "sys.on", "On" },
                { "sys.off", "Off" },
                { "sys.toolReady", "Ready ({0})" },
                { "sys.toolMissing", "Missing" },
                { "sys.notFound", "signtool.exe not found" },

                { "dlg.confirm", "Confirm" },
                { "dlg.tip", "Info" },
                { "dlg.infoCopied", "System info copied to clipboard." },
                { "dlg.replaceTpl.title", "Replace Template" },
                { "dlg.replaceTpl.body", "{0} already exists.\nReplace it with \"{1}\"?" },
                { "dlg.deleteCopy.title", "Delete Copy" },
                { "dlg.deleteCopy.body", "Delete copy \"{0}\"?" },
                { "dlg.clearCopies.title", "Clear All Copies" },
                { "dlg.clearCopies.body", "Delete all {0} test copies?\n(test.exe and signtool core files will be kept)" },
                { "dlg.removeNameCert.title", "Remove Certificate" },
                { "dlg.removeNameCert.body", "Remove all CN={0} certificates from LocalMachine My and Root stores?\n(UAC elevation will be requested)" },
                { "dlg.removeCert.title", "Remove Certificate" },
                { "dlg.removeCert.body", "Remove certificate \"{0}\"?\n(UAC elevation will be requested)" },
                { "dlg.clearCerts.title", "Clear All Certificates" },
                { "dlg.clearCerts.body", "Remove all certificates created by this tool from system stores and UAC_pfx?" },
                { "dlg.cleanAll.title", "Clean All" },
                { "dlg.cleanAll.body", "Run Clean All?\n\n• Remove all custom certificates (My, Root, and UAC_pfx)\n• Delete all test copies ({0} test1/2/3... files)\n\nCore files (test.exe and signtool) will be kept safely." },
                { "dlg.exportLang.ok", "Language template exported to:\n{0}\n\nCopy and rename it (e.g. ja-JP.lang), translate values after '=', and select it under Language." },

                { "ofd.exe.filter", "Executable (*.exe)|*.exe" },
                { "ofd.exe.title", "Select executable to import as test.exe template" },
                { "ofd.img.filter", "Icons & Images (*.ico;*.png;*.jpg;*.jpeg;*.bmp;*.gif)|*.ico;*.png;*.jpg;*.jpeg;*.bmp;*.gif|All files (*.*)|*.*" },
                { "ofd.img.title", "Select custom icon or image" },
                { "sfd.lang.title", "Export Language Template" },
                { "sfd.lang.filter", "Language file (*.lang)|*.lang|All files (*.*)|*.*" },

                { "log.osDetected", "OS detected: {0} (Build {1})" },
                { "log.adminState", "Privilege: {0}" },
                { "log.adminElevatedHint", "[Info] Running elevated; launching testN.exe may skip the UAC prompt. Standard user mode is recommended." },
                { "log.toolSelected", "SignTool: {0} -> {1}" },
                { "log.toolMissingWarn", "[Warning] signtool not found. Place signtool_w10.exe or signtool_w11.exe in {0}." },
                { "log.tplMissingHint", "[Info] Template not found at {0}. Click Import to add it." },
                { "log.refreshed", "Lists refreshed." },
                { "log.roundedChanged", "Rounded buttons set to: {0}" },
                { "log.themeChanged", "Theme switched to: {0}" },
                { "log.langChanged", "Language switched to: {0}" },
                { "log.coreHidden", "Core files hidden again." },
                { "log.dirHiddenOn", "Set {0} to hidden." },
                { "log.dirHiddenOff", "Removed hidden attribute from {0}." },
                { "log.dirHiddenErr", "[Error] Failed to change hidden attribute: {0}" },
                { "log.openDirErr", "[Error] Cannot open folder: {0}" },
                { "log.coreAlready", "[Info] Selected file is already a protected core file." },
                { "log.tplImported", "Template imported and hidden: {0}" },
                { "log.tplImportErr", "[Error] Failed to import template: {0}" },
                { "log.fileNotFound", "[Error] File not found: {0}" },
                { "log.launched", "Launched: {0}" },
                { "log.uacCanceled", "UAC prompt canceled: {0}" },
                { "log.launchErr", "[Error] Launch failed: {0}" },
                { "log.noCopies", "[Info] No test1/2/3... copies exist yet." },
                { "log.selectCopyFirst", "[Info] Please select a copy first." },
                { "log.deletedCopy", "Deleted copy: {0}" },
                { "log.deleteCopyErr", "[Failed] Cannot delete {0}: {1}" },
                { "log.clearCopiesEmpty", "[Info] No test1/2/3... copies to remove." },
                { "log.clearCopiesDone", "Deleted {0} copies ({1} failed; core files kept)." },
                { "log.errNoTpl", "[Error] Template not found at {0}. Import test.exe first!" },
                { "log.errEmptyCert", "[Error] Please enter both Publisher and Password!" },
                { "log.errBadCertName", "[Error] Publisher name cannot contain quotes or invalid filename/cert characters!" },
                { "log.errBadCertPwd", "[Error] Password cannot contain double quotes (\")!" },
                { "log.errNoIcon", "[Error] Icon source file not found: {0}" },
                { "log.stepUseTool", "Using SignTool: {0}" },
                { "log.step1Copy", "[1/4] Copying test.exe -> {0}" },
                { "log.step2Res", "[2/4] Updating UAC resources on {0} ..." },
                { "log.step2Skip", "[2/4] Keeping original template description and icon." },
                { "log.step2Err", "[Failed] Failed to update EXE resources: {0}" },
                { "log.step3Cert", "[3/4] Creating certificate ({0}) and trusting it..." },
                { "log.uacElevatingCert", "      Requesting UAC elevation for certificate creation & trust..." },
                { "log.uacCertCanceled", "[Canceled] UAC prompt canceled. Certificate was not created or imported." },
                { "log.step3CertErr", "[Failed] Certificate creation/import failed: {0}" },
                { "log.step3NoFiles", "[Failed] Exported certificate files (.pfx / .cer) not found." },
                { "log.step3Ok", "      Certificate trusted, thumbprint: {0}" },
                { "log.step4Sign", "[4/4] Signing {0} ..." },
                { "log.step4Err", "[Failed] Signing failed: {0}" },
                { "log.createDone", "[Done] Created & signed {0} (template test.exe untouched)" },
                { "log.editStart", "Editing copy: {0} ..." },
                { "log.editDone", "[Done] Updated & re-signed {0}." },
                { "log.editDoneUnsigned", "[Done] Updated {0} (not re-signed; UAC will show unknown publisher)." },
                { "log.editErr", "[Failed] Failed to edit copy: {0}" },
                { "log.certApplied", "Applied publisher name: {0}" },
                { "log.thumbCopied", "Copied thumbprint: {0}" },
                { "log.openCertErr", "[Error] Cannot open certificate file: {0}" },
                { "log.exception", "[Error] {0}" },
                { "log.cleanupPartial", "Removed incomplete copy: {0}" },
                { "log.errInputCertName", "[Error] Enter a publisher name to remove." },
                { "log.uacElevatingRemove", "Requesting UAC elevation to remove system certificates..." },
                { "log.uacRemoveCanceled", "[Canceled] UAC prompt canceled. System certificates and records were kept." },
                { "log.removeNameDone", "Removed CN={0}: My {1}, Root {2}." },
                { "log.removeCertErr", "[Failed] Failed to remove certificates: {0}" },
                { "log.selectCertFirst", "[Info] Please select a certificate first." },
                { "log.removeCertDone", "Removed {0} (My {1}, Root {2})." },
                { "log.clearCertsSummary", "My {0}, Root {1}, files {2}" },
                { "log.clearCertsDone", "Certificates cleared: {0}" },
                { "log.clearCertsErr", "[Failed] Failed to clear certificates: {0}" },
                { "log.cleanAllCertOk", "[Clean All] Certs: {0}" },
                { "log.cleanAllCertErr", "[Clean All][Warning] Certificate cleanup failed: {0}" },
                { "log.cleanAllCanceled", "[Clean All] UAC canceled. Nothing was deleted." },
                { "log.cleanAllCopyDone", "[Clean All] Copies: deleted {0} ({1} failed; core files kept)." },
                { "log.iconLoaded", "Loaded icon source: {0}" },
                { "log.exportLangErr", "[Error] Failed to export language template: {0}" },
                { "log.psLaunchFail", "Failed to launch elevated PowerShell." },

                //version update
                { "menu.manage.autoCheckUpdate", "Check Updates on Startup" },
                { "menu.about.checkUpdate", "Check for Updates(&U)..." },
                { "upd.title", "Check for Updates" },
                { "upd.checking", "Checking GitHub for updates..." },
                { "upd.available", "New version available: {0}" },
                { "upd.upToDate", "You are up to date!" },
                { "upd.noRelease", "No releases have been published on GitHub yet." },
                { "upd.failed", "Update check failed: {0}" },
                { "upd.verLine", "Current: v{0}   |   Latest: {1}" },
                { "upd.preTag", " (Pre-release)" },
                { "upd.published", "Published: {0}" },
                { "upd.notes", "Release Notes:" },
                { "upd.noNotes", "(No release notes provided)" },
                { "upd.btnOpenPage", "Open Releases Page" },
                { "upd.btnDownloadExe", "Download {0}" },
                { "log.autoUpdateChanged", "Check updates on startup set to: {0}" },
                { "log.updChecking", "Checking for updates..." },
                { "log.updFound", "New version available: {0} (current v{1})" },
                { "log.updLatest", "Current version v{0} is up to date." },
                { "log.updErr", "[Warning] Update check failed: {0}" },
            };
        }

        public static void Init(string code)
        {
            LoadLanguage(string.IsNullOrEmpty(code) ? DefaultCode : code);
        }

        public static bool LoadLanguage(string code)
        {
            _overrides.Clear();
            string target = string.IsNullOrEmpty(code) ? DefaultCode : code;

            if (string.Equals(target, DefaultCode, StringComparison.OrdinalIgnoreCase))
            {
                _base = _zhTW;
                CurrentCode = DefaultCode;
                TryLoadOverrideFile(Path.Combine(AppPaths.LangDir, DefaultCode + ".lang"));
                return true;
            }
            if (string.Equals(target, EnglishCode, StringComparison.OrdinalIgnoreCase))
            {
                _base = _enUS;
                CurrentCode = EnglishCode;
                TryLoadOverrideFile(Path.Combine(AppPaths.LangDir, EnglishCode + ".lang"));
                return true;
            }

            string path = Path.Combine(AppPaths.LangDir, target + ".lang");
            if (!File.Exists(path))
            {
                _base = _zhTW;
                CurrentCode = DefaultCode;
                return false;
            }

            _base = _zhTW;
            if (TryLoadOverrideFile(path))
            {
                CurrentCode = target;
                return true;
            }
            CurrentCode = DefaultCode;
            return false;
        }

        private static bool TryLoadOverrideFile(string path)
        {
            if (!File.Exists(path)) return false;
            try
            {
                Dictionary<string, string> loaded = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (string rawLine in File.ReadAllLines(path, Encoding.UTF8))
                {
                    string trimmed = rawLine.TrimStart();
                    if (trimmed.Length == 0 || trimmed.StartsWith("#") || trimmed.StartsWith(";")) continue;
                    int eq = rawLine.IndexOf('=');
                    if (eq <= 0) continue;

                    string k = rawLine.Substring(0, eq).Trim();
                    string v = rawLine.Substring(eq + 1)
                        .Replace("\\r\\n", "\r\n")
                        .Replace("\\n", "\n")
                        .Replace("\\t", "\t");
                    loaded[k] = v;
                }
                _overrides = loaded;
                return true;
            }
            catch
            {
                return false;
            }
        }

        public static string T(string key)
        {
            if (_overrides.TryGetValue(key, out string val)) return val;
            if (_base.TryGetValue(key, out val)) return val;
            if (_zhTW.TryGetValue(key, out val)) return val;
            return key;
        }

        public static string F(string key, params object[] args)
        {
            string fmt = T(key);
            try { return string.Format(fmt, args); }
            catch { return fmt; }
        }

        public static List<LangEntry> GetAvailableLanguages()
        {
            List<LangEntry> list = new List<LangEntry>
            {
                new LangEntry { Code = DefaultCode, DisplayName = _zhTW["_lang_name"] + " (" + DefaultCode + ")", FilePath = Path.Combine(AppPaths.LangDir, DefaultCode + ".lang") },
                new LangEntry { Code = EnglishCode, DisplayName = _enUS["_lang_name"] + " (" + EnglishCode + ")", FilePath = Path.Combine(AppPaths.LangDir, EnglishCode + ".lang") }
            };

            if (Directory.Exists(AppPaths.LangDir))
            {
                string[] files = Directory.GetFiles(AppPaths.LangDir, "*.lang");
                Array.Sort(files, StringComparer.OrdinalIgnoreCase);
                foreach (string file in files)
                {
                    string code = Path.GetFileNameWithoutExtension(file);
                    if (string.Equals(code, DefaultCode, StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(code, EnglishCode, StringComparison.OrdinalIgnoreCase))
                        continue;

                    string display = code;
                    try
                    {
                        foreach (string raw in File.ReadAllLines(file, Encoding.UTF8))
                        {
                            string t = raw.Trim();
                            if (t.StartsWith("_lang_name=", StringComparison.OrdinalIgnoreCase))
                            {
                                string v = t.Substring("_lang_name=".Length).Trim();
                                if (v.Length > 0) display = v + " (" + code + ")";
                                break;
                            }
                        }
                    }
                    catch { }

                    list.Add(new LangEntry { Code = code, DisplayName = display, FilePath = file });
                }
            }
            return list;
        }

        public static void EnsureDefaultLangFiles()
        {
            try
            {
                if (!Directory.Exists(AppPaths.LangDir))
                    Directory.CreateDirectory(AppPaths.LangDir);

                string zhPath = Path.Combine(AppPaths.LangDir, DefaultCode + ".lang");
                string enPath = Path.Combine(AppPaths.LangDir, EnglishCode + ".lang");

                if (!File.Exists(zhPath)) WriteDictionaryToFile(_zhTW, zhPath);
                if (!File.Exists(enPath)) WriteDictionaryToFile(_enUS, enPath);
            }
            catch { }
        }

        public static void ExportTemplate(string code, string targetPath)
        {
            Dictionary<string, string> src = string.Equals(code, EnglishCode, StringComparison.OrdinalIgnoreCase) ? _enUS : _zhTW;
            WriteDictionaryToFile(src, targetPath);
        }

        private static void WriteDictionaryToFile(Dictionary<string, string> dict, string targetPath)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("# CUT Language File (UTF-8)");
            sb.AppendLine("# Translate values after '='. Use \\n or \\r\\n for line breaks; keep placeholders like {0}, {1}.");
            sb.AppendLine();
            foreach (KeyValuePair<string, string> kv in dict)
            {
                string escaped = kv.Value
                    .Replace("\r\n", "\\r\\n")
                    .Replace("\n", "\\n")
                    .Replace("\t", "\\t");
                sb.AppendLine(kv.Key + "=" + escaped);
            }
            File.WriteAllText(targetPath, sb.ToString(), new UTF8Encoding(true));
        }
    }
}