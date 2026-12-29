using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace CUT
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            OsInfo os = OsDetector.Detect();
            AppSettings.Load(os.IsWindows11);
            Lang.Init(AppSettings.Language);
            ThemeHelper.ApplyAppDarkPreference(ThemeHelper.ResolveIsDark(AppSettings.Theme));

            if (!os.IsSupported)
            {
                string msg = os.IsWindows7
                    ? Lang.T("msg.unsupported.win7")
                    : Lang.F("msg.unsupported.other", os.FullLabel);
                MessageBox.Show(msg, Lang.T("msg.unsupported.title"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            Application.Run(new MainForm(os));
        }
    }

    public class MainForm : Form
    {
        private const int EM_SETTABSTOPS = 0x00CB;

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, int[] lParam);

        private readonly OsInfo _osInfo;
        private bool _useRoundedButtons;
        private AppThemeMode _themeMode;
        private bool _isDark;
        private volatile bool _isBusy = false;
        private volatile bool _isCheckingUpdate = false;

        // 頂部選單
        private MenuStrip menuStrip;
        private ToolStripMenuItem miFile, miFileImport, miFileOpenWork, miFileOpenCert, miFileExit;
        private ToolStripMenuItem miManage, miManageCreate, miManageLaunchLatest, miManageRefresh, miToggleRounded, miToggleAutoUpdate, miToggleHidden, miManageHideCore;
        private ToolStripMenuItem miClean, miCleanCopies, miCleanNameCert, miCleanAllCerts, miCleanAll;
        private ToolStripMenuItem miLang;
        private ToolStripMenuItem miTheme, miThemeSystem, miThemeLight, miThemeDark;
        private ToolStripMenuItem miAbout, miAboutCheckUpdate, miAboutSoftware, miAboutSystem;

        // 清單右鍵選單
        private ContextMenuStrip cmsCopies;
        private ToolStripMenuItem miCtxCopyRun, miCtxCopyEdit, miCtxCopyOpenLoc, miCtxCopyDelete;

        private ContextMenuStrip cmsCerts;
        private ToolStripMenuItem miCtxCertView, miCtxCertUse, miCtxCertCopyThumb, miCtxCertOpenLoc, miCtxCertRemove;

        // 底部狀態列
        private StatusStrip statusStrip;
        private ToolStripStatusLabel lblStatusMsg;
        private ToolStripStatusLabel lblStatusOs;
        private ToolStripStatusLabel lblStatusCopies;

        // 分頁
        private ThemedTabControl tabControl;
        private TabPage tabBuild, tabManage, tabLog;

        // Tab 1: 建立簽章
        private Label lblTemplateState, lblNextCopy, lblSecAppear, lblDesc, lblIcon, lblIconHint, lblSecCert, lblCertName, lblCertPwd;
        private FlatRoundedButton btnImportTemplate, btnBrowseIcon, btnClearIcon;
        private ThemedTextBox txtDesc, txtIcon, txtCertName, txtCertPwd;
        private ThemedPictureBox picPreview;
        private ThemedCheckBox chkShowPwd, chkLaunchAfter, chkTimestamp;

        // Tab 2: 副本與憑證
        private Label lblCopiesTitle, lblCertsTitle;
        private ThemedListView lvCopies, lvCerts;
        private FlatRoundedButton btnRunCopy, btnDeleteCopy, btnClearCopies, btnRefreshAll;
        private FlatRoundedButton btnDeleteCert, btnRemoveByName, btnClearCerts;

        // Tab 3: 執行記錄
        private ThemedTextBox txtLog;
        private FlatRoundedButton btnCopyLog, btnClearLog;

        // 底部操作按鈕
        private FlatRoundedButton btnCreate, btnLaunchLatest, btnCleanAll;

        private Icon _mainIcon;
        private Icon _subIcon;

        private static Icon LoadEmbeddedIcon(string fileName)
        {
            try
            {
                Assembly asm = Assembly.GetExecutingAssembly();
                foreach (string r in asm.GetManifestResourceNames())
                {
                    if (r.EndsWith("." + fileName, StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(r, fileName, StringComparison.OrdinalIgnoreCase))
                    {
                        using (Stream s = asm.GetManifestResourceStream(r))
                        {
                            if (s != null) return new Icon(s);
                        }
                    }
                }
            }
            catch { }
            return null;
        }

        private static Icon TryExtractAppIcon()
        {
            try { return Icon.ExtractAssociatedIcon(Application.ExecutablePath); }
            catch { return null; }
        }

        internal MainForm(OsInfo osInfo)
        {
            _osInfo = osInfo;
            _useRoundedButtons = AppSettings.RoundedButtons;
            _themeMode = AppSettings.Theme;
            _isDark = ThemeHelper.ResolveIsDark(_themeMode);

            WorkspaceHelper.InitializeWorkspace();
            Lang.LoadLanguage(AppSettings.Language);
            InitializeUI();
            ApplyLanguage();
            ApplyCurrentTheme();
            RefreshWorkspaceViews();
            WriteStartupLog();

            SystemEvents.UserPreferenceChanged += OnSystemPreferenceChanged;
            this.Shown += (s, e) =>
            {
                if (AppSettings.AutoCheckUpdate) CheckForUpdatesAsync(true);
            };
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ThemeHelper.ApplyDarkTitleBar(this.Handle, _isDark);
        }

        private void OnSystemPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
        {
            if (_themeMode != AppThemeMode.System || this.IsDisposed || !this.IsHandleCreated) return;
            this.BeginInvoke(new Action(() =>
            {
                bool nowDark = ThemeHelper.ResolveIsDark(_themeMode);
                if (nowDark != _isDark)
                {
                    _isDark = nowDark;
                    ApplyCurrentTheme();
                }
            }));
        }

        private void InitializeUI()
        {
            _mainIcon = LoadEmbeddedIcon("icon_256.ico") ?? TryExtractAppIcon();
            _subIcon = LoadEmbeddedIcon("icon_about.ico") ?? _mainIcon;
            if (_mainIcon != null) this.Icon = _mainIcon;

            this.FormBorderStyle = FormBorderStyle.Sizable;
            this.MaximizeBox = true;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.AutoScaleMode = AutoScaleMode.None;
            this.ClientSize = new Size(584, 492);
            this.MinimumSize = this.Size;
            this.Font = new Font("Microsoft JhengHei UI", 9.5F, FontStyle.Regular, GraphicsUnit.Point);
            this.AllowDrop = true;
            this.DragEnter += MainForm_DragEnter;
            this.DragDrop += MainForm_DragDrop;

            // ---------------- 1. 頂部選單欄 ----------------
            menuStrip = new MenuStrip
            {
                Font = this.Font,
                Padding = new Padding(6, 2, 0, 2)
            };

            miFile = new ToolStripMenuItem();
            miFileImport = new ToolStripMenuItem("", null, (s, e) => ImportTemplateInteractive(null));
            miFileOpenWork = new ToolStripMenuItem("", null, (s, e) => OpenFolder(AppPaths.WorkDir));
            miFileOpenCert = new ToolStripMenuItem("", null, (s, e) => OpenFolder(AppPaths.CertDir));
            miFileExit = new ToolStripMenuItem("", null, (s, e) => this.Close());
            miFile.DropDownItems.AddRange(new ToolStripItem[]
            {
                miFileImport, new ToolStripSeparator(),
                miFileOpenWork, miFileOpenCert, new ToolStripSeparator(),
                miFileExit
            });

            miManage = new ToolStripMenuItem();
            miManageCreate = new ToolStripMenuItem("", null, BtnCreate_Click);
            miManageLaunchLatest = new ToolStripMenuItem("", null, (s, e) => LaunchLatestCopy());
            miManageRefresh = new ToolStripMenuItem("", null, (s, e) => { RefreshWorkspaceViews(); AppendLog(Lang.T("log.refreshed")); });
            miToggleRounded = new ToolStripMenuItem("", null, (s, e) => ToggleRoundedButtons());
            miToggleAutoUpdate = new ToolStripMenuItem("", null, (s, e) => ToggleAutoCheckUpdate());
            miToggleHidden = new ToolStripMenuItem("", null, (s, e) => ToggleWorkDirHidden());
            miManageHideCore = new ToolStripMenuItem("", null, (s, e) =>
            {
                WorkspaceHelper.EnsureCoreFilesHidden();
                AppendLog(Lang.T("log.coreHidden"));
            });
            miManage.DropDownItems.AddRange(new ToolStripItem[]
            {
                miManageCreate, miManageLaunchLatest, miManageRefresh, new ToolStripSeparator(),
                miToggleRounded, miToggleAutoUpdate, miToggleHidden, miManageHideCore
            });

            miClean = new ToolStripMenuItem();
            miCleanCopies = new ToolStripMenuItem("", null, (s, e) => ClearAllCopiesInteractive());
            miCleanNameCert = new ToolStripMenuItem("", null, (s, e) => RemoveCurrentNameCertInteractive());
            miCleanAllCerts = new ToolStripMenuItem("", null, (s, e) => ClearAllCertsInteractive());
            miCleanAll = new ToolStripMenuItem("", null, (s, e) => CleanAllInteractive()) { Tag = "danger" };
            miClean.DropDownItems.AddRange(new ToolStripItem[]
            {
                miCleanCopies, miCleanNameCert, miCleanAllCerts, new ToolStripSeparator(), miCleanAll
            });

            miLang = new ToolStripMenuItem();
            miLang.DropDownOpening += (s, e) => RebuildLanguageMenu();

            miTheme = new ToolStripMenuItem();
            miThemeSystem = new ToolStripMenuItem("", null, (s, e) => SetThemeMode(AppThemeMode.System));
            miThemeLight = new ToolStripMenuItem("", null, (s, e) => SetThemeMode(AppThemeMode.Light));
            miThemeDark = new ToolStripMenuItem("", null, (s, e) => SetThemeMode(AppThemeMode.Dark));
            miTheme.DropDownItems.AddRange(new ToolStripItem[] { miThemeSystem, miThemeLight, miThemeDark });

            miAbout = new ToolStripMenuItem();
            miAboutCheckUpdate = new ToolStripMenuItem("", null, (s, e) => CheckForUpdatesAsync(false));
            miAboutSoftware = new ToolStripMenuItem("", null, (s, e) => ShowAboutSoftwareDialog());
            miAboutSystem = new ToolStripMenuItem("", null, (s, e) => ShowAboutSystemDialog());
            miAbout.DropDownItems.AddRange(new ToolStripItem[] { miAboutCheckUpdate, new ToolStripSeparator(), miAboutSoftware, miAboutSystem });

            menuStrip.Items.AddRange(new ToolStripItem[] { miFile, miManage, miClean, miLang, miTheme, miAbout });
            this.MainMenuStrip = menuStrip;

            // ---------------- 2. 底部狀態列 ----------------
            statusStrip = new StatusStrip
            {
                Font = new Font("Microsoft JhengHei UI", 8.75F)
            };

            lblStatusMsg = new ToolStripStatusLabel
            {
                Spring = true,
                TextAlign = ContentAlignment.MiddleLeft
            };
            lblStatusMsg.Click += (s, e) => tabControl.SelectedTab = tabLog;
            lblStatusMsg.MouseEnter += (s, e) => statusStrip.Cursor = NativeCursors.Hand;
            lblStatusMsg.MouseLeave += (s, e) => statusStrip.Cursor = Cursors.Default;

            ToolStripSeparator sepStatus1 = new ToolStripSeparator { Margin = new Padding(4, 2, 4, 2) };
            lblStatusOs = new ToolStripStatusLabel(_osInfo.ShortLabel);
            ToolStripSeparator sepStatus2 = new ToolStripSeparator { Margin = new Padding(4, 2, 4, 2) };
            lblStatusCopies = new ToolStripStatusLabel();

            statusStrip.Items.AddRange(new ToolStripItem[] { lblStatusMsg, sepStatus1, lblStatusOs, sepStatus2, lblStatusCopies });

            // ---------------- 3. 主內容區 ----------------
            Panel pnlBody = new Panel
            {
                Dock = DockStyle.Fill,
                Tag = "windowBg"
            };

            Panel pnlTabWrap = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(12, 10, 12, 6),
                Tag = "windowBg"
            };

            tabControl = new ThemedTabControl
            {
                Dock = DockStyle.Fill,
                Padding = new Point(14, 4)
            };

            // ==== Tab 1: 建立簽章 ====
            tabBuild = new TabPage
            {
                Size = new Size(552, 344),
                AutoScroll = true
            };

            ThemedBorderPanel pnlBanner = new ThemedBorderPanel
            {
                Location = new Point(12, 10),
                Size = new Size(528, 48),
                Tag = "banner",
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            lblTemplateState = new Label
            {
                Location = new Point(10, 5),
                Size = new Size(402, 20),
                Font = new Font("Microsoft JhengHei UI", 9F, FontStyle.Bold),
                UseMnemonic = false,
                Tag = "success",
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            lblNextCopy = new Label
            {
                Location = new Point(10, 25),
                Size = new Size(402, 18),
                Font = new Font("Microsoft JhengHei UI", 8.5F),
                UseMnemonic = false,
                Tag = "muted",
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            btnImportTemplate = CreateButton("", 418, 9, 98, 28, ButtonTheme.White);
            btnImportTemplate.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnImportTemplate.Click += (s, e) => ImportTemplateInteractive(null);
            pnlBanner.Controls.AddRange(new Control[] { lblTemplateState, lblNextCopy, btnImportTemplate });

            lblSecAppear = CreateSectionHeader(12, 68);
            lblSecAppear.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            Panel divAppear = CreateDivider(12, 90, 528);
            divAppear.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            lblDesc = new Label { Location = new Point(12, 105), Size = new Size(120, 22), TextAlign = ContentAlignment.MiddleLeft };
            txtDesc = new ThemedTextBox
            {
                Text = "wess Test App",
                Location = new Point(136, 103),
                Size = new Size(298, 25),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            lblIcon = new Label { Location = new Point(12, 139), Size = new Size(120, 22), TextAlign = ContentAlignment.MiddleLeft };
            txtIcon = new ThemedTextBox
            {
                Location = new Point(136, 137),
                Size = new Size(162, 25),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            txtIcon.TextChanged += (s, e) => UpdatePreviewImage(txtIcon.Text.Trim());

            btnBrowseIcon = CreateButton("", 304, 136, 70, 27, ButtonTheme.White);
            btnBrowseIcon.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnBrowseIcon.Click += BtnBrowseIcon_Click;

            btnClearIcon = CreateButton("", 378, 136, 56, 27, ButtonTheme.White);
            btnClearIcon.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnClearIcon.Click += (s, e) => { txtIcon.Text = ""; DisposePreviewImage(); };

            lblIconHint = new Label
            {
                Tag = "muted",
                Font = new Font("Microsoft JhengHei UI", 8.25F),
                Location = new Point(136, 166),
                Size = new Size(308, 18),
                UseMnemonic = false,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            picPreview = new ThemedPictureBox
            {
                Location = new Point(452, 103),
                Size = new Size(88, 80),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };

            lblSecCert = CreateSectionHeader(12, 194);
            lblSecCert.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            Panel divCert = CreateDivider(12, 216, 528);
            divCert.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            lblCertName = new Label { Location = new Point(12, 230), Size = new Size(120, 22), TextAlign = ContentAlignment.MiddleLeft };
            txtCertName = new ThemedTextBox
            {
                Text = "wess99",
                Location = new Point(136, 228),
                Size = new Size(298, 25),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            lblCertPwd = new Label { Location = new Point(12, 264), Size = new Size(120, 22), TextAlign = ContentAlignment.MiddleLeft };
            txtCertPwd = new ThemedTextBox
            {
                Text = "676767",
                PasswordChar = '●',
                Location = new Point(136, 262),
                Size = new Size(298, 25),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            chkShowPwd = new ThemedCheckBox
            {
                Location = new Point(444, 264),
                Size = new Size(96, 22),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            chkShowPwd.CheckedChanged += (s, e) => txtCertPwd.PasswordChar = chkShowPwd.Checked ? '\0' : '●';

            chkLaunchAfter = new ThemedCheckBox { Location = new Point(136, 295), Size = new Size(194, 22) };
            chkTimestamp = new ThemedCheckBox { Checked = false, Location = new Point(334, 295), Size = new Size(196, 22) };

            tabBuild.Controls.AddRange(new Control[]
            {
                pnlBanner,
                lblSecAppear, divAppear, lblDesc, txtDesc, lblIcon, txtIcon, btnBrowseIcon, btnClearIcon, lblIconHint, picPreview,
                lblSecCert, divCert, lblCertName, txtCertName, lblCertPwd, txtCertPwd, chkShowPwd, chkLaunchAfter, chkTimestamp
            });

            // ==== Tab 2: 副本與憑證 ====
            tabManage = new TabPage { Padding = new Padding(10) };

            cmsCopies = new ContextMenuStrip { Font = this.Font };
            miCtxCopyRun = new ToolStripMenuItem("", null, (s, e) => RunSelectedCopy());
            miCtxCopyEdit = new ToolStripMenuItem("", null, (s, e) => EditSelectedCopyInteractive());
            miCtxCopyOpenLoc = new ToolStripMenuItem("", null, (s, e) => OpenSelectedCopyLocation());
            miCtxCopyDelete = new ToolStripMenuItem("", null, (s, e) => DeleteSelectedCopyInteractive()) { Tag = "danger" };
            cmsCopies.Items.AddRange(new ToolStripItem[]
            {
                miCtxCopyRun, miCtxCopyEdit, miCtxCopyOpenLoc, new ToolStripSeparator(), miCtxCopyDelete
            });
            cmsCopies.Opening += (s, e) =>
            {
                if (_isBusy || lvCopies.SelectedItems.Count == 0) e.Cancel = true;
            };

            cmsCerts = new ContextMenuStrip { Font = this.Font };
            miCtxCertView = new ToolStripMenuItem("", null, (s, e) => ViewSelectedCert());
            miCtxCertUse = new ToolStripMenuItem("", null, (s, e) => ApplySelectedCertToPublisher());
            miCtxCertCopyThumb = new ToolStripMenuItem("", null, (s, e) => CopySelectedCertThumbprint());
            miCtxCertOpenLoc = new ToolStripMenuItem("", null, (s, e) => OpenSelectedCertLocation());
            miCtxCertRemove = new ToolStripMenuItem("", null, (s, e) => RemoveSelectedCertInteractive()) { Tag = "danger" };
            cmsCerts.Items.AddRange(new ToolStripItem[]
            {
                miCtxCertView, miCtxCertUse, miCtxCertCopyThumb, miCtxCertOpenLoc, new ToolStripSeparator(), miCtxCertRemove
            });
            cmsCerts.Opening += (s, e) =>
            {
                if (_isBusy || lvCerts.SelectedItems.Count == 0) e.Cancel = true;
            };

            TableLayoutPanel tlpManage = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2
            };
            tlpManage.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            tlpManage.RowStyles.Add(new RowStyle(SizeType.Percent, 54F));
            tlpManage.RowStyles.Add(new RowStyle(SizeType.Percent, 46F));

            Panel pnlCopies = new Panel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 6) };
            lblCopiesTitle = CreateSectionHeader(0, 0);
            lblCopiesTitle.Dock = DockStyle.Top;
            lblCopiesTitle.Height = 24;

            lvCopies = new ThemedListView
            {
                Dock = DockStyle.Fill,
                ContextMenuStrip = cmsCopies
            };
            lvCopies.Columns.Add("", 94);
            lvCopies.Columns.Add("", 206);
            lvCopies.Columns.Add("", 74);
            lvCopies.Columns.Add("", 132);
            lvCopies.DoubleClick += (s, e) => RunSelectedCopy();

            Panel pnlCopiesBtns = new Panel { Dock = DockStyle.Bottom, Height = 34, Size = new Size(528, 34) };
            btnRunCopy = CreateButton("", 0, 6, 96, 28, ButtonTheme.White);
            btnRunCopy.Click += (s, e) => RunSelectedCopy();

            btnDeleteCopy = CreateButton("", 102, 6, 96, 28, ButtonTheme.White);
            btnDeleteCopy.Click += (s, e) => DeleteSelectedCopyInteractive();

            btnClearCopies = CreateButton("", 204, 6, 104, 28, ButtonTheme.Danger);
            btnClearCopies.Click += (s, e) => ClearAllCopiesInteractive();

            btnRefreshAll = CreateButton("", 432, 6, 96, 28, ButtonTheme.White);
            btnRefreshAll.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnRefreshAll.Click += (s, e) => RefreshWorkspaceViews();

            pnlCopiesBtns.Controls.AddRange(new Control[] { btnRunCopy, btnDeleteCopy, btnClearCopies, btnRefreshAll });
            pnlCopies.Controls.Add(lvCopies);
            pnlCopies.Controls.Add(pnlCopiesBtns);
            pnlCopies.Controls.Add(lblCopiesTitle);

            Panel pnlCerts = new Panel { Dock = DockStyle.Fill, Margin = new Padding(0, 4, 0, 0) };
            lblCertsTitle = CreateSectionHeader(0, 0);
            lblCertsTitle.Dock = DockStyle.Top;
            lblCertsTitle.Height = 24;

            lvCerts = new ThemedListView
            {
                Dock = DockStyle.Fill,
                ContextMenuStrip = cmsCerts
            };
            lvCerts.Columns.Add("", 148);
            lvCerts.Columns.Add("", 162);
            lvCerts.Columns.Add("", 196);
            lvCerts.DoubleClick += (s, e) => ViewSelectedCert();

            Panel pnlCertsBtns = new Panel { Dock = DockStyle.Bottom, Height = 34 };
            btnDeleteCert = CreateButton("", 0, 6, 96, 28, ButtonTheme.White);
            btnDeleteCert.Click += (s, e) => RemoveSelectedCertInteractive();

            btnRemoveByName = CreateButton("", 102, 6, 148, 28, ButtonTheme.White);
            btnRemoveByName.Click += (s, e) => RemoveCurrentNameCertInteractive();

            btnClearCerts = CreateButton("", 256, 6, 124, 28, ButtonTheme.Danger);
            btnClearCerts.Click += (s, e) => ClearAllCertsInteractive();

            pnlCertsBtns.Controls.AddRange(new Control[] { btnDeleteCert, btnRemoveByName, btnClearCerts });
            pnlCerts.Controls.Add(lvCerts);
            pnlCerts.Controls.Add(pnlCertsBtns);
            pnlCerts.Controls.Add(lblCertsTitle);

            tlpManage.Controls.Add(pnlCopies, 0, 0);
            tlpManage.Controls.Add(pnlCerts, 0, 1);
            tabManage.Controls.Add(tlpManage);

            // ==== Tab 3: 執行記錄 ====
            tabLog = new TabPage { Padding = new Padding(12) };

            txtLog = new ThemedTextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                Tag = "readonlyBox",
                Font = new Font("Consolas", 9F)
            };

            Panel pnlLogBtns = new Panel { Dock = DockStyle.Bottom, Height = 36 };
            btnCopyLog = CreateButton("", 0, 8, 98, 28, ButtonTheme.White);
            btnCopyLog.Click += (s, e) =>
            {
                if (!string.IsNullOrEmpty(txtLog.Text))
                {
                    Clipboard.SetText(txtLog.Text);
                    lblStatusMsg.Text = Lang.T("status.logCopied");
                }
            };

            btnClearLog = CreateButton("", 104, 8, 98, 28, ButtonTheme.White);
            btnClearLog.Click += (s, e) =>
            {
                txtLog.Clear();
                lblStatusMsg.Text = Lang.T("status.logCleared");
            };

            pnlLogBtns.Controls.AddRange(new Control[] { btnCopyLog, btnClearLog });
            tabLog.Controls.Add(txtLog);
            tabLog.Controls.Add(pnlLogBtns);

            tabControl.TabPages.Add(tabBuild);
            tabControl.TabPages.Add(tabManage);
            tabControl.TabPages.Add(tabLog);
            pnlTabWrap.Controls.Add(tabControl);

            // ---------------- 4. 底部主操作按鈕列 ----------------
            Panel pnlBottom = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 56,
                Padding = new Padding(12, 4, 12, 12),
                Tag = "windowBg"
            };

            TableLayoutPanel tlpBottom = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 1
            };
            tlpBottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            tlpBottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
            tlpBottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
            tlpBottom.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            btnCreate = CreateButton("", 0, 0, 274, 40, ButtonTheme.Primary);
            btnCreate.Font = new Font("Microsoft JhengHei UI", 9.5F, FontStyle.Bold);
            btnCreate.Dock = DockStyle.Fill;
            btnCreate.Margin = new Padding(0, 0, 8, 0);
            btnCreate.Click += BtnCreate_Click;

            btnLaunchLatest = CreateButton("", 0, 0, 134, 40, ButtonTheme.White);
            btnLaunchLatest.Dock = DockStyle.Fill;
            btnLaunchLatest.Margin = new Padding(0, 0, 8, 0);
            btnLaunchLatest.Click += (s, e) => LaunchLatestCopy();

            btnCleanAll = CreateButton("", 0, 0, 136, 40, ButtonTheme.Danger);
            btnCleanAll.Dock = DockStyle.Fill;
            btnCleanAll.Margin = new Padding(0);
            btnCleanAll.Click += (s, e) => CleanAllInteractive();

            tlpBottom.Controls.Add(btnCreate, 0, 0);
            tlpBottom.Controls.Add(btnLaunchLatest, 1, 0);
            tlpBottom.Controls.Add(btnCleanAll, 2, 0);
            pnlBottom.Controls.Add(tlpBottom);

            pnlBody.Controls.Add(pnlTabWrap);
            pnlBody.Controls.Add(pnlBottom);

            this.Controls.Add(pnlBody);
            this.Controls.Add(statusStrip);
            this.Controls.Add(menuStrip);
        }

        private FlatRoundedButton CreateButton(string text, int x, int y, int w, int h, ButtonTheme theme)
        {
            FlatRoundedButton btn = new FlatRoundedButton
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(w, h),
                Rounded = _useRoundedButtons,
                CornerRadius = 6
            };
            ThemeHelper.ApplyButtonPalette(btn, theme, _isDark);
            return btn;
        }

        private Label CreateSectionHeader(int x, int y)
        {
            return new Label
            {
                Location = new Point(x, y),
                Size = new Size(520, 20),
                Font = new Font("Microsoft JhengHei UI", 9.25F, FontStyle.Bold),
                UseMnemonic = false,
                Tag = "section"
            };
        }

        private Panel CreateDivider(int x, int y, int width)
        {
            return new Panel
            {
                Location = new Point(x, y),
                Size = new Size(width, 1),
                Tag = "divider"
            };
        }

        // -------------------- 檢查更新 --------------------

        private void ToggleAutoCheckUpdate()
        {
            AppSettings.AutoCheckUpdate = !AppSettings.AutoCheckUpdate;
            AppSettings.Save();
            miToggleAutoUpdate.Checked = AppSettings.AutoCheckUpdate;
            AppendLog(Lang.F("log.autoUpdateChanged", AppSettings.AutoCheckUpdate ? Lang.T("sys.on") : Lang.T("sys.off")));
        }

        private void CheckForUpdatesAsync(bool silent)
        {
            if (_isCheckingUpdate) return;
            _isCheckingUpdate = true;

            if (!silent)
            {
                AppendLog(Lang.T("log.updChecking"));
                lblStatusMsg.Text = Lang.T("upd.checking");
            }

            Thread t = new Thread(() =>
            {
                UpdateCheckResult res = UpdateHelper.CheckForUpdate(AppPaths.AppVersion);
                _isCheckingUpdate = false;

                if (this.IsDisposed || !this.IsHandleCreated) return;
                this.BeginInvoke(new Action(() =>
                {
                    if (!res.Success)
                    {
                        AppendLog(Lang.F("log.updErr", res.ErrorMessage));
                        if (!silent) ShowUpdateDialog(res);
                        return;
                    }

                    if (res.HasUpdate && res.Latest != null)
                    {
                        AppendLog(Lang.F("log.updFound", res.Latest.TagName, res.CurrentVersion));
                        ShowUpdateDialog(res);
                    }
                    else
                    {
                        if (!silent)
                        {
                            AppendLog(Lang.F("log.updLatest", res.CurrentVersion));
                            ShowUpdateDialog(res);
                        }
                    }
                }));
            });
            t.IsBackground = true;
            t.Start();
        }

        private void ShowUpdateDialog(UpdateCheckResult res)
        {
            using (Form dlg = new Form())
            {
                dlg.Tag = "surface";
                dlg.Text = Lang.T("upd.title");
                dlg.FormBorderStyle = FormBorderStyle.FixedSingle;
                dlg.ShowIcon = true;
                if (_subIcon != null) dlg.Icon = _subIcon;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.Font = this.Font;

                const int w = 440;

                string headerText;
                string headerTag;
                if (!res.Success)
                {
                    headerText = Lang.F("upd.failed", res.ErrorMessage);
                    headerTag = "danger";
                }
                else if (res.Latest == null)
                {
                    headerText = Lang.T("upd.noRelease");
                    headerTag = "muted";
                }
                else if (res.HasUpdate)
                {
                    headerText = Lang.F("upd.available", res.Latest.TagName) + (res.Latest.IsPreRelease ? Lang.T("upd.preTag") : "");
                    headerTag = "title";
                }
                else
                {
                    headerText = Lang.T("upd.upToDate");
                    headerTag = "success";
                }

                Label lblHead = new Label
                {
                    Text = headerText,
                    Font = new Font("Microsoft JhengHei UI", 11.5F, FontStyle.Bold),
                    Tag = headerTag,
                    Location = new Point(20, 16),
                    AutoSize = true,
                    UseMnemonic = false,
                    MaximumSize = new Size(w, 0)
                };
                dlg.Controls.Add(lblHead);
                dlg.PerformLayout();

                int curY = lblHead.Bottom + 8;

                if (res.Success && res.Latest != null)
                {
                    Label lblVer = new Label
                    {
                        Text = Lang.F("upd.verLine", res.CurrentVersion, res.Latest.TagName),
                        Location = new Point(20, curY),
                        AutoSize = true,
                        UseMnemonic = false
                    };
                    dlg.Controls.Add(lblVer);
                    dlg.PerformLayout();
                    curY = lblVer.Bottom + 4;

                    if (!string.IsNullOrEmpty(res.Latest.PublishedAt))
                    {
                        Label lblDate = new Label
                        {
                            Text = Lang.F("upd.published", res.Latest.PublishedAt),
                            Tag = "muted",
                            Location = new Point(20, curY),
                            AutoSize = true
                        };
                        dlg.Controls.Add(lblDate);
                        dlg.PerformLayout();
                        curY = lblDate.Bottom + 10;
                    }

                    Panel div = CreateDivider(20, curY, w);
                    dlg.Controls.Add(div);
                    curY = div.Bottom + 10;

                    Label lblNotesTitle = new Label
                    {
                        Text = Lang.T("upd.notes"),
                        Tag = "section",
                        Font = new Font("Microsoft JhengHei UI", 9.25F, FontStyle.Bold),
                        Location = new Point(20, curY),
                        AutoSize = true
                    };
                    dlg.Controls.Add(lblNotesTitle);
                    dlg.PerformLayout();
                    curY = lblNotesTitle.Bottom + 6;

                    string notesText = string.IsNullOrWhiteSpace(res.Latest.Body)
                        ? Lang.T("upd.noNotes")
                        : res.Latest.Body.Replace("\r\n", "\n").Replace("\n", "\r\n");

                    ThemedTextBox txtNotes = new ThemedTextBox
                    {
                        Multiline = true,
                        ReadOnly = true,
                        ScrollBars = ScrollBars.Vertical,
                        Tag = "readonlyBox",
                        Location = new Point(20, curY),
                        Size = new Size(w, 168),
                        Text = notesText,
                        SelectionStart = 0,
                        SelectionLength = 0
                    };
                    dlg.Controls.Add(txtNotes);
                    curY = txtNotes.Bottom + 14;
                }
                else
                {
                    curY += 8;
                }

                int rightX = 20 + w;
                FlatRoundedButton btnClose = CreateButton(Lang.T("btn.close"), rightX - 84, curY, 84, 32, ButtonTheme.White);
                btnClose.DialogResult = DialogResult.OK;
                dlg.Controls.Add(btnClose);

                string pageUrl = (res.Latest != null && !string.IsNullOrEmpty(res.Latest.HtmlUrl))
                    ? res.Latest.HtmlUrl
                    : AppPaths.ReleasesUrl;

                FlatRoundedButton btnOpen = CreateButton(Lang.T("upd.btnOpenPage"), 20, curY, 152, 32,
                    res.HasUpdate && string.IsNullOrEmpty(res.Latest?.ExeDownloadUrl) ? ButtonTheme.Primary : ButtonTheme.White);
                btnOpen.Click += (s, e) => OpenUrl(pageUrl, dlg);
                dlg.Controls.Add(btnOpen);

                if (res.HasUpdate && res.Latest != null && !string.IsNullOrEmpty(res.Latest.ExeDownloadUrl))
                {
                    string dlText = Lang.F("upd.btnDownloadExe", res.Latest.ExeAssetName);
                    FlatRoundedButton btnDl = CreateButton(dlText, btnOpen.Right + 8, curY, (btnClose.Left - 8) - (btnOpen.Right + 8), 32, ButtonTheme.Primary);
                    btnDl.Click += (s, e) => OpenUrl(res.Latest.ExeDownloadUrl, dlg);
                    dlg.Controls.Add(btnDl);
                }

                dlg.ClientSize = new Size(480, btnClose.Bottom + 16);
                dlg.AcceptButton = btnClose;
                dlg.Shown += (s, e) => ThemeHelper.ApplyTheme(dlg, _isDark, _useRoundedButtons);
                ThemeHelper.ApplyTheme(dlg, _isDark, _useRoundedButtons);
                dlg.ShowDialog(this);
            }
        }

        // -------------------- 主題、語言與圓角 --------------------

        private void SetThemeMode(AppThemeMode mode)
        {
            _themeMode = mode;
            _isDark = ThemeHelper.ResolveIsDark(mode);
            AppSettings.Theme = mode;
            AppSettings.Save();
            ApplyCurrentTheme();
            AppendLog(Lang.F("log.themeChanged", GetThemeDisplayName(mode)));
        }

        private string GetThemeDisplayName(AppThemeMode mode)
        {
            if (mode == AppThemeMode.Dark) return Lang.T("menu.theme.dark");
            if (mode == AppThemeMode.Light) return Lang.T("menu.theme.light");
            return Lang.T("menu.theme.system") + " (" + (_isDark ? Lang.T("menu.theme.dark") : Lang.T("menu.theme.light")) + ")";
        }

        private void ApplyCurrentTheme()
        {
            miThemeSystem.Checked = (_themeMode == AppThemeMode.System);
            miThemeLight.Checked = (_themeMode == AppThemeMode.Light);
            miThemeDark.Checked = (_themeMode == AppThemeMode.Dark);
            miToggleRounded.Checked = _useRoundedButtons;
            miToggleAutoUpdate.Checked = AppSettings.AutoCheckUpdate;

            ThemeHelper.ApplyTheme(this, _isDark, _useRoundedButtons);
            ThemeHelper.ApplyMenuTheme(cmsCopies, _isDark);
            ThemeHelper.ApplyMenuTheme(cmsCerts, _isDark);
        }

        private void ApplyLanguage()
        {
            this.Text = Lang.T("app.title");

            miFile.Text = Lang.T("menu.file");
            miFileImport.Text = Lang.T("menu.file.import");
            miFileOpenWork.Text = Lang.T("menu.file.openWork");
            miFileOpenCert.Text = Lang.T("menu.file.openCert");
            miFileExit.Text = Lang.T("menu.file.exit");

            miManage.Text = Lang.T("menu.manage");
            miManageCreate.Text = Lang.T("menu.manage.create");
            miManageLaunchLatest.Text = Lang.T("menu.manage.launchLatest");
            miManageRefresh.Text = Lang.T("menu.manage.refresh");
            miToggleRounded.Text = Lang.T("menu.manage.roundedButtons");
            miToggleAutoUpdate.Text = Lang.T("menu.manage.autoCheckUpdate");
            miToggleHidden.Text = Lang.T("menu.manage.hideWorkDir");
            miManageHideCore.Text = Lang.T("menu.manage.hideCoreFiles");

            miClean.Text = Lang.T("menu.clean");
            miCleanCopies.Text = Lang.T("menu.clean.clearCopies");
            miCleanNameCert.Text = Lang.T("menu.clean.removeCurrentCert");
            miCleanAllCerts.Text = Lang.T("menu.clean.clearAllCerts");
            miCleanAll.Text = Lang.T("menu.clean.all");

            miLang.Text = Lang.T("menu.lang");

            miTheme.Text = Lang.T("menu.theme");
            miThemeSystem.Text = Lang.T("menu.theme.system");
            miThemeLight.Text = Lang.T("menu.theme.light");
            miThemeDark.Text = Lang.T("menu.theme.dark");

            miAbout.Text = Lang.T("menu.about");
            miAboutCheckUpdate.Text = Lang.T("menu.about.checkUpdate");
            miAboutSoftware.Text = Lang.T("menu.about.software");
            miAboutSystem.Text = Lang.T("menu.about.system");

            miCtxCopyRun.Text = Lang.T("ctx.copy.run");
            miCtxCopyEdit.Text = Lang.T("ctx.copy.edit");
            miCtxCopyOpenLoc.Text = Lang.T("ctx.copy.openLoc");
            miCtxCopyDelete.Text = Lang.T("ctx.copy.delete");

            miCtxCertView.Text = Lang.T("ctx.cert.view");
            miCtxCertUse.Text = Lang.T("ctx.cert.usePublisher");
            miCtxCertCopyThumb.Text = Lang.T("ctx.cert.copyThumb");
            miCtxCertOpenLoc.Text = Lang.T("ctx.cert.openLoc");
            miCtxCertRemove.Text = Lang.T("ctx.cert.remove");

            tabBuild.Text = Lang.T("tab.build");
            tabManage.Text = Lang.T("tab.manage");
            tabLog.Text = Lang.T("tab.log");

            btnImportTemplate.Text = Lang.T("btn.importTemplate");
            lblSecAppear.Text = Lang.T("sec.appear");
            lblDesc.Text = Lang.T("lbl.desc");
            lblIcon.Text = Lang.T("lbl.icon");
            btnBrowseIcon.Text = Lang.T("btn.browse");
            btnClearIcon.Text = Lang.T("btn.clear");
            lblIconHint.Text = Lang.T("lbl.iconHint");

            lblSecCert.Text = Lang.T("sec.cert");
            lblCertName.Text = Lang.T("lbl.certName");
            lblCertPwd.Text = Lang.T("lbl.certPwd");
            chkShowPwd.Text = Lang.T("chk.showPwd");
            chkLaunchAfter.Text = Lang.T("chk.launchAfter");
            chkTimestamp.Text = Lang.T("chk.timestamp");

            lblCopiesTitle.Text = Lang.T("sec.copies");
            lvCopies.Columns[0].Text = Lang.T("col.fileName");
            lvCopies.Columns[1].Text = Lang.T("col.uacDesc");
            lvCopies.Columns[2].Text = Lang.T("col.size");
            lvCopies.Columns[3].Text = Lang.T("col.modified");
            btnRunCopy.Text = Lang.T("btn.runSelected");
            btnDeleteCopy.Text = Lang.T("btn.deleteSelected");
            btnClearCopies.Text = Lang.T("btn.clearCopies");
            btnRefreshAll.Text = Lang.T("btn.refresh");

            lblCertsTitle.Text = Lang.F("sec.certs", AppPaths.CertDir);
            lvCerts.Columns[0].Text = Lang.T("col.certFile");
            lvCerts.Columns[1].Text = Lang.T("col.subject");
            lvCerts.Columns[2].Text = Lang.T("col.thumbprint");
            btnDeleteCert.Text = Lang.T("btn.removeSelected");
            btnRemoveByName.Text = Lang.T("btn.removeByName");
            btnClearCerts.Text = Lang.T("btn.clearCerts");

            btnCopyLog.Text = Lang.T("btn.copyLog");
            btnClearLog.Text = Lang.T("btn.clearLog");

            btnCreate.Text = Lang.T("btn.create");
            btnLaunchLatest.Text = Lang.T("btn.launchLatest");
            btnCleanAll.Text = Lang.T("btn.cleanAll");

            lblStatusMsg.ToolTipText = Lang.T("status.logTooltip");
            lblStatusMsg.Text = Lang.T("status.ready");

            tabControl.Invalidate();
        }

        private void RebuildLanguageMenu()
        {
            miLang.DropDownItems.Clear();

            foreach (LangEntry entry in Lang.GetAvailableLanguages())
            {
                string code = entry.Code;
                string display = entry.DisplayName;
                ToolStripMenuItem item = new ToolStripMenuItem(display)
                {
                    Checked = string.Equals(Lang.CurrentCode, code, StringComparison.OrdinalIgnoreCase)
                };
                item.Click += (s, e) =>
                {
                    Lang.LoadLanguage(code);
                    AppSettings.Language = Lang.CurrentCode;
                    AppSettings.Save();
                    ApplyLanguage();
                    RefreshWorkspaceViews();
                    AppendLog(Lang.F("log.langChanged", display));
                };
                miLang.DropDownItems.Add(item);
            }

            miLang.DropDownItems.Add(new ToolStripSeparator());
            miLang.DropDownItems.Add(Lang.T("menu.lang.exportTemplate"), null, (s, e) => ExportLanguageTemplateInteractive());
            miLang.DropDownItems.Add(Lang.T("menu.lang.openDir"), null, (s, e) => OpenFolder(AppPaths.LangDir));
            ThemeHelper.ApplyMenuTheme(menuStrip, _isDark);
        }

        private void ExportLanguageTemplateInteractive()
        {
            try
            {
                if (!Directory.Exists(AppPaths.LangDir)) Directory.CreateDirectory(AppPaths.LangDir);
                string defaultName = string.Equals(Lang.CurrentCode, Lang.EnglishCode, StringComparison.OrdinalIgnoreCase)
                    ? "en-US.lang"
                    : "zh-TW.lang";

                using (SaveFileDialog sfd = new SaveFileDialog())
                {
                    sfd.InitialDirectory = AppPaths.LangDir;
                    sfd.FileName = defaultName;
                    sfd.Title = Lang.T("sfd.lang.title");
                    sfd.Filter = Lang.T("sfd.lang.filter");
                    if (sfd.ShowDialog(this) != DialogResult.OK) return;

                    Lang.ExportTemplate(Lang.CurrentCode, sfd.FileName);
                    MessageBox.Show(this, Lang.F("dlg.exportLang.ok", sfd.FileName), Lang.T("dlg.tip"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                AppendLog(Lang.F("log.exportLangErr", ex.Message));
            }
        }

        private void ToggleRoundedButtons()
        {
            _useRoundedButtons = !_useRoundedButtons;
            AppSettings.RoundedButtons = _useRoundedButtons;
            AppSettings.Save();
            ApplyCurrentTheme();
            AppendLog(Lang.F("log.roundedChanged", _useRoundedButtons ? Lang.T("sys.on") : Lang.T("sys.off")));
        }

        private void WriteStartupLog()
        {
            string foundTool = WorkspaceHelper.FindSignTool(_osInfo, out string toolSource);
            bool isAdmin = ProcessRunner.IsAdministrator();

            AppendLog(Lang.F("log.osDetected", _osInfo.FullLabel, _osInfo.BuildString));
            AppendLog(Lang.F("log.adminState", isAdmin ? Lang.T("sys.yesAdmin") : Lang.T("sys.noAdminNormal")));
            if (isAdmin)
                AppendLog(Lang.T("log.adminElevatedHint"));

            if (!string.IsNullOrEmpty(foundTool))
                AppendLog(Lang.F("log.toolSelected", toolSource, foundTool));
            else
                AppendLog(Lang.F("log.toolMissingWarn", AppPaths.WorkDir));

            if (!File.Exists(AppPaths.TemplatePath))
                AppendLog(Lang.F("log.tplMissingHint", AppPaths.TemplatePath));
            else
                lblStatusMsg.Text = Lang.F("status.readyWithTool", toolSource);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            DisposePreviewImage();
            base.OnFormClosing(e);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            SystemEvents.UserPreferenceChanged -= OnSystemPreferenceChanged;
            base.OnFormClosed(e);
            if (_subIcon != null && !ReferenceEquals(_subIcon, _mainIcon)) _subIcon.Dispose();
            if (_mainIcon != null) _mainIcon.Dispose();
        }

        // -------------------- 關於此軟體 / 關於系統 --------------------

        private sealed class ModernLinkLabel : LinkLabel
        {
            private const int WM_SETCURSOR = 0x0020;

            public ModernLinkLabel()
            {
                AutoSize = true;
                LinkBehavior = LinkBehavior.HoverUnderline;
                Cursor = NativeCursors.Hand;
            }

            protected override void WndProc(ref Message m)
            {
                if (m.Msg == WM_SETCURSOR && Enabled && NativeCursors.HandHandle != IntPtr.Zero)
                {
                    NativeCursors.SetCursor(NativeCursors.HandHandle);
                    m.Result = new IntPtr(1);
                    return;
                }
                base.WndProc(ref m);
            }
        }

        private static void OpenUrl(string url, IWin32Window owner)
        {
            try
            {
                Process.Start(new ProcessStartInfo { FileName = url, UseShellExecute = true });
            }
            catch (Exception ex)
            {
                MessageBox.Show(owner, ex.Message, Lang.T("dlg.tip"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ShowAboutSoftwareDialog()
        {
            using (Form dlg = new Form())
            {
                dlg.Tag = "surface";
                dlg.Text = Lang.T("about.sw.title");
                dlg.FormBorderStyle = FormBorderStyle.FixedSingle;
                dlg.ShowIcon = true;
                if (_subIcon != null) dlg.Icon = _subIcon;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.Font = this.Font;

                const int contentWidth = 440;

                Label lblTitle = new Label
                {
                    Text = Lang.T("about.sw.header"),
                    Font = new Font("Microsoft JhengHei UI", 12F, FontStyle.Bold),
                    Tag = "title",
                    Location = new Point(20, 18),
                    AutoSize = true,
                    UseMnemonic = false,
                    MaximumSize = new Size(contentWidth, 0)
                };
                dlg.Controls.Add(lblTitle);

                Label lblVer = new Label
                {
                    Text = Lang.F("about.sw.ver", AppPaths.AppVersion),
                    Tag = "muted",
                    Location = new Point(20, 48),
                    AutoSize = true
                };
                dlg.Controls.Add(lblVer);

                string byRaw = Lang.T("about.sw.by");
                string byText = string.Equals(byRaw, "about.sw.by", StringComparison.OrdinalIgnoreCase)
                    ? "By " + AppPaths.AuthorName
                    : Lang.F("about.sw.by", AppPaths.AuthorName);

                Label lblAuthor = new Label
                {
                    Text = byText,
                    Tag = "author",
                    Font = new Font("Microsoft JhengHei UI", 9.5F, FontStyle.Bold),
                    Location = new Point(20, 70),
                    AutoSize = true
                };
                dlg.Controls.Add(lblAuthor);
                dlg.PerformLayout();

                Panel divTop = CreateDivider(20, lblAuthor.Bottom + 10, contentWidth);
                dlg.Controls.Add(divTop);

                Label lblBody = new Label
                {
                    Location = new Point(20, divTop.Bottom + 12),
                    AutoSize = true,
                    UseMnemonic = false,
                    MaximumSize = new Size(contentWidth, 0),
                    Text = Lang.F("about.sw.body", AppPaths.WorkDir, AppPaths.LangDir)
                };
                dlg.Controls.Add(lblBody);
                dlg.PerformLayout();

                Panel divBottom = CreateDivider(20, lblBody.Bottom + 14, contentWidth);
                dlg.Controls.Add(divBottom);

                int linkTop = divBottom.Bottom + 12;
                Label lblGithub = new Label { Text = "GitHub：", Location = new Point(20, linkTop), AutoSize = true };
                Label lblYoutube = new Label { Text = "YouTube：", Location = new Point(20, linkTop + 26), AutoSize = true };
                dlg.Controls.Add(lblGithub);
                dlg.Controls.Add(lblYoutube);
                dlg.PerformLayout();

                int urlX = Math.Max(lblGithub.Right, lblYoutube.Right) + 6;

                ModernLinkLabel lnkGithub = new ModernLinkLabel { Text = AppPaths.GitHubUrl, Location = new Point(urlX, linkTop) };
                lnkGithub.LinkClicked += (s, e) => OpenUrl(AppPaths.GitHubUrl, dlg);

                ModernLinkLabel lnkYoutube = new ModernLinkLabel { Text = AppPaths.YouTubeUrl, Location = new Point(urlX, linkTop + 26) };
                lnkYoutube.LinkClicked += (s, e) => OpenUrl(AppPaths.YouTubeUrl, dlg);

                dlg.Controls.Add(lnkGithub);
                dlg.Controls.Add(lnkYoutube);
                dlg.PerformLayout();

                int btnY = lnkYoutube.Bottom + 16;
                FlatRoundedButton btnUpd = CreateButton(Lang.T("upd.title"), 20, btnY, 120, 32, ButtonTheme.White);
                btnUpd.Click += (s, e) => { dlg.Close(); CheckForUpdatesAsync(false); };
                dlg.Controls.Add(btnUpd);

                FlatRoundedButton btnOk = CreateButton(Lang.T("btn.ok"), 20 + contentWidth - 88, btnY, 88, 32, ButtonTheme.Primary);
                btnOk.DialogResult = DialogResult.OK;
                dlg.Controls.Add(btnOk);

                dlg.ClientSize = new Size(480, btnOk.Bottom + 16);
                dlg.AcceptButton = btnOk;
                dlg.Shown += (s, e) => ThemeHelper.ApplyTheme(dlg, _isDark, _useRoundedButtons);
                ThemeHelper.ApplyTheme(dlg, _isDark, _useRoundedButtons);
                dlg.ShowDialog(this);
            }
        }

        private void ShowAboutSystemDialog()
        {
            string toolPath = WorkspaceHelper.FindSignTool(_osInfo, out string toolSource);
            bool hasW10 = File.Exists(AppPaths.SignToolWin10Path);
            bool hasW11 = File.Exists(AppPaths.SignToolWin11Path);

            StringBuilder sb = new StringBuilder();
            sb.AppendLine(Lang.T("sys.os") + "\t" + _osInfo.FullLabel);
            sb.AppendLine(Lang.T("sys.build") + "\t" + _osInfo.BuildString);
            sb.AppendLine(Lang.T("sys.arch") + "\t" + (Environment.Is64BitOperatingSystem ? Lang.T("sys.x64") : Lang.T("sys.x86")));
            sb.AppendLine(Lang.T("sys.proc") + "\t" + (Environment.Is64BitProcess ? Lang.T("sys.bit64") : Lang.T("sys.bit32")));
            sb.AppendLine(Lang.T("sys.net") + "\t" + OsDetector.GetInstalledNetFrameworkLabel());
            sb.AppendLine(Lang.T("sys.admin") + "\t" + (ProcessRunner.IsAdministrator() ? Lang.T("sys.yesAdmin") : Lang.T("sys.noAdminNormal")));
            sb.AppendLine(Lang.T("sys.workDir") + "\t" + AppPaths.WorkDir + " " + (WorkspaceHelper.IsDirectoryHidden(AppPaths.WorkDir) ? Lang.T("sys.hidden") : Lang.T("sys.visible")));
            sb.AppendLine(Lang.T("sys.theme") + "\t" + GetThemeDisplayName(_themeMode));
            sb.AppendLine(Lang.T("sys.rounded") + "\t" + (_useRoundedButtons ? Lang.T("sys.on") : Lang.T("sys.off")));
            sb.AppendLine(Lang.T("sys.lang") + "\t" + Lang.CurrentCode);
            sb.AppendLine(Lang.T("sys.w10Tool") + "\t" + (hasW10 ? Lang.F("sys.toolReady", "signtool_w10.exe") : Lang.T("sys.toolMissing")));
            sb.AppendLine(Lang.T("sys.w11Tool") + "\t" + (hasW11 ? Lang.F("sys.toolReady", "signtool_w11.exe") : Lang.T("sys.toolMissing")));
            sb.AppendLine(Lang.T("sys.activeTool") + "\t" + (string.IsNullOrEmpty(toolPath) ? Lang.T("sys.notFound") : toolSource));
            if (!string.IsNullOrEmpty(toolPath))
                sb.AppendLine(Lang.T("sys.activeToolPath") + "\t" + toolPath);

            using (Form dlg = new Form())
            {
                dlg.Tag = "surface";
                dlg.ShowIcon = true;
                if (_subIcon != null) dlg.Icon = _subIcon;
                dlg.Text = Lang.T("about.sys.title");
                dlg.FormBorderStyle = FormBorderStyle.Sizable;
                dlg.MaximizeBox = true;
                dlg.MinimizeBox = false;
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.ClientSize = new Size(520, 356);
                dlg.MinimumSize = dlg.Size;
                dlg.Font = this.Font;

                Label lblTitle = new Label
                {
                    Text = Lang.T("about.sys.header"),
                    Font = new Font("Microsoft JhengHei UI", 11F, FontStyle.Bold),
                    Tag = "title",
                    Location = new Point(18, 14),
                    Size = new Size(480, 24),
                    UseMnemonic = false,
                    Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
                };

                ThemedTextBox txtInfo = new ThemedTextBox
                {
                    Multiline = true,
                    ReadOnly = true,
                    ScrollBars = ScrollBars.Both,
                    WordWrap = false,
                    Tag = "readonlyBox",
                    Location = new Point(18, 46),
                    Size = new Size(484, 252),
                    Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                    Text = sb.ToString(),
                    SelectionStart = 0,
                    SelectionLength = 0
                };

                dlg.Shown += (s, e) =>
                {
                    ThemeHelper.ApplyTheme(dlg, _isDark, _useRoundedButtons);
                    SendMessage(txtInfo.Handle, EM_SETTABSTOPS, new IntPtr(1), new[] { 78 });
                };

                FlatRoundedButton btnCopy = CreateButton(Lang.T("btn.copyInfo"), 18, 310, 98, 32, ButtonTheme.White);
                btnCopy.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
                btnCopy.Click += (s, e) =>
                {
                    Clipboard.SetText(txtInfo.Text);
                    MessageBox.Show(dlg, Lang.T("dlg.infoCopied"), Lang.T("dlg.tip"), MessageBoxButtons.OK, MessageBoxIcon.Information);
                };

                FlatRoundedButton btnClose = CreateButton(Lang.T("btn.close"), 414, 310, 88, 32, ButtonTheme.Primary);
                btnClose.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
                btnClose.DialogResult = DialogResult.OK;

                dlg.Controls.AddRange(new Control[] { lblTitle, txtInfo, btnCopy, btnClose });
                dlg.AcceptButton = btnClose;
                ThemeHelper.ApplyTheme(dlg, _isDark, _useRoundedButtons);
                dlg.ShowDialog(this);
            }
        }

        // -------------------- 介面狀態更新 --------------------

        private void AppendLog(string message)
        {
            if (this.IsDisposed) return;
            if (this.InvokeRequired)
            {
                if (this.IsHandleCreated) this.BeginInvoke(new Action<string>(AppendLog), message);
                return;
            }
            txtLog.AppendText("[" + DateTime.Now.ToString("HH:mm:ss") + "] " + message + Environment.NewLine);
            lblStatusMsg.Text = message;
        }

        private void SetBusy(bool busy)
        {
            _isBusy = busy;
            if (this.IsDisposed) return;
            if (this.InvokeRequired)
            {
                if (this.IsHandleCreated) this.BeginInvoke(new Action<bool>(SetBusy), busy);
                return;
            }
            bool en = !busy;
            btnCreate.Enabled = en;
            btnLaunchLatest.Enabled = en;
            btnCleanAll.Enabled = en;
            btnImportTemplate.Enabled = en;
            btnBrowseIcon.Enabled = en;
            btnClearIcon.Enabled = en;
            btnRunCopy.Enabled = en;
            btnDeleteCopy.Enabled = en;
            btnClearCopies.Enabled = en;
            btnDeleteCert.Enabled = en;
            btnRemoveByName.Enabled = en;
            btnClearCerts.Enabled = en;
            menuStrip.Enabled = en;
        }

        private void RefreshWorkspaceViews()
        {
            if (this.IsDisposed) return;
            if (this.InvokeRequired)
            {
                if (this.IsHandleCreated) this.BeginInvoke(new Action(RefreshWorkspaceViews));
                return;
            }

            ThemePalette p = ThemeHelper.Palette(_isDark);
            if (File.Exists(AppPaths.TemplatePath))
            {
                long kb = Math.Max(1, (new FileInfo(AppPaths.TemplatePath).Length + 1023) / 1024);
                lblTemplateState.Text = Lang.F("tpl.ready", kb);
                lblTemplateState.Tag = "success";
                lblTemplateState.ForeColor = p.SuccessText;
            }
            else
            {
                lblTemplateState.Text = Lang.F("tpl.missing", AppPaths.TemplatePath);
                lblTemplateState.Tag = "danger";
                lblTemplateState.ForeColor = p.DangerText;
            }

            string foundTool = WorkspaceHelper.FindSignTool(_osInfo, out string toolSource);
            string nextName = Path.GetFileName(WorkspaceHelper.GetNextCopyPath());
            lblNextCopy.Text = Lang.F("tpl.nextLine", nextName, string.IsNullOrEmpty(foundTool) ? Lang.T("tpl.toolMissing") : toolSource);

            miToggleHidden.Checked = WorkspaceHelper.IsDirectoryHidden(AppPaths.WorkDir);
            miToggleRounded.Checked = _useRoundedButtons;
            miToggleAutoUpdate.Checked = AppSettings.AutoCheckUpdate;

            List<string> copies = WorkspaceHelper.GetGeneratedCopyFiles();
            lvCopies.BeginUpdate();
            lvCopies.Items.Clear();
            foreach (string path in copies)
            {
                try
                {
                    FileInfo fi = new FileInfo(path);
                    string desc = "";
                    try { desc = FileVersionInfo.GetVersionInfo(path).FileDescription ?? ""; } catch { }
                    ListViewItem item = new ListViewItem(fi.Name);
                    item.SubItems.Add(desc);
                    item.SubItems.Add(Math.Max(1, (fi.Length + 1023) / 1024) + " KB");
                    item.SubItems.Add(fi.LastWriteTime.ToString("yyyy/MM/dd HH:mm"));
                    item.Tag = path;
                    lvCopies.Items.Add(item);
                }
                catch { }
            }
            lvCopies.EndUpdate();
            lvCopies.FitLastColumn();
            lblStatusCopies.Text = Lang.F("status.copies", copies.Count);

            lvCerts.BeginUpdate();
            lvCerts.Items.Clear();
            if (Directory.Exists(AppPaths.CertDir))
            {
                string[] cerFiles = Directory.GetFiles(AppPaths.CertDir, "*.cer");
                Array.Sort(cerFiles, StringComparer.OrdinalIgnoreCase);
                foreach (string cer in cerFiles)
                {
                    string subject = "(N/A)";
                    string thumb = "";
                    try
                    {
                        using (X509Certificate2 cert = new X509Certificate2(cer))
                        {
                            subject = cert.Subject;
                            thumb = CertHelper.NormalizeThumbprint(cert.Thumbprint);
                        }
                    }
                    catch { }

                    ListViewItem item = new ListViewItem(Path.GetFileName(cer));
                    item.SubItems.Add(subject);
                    item.SubItems.Add(thumb);
                    item.Tag = cer;
                    lvCerts.Items.Add(item);
                }
            }
            lvCerts.EndUpdate();
            lvCerts.FitLastColumn();
        }

        // -------------------- 副本與憑證右鍵操作 --------------------

        private void OpenFileLocation(string filePath)
        {
            if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
            {
                AppendLog(Lang.F("log.fileNotFound", filePath));
                return;
            }
            try { Process.Start("explorer.exe", "/select,\"" + filePath + "\""); }
            catch (Exception ex) { AppendLog(Lang.F("log.openDirErr", ex.Message)); }
        }

        private void OpenSelectedCopyLocation()
        {
            if (lvCopies.SelectedItems.Count == 0) { AppendLog(Lang.T("log.selectCopyFirst")); return; }
            OpenFileLocation(lvCopies.SelectedItems[0].Tag as string);
        }

        private void OpenSelectedCertLocation()
        {
            if (lvCerts.SelectedItems.Count == 0) { AppendLog(Lang.T("log.selectCertFirst")); return; }
            OpenFileLocation(lvCerts.SelectedItems[0].Tag as string);
        }

        private void ViewSelectedCert()
        {
            if (lvCerts.SelectedItems.Count == 0) { AppendLog(Lang.T("log.selectCertFirst")); return; }
            string cerPath = lvCerts.SelectedItems[0].Tag as string;
            if (string.IsNullOrEmpty(cerPath) || !File.Exists(cerPath))
            {
                AppendLog(Lang.F("log.fileNotFound", cerPath));
                return;
            }
            try { Process.Start(new ProcessStartInfo { FileName = cerPath, UseShellExecute = true }); }
            catch (Exception ex) { AppendLog(Lang.F("log.openCertErr", ex.Message)); }
        }

        private static string ExtractCnFromSubject(string subject)
        {
            if (string.IsNullOrEmpty(subject)) return "";
            foreach (string part in subject.Split(','))
            {
                string t = part.Trim();
                if (t.StartsWith("CN=", StringComparison.OrdinalIgnoreCase))
                    return t.Substring(3).Trim();
            }
            return subject.Trim();
        }

        private void ApplySelectedCertToPublisher()
        {
            if (lvCerts.SelectedItems.Count == 0) { AppendLog(Lang.T("log.selectCertFirst")); return; }
            string subject = lvCerts.SelectedItems[0].SubItems[1].Text;
            string cn = ExtractCnFromSubject(subject);
            if (!string.IsNullOrEmpty(cn))
            {
                txtCertName.Text = cn;
                AppendLog(Lang.F("log.certApplied", cn));
            }
        }

        private void CopySelectedCertThumbprint()
        {
            if (lvCerts.SelectedItems.Count == 0) { AppendLog(Lang.T("log.selectCertFirst")); return; }
            string thumb = lvCerts.SelectedItems[0].SubItems[2].Text;
            if (!string.IsNullOrEmpty(thumb))
            {
                Clipboard.SetText(thumb);
                AppendLog(Lang.F("log.thumbCopied", thumb));
            }
        }

        private static Bitmap ExtractExeIconBitmap(string exePath)
        {
            try
            {
                using (Icon ico = Icon.ExtractAssociatedIcon(exePath))
                    return ico != null ? ico.ToBitmap() : null;
            }
            catch { return null; }
        }

        private static Bitmap LoadPreviewBitmap(string path)
        {
            if (string.IsNullOrEmpty(path) || !File.Exists(path)) return null;
            try
            {
                if (string.Equals(Path.GetExtension(path), ".ico", StringComparison.OrdinalIgnoreCase))
                {
                    try { using (Icon ico = new Icon(path, 64, 64)) return ico.ToBitmap(); }
                    catch { using (Icon ico = new Icon(path)) return ico.ToBitmap(); }
                }
                byte[] raw = File.ReadAllBytes(path);
                using (MemoryStream ms = new MemoryStream(raw))
                using (Image img = Image.FromStream(ms))
                    return PeResourceHelper.RenderFitSquareBitmap(img, 64);
            }
            catch { return null; }
        }

        private void EditSelectedCopyInteractive()
        {
            if (_isBusy) return;
            if (lvCopies.SelectedItems.Count == 0) { AppendLog(Lang.T("log.selectCopyFirst")); return; }

            string copyPath = lvCopies.SelectedItems[0].Tag as string;
            if (string.IsNullOrEmpty(copyPath) || !File.Exists(copyPath) || WorkspaceHelper.IsProtectedCoreFile(copyPath))
            {
                AppendLog(Lang.F("log.fileNotFound", copyPath));
                return;
            }

            string copyName = Path.GetFileName(copyPath);
            string curDesc = "";
            string curCompany = txtCertName.Text.Trim();
            try
            {
                FileVersionInfo fvi = FileVersionInfo.GetVersionInfo(copyPath);
                curDesc = fvi.FileDescription ?? "";
                if (!string.IsNullOrEmpty(fvi.CompanyName)) curCompany = fvi.CompanyName;
            }
            catch { }

            string[] pfxFiles = Directory.Exists(AppPaths.CertDir)
                ? Directory.GetFiles(AppPaths.CertDir, "*.pfx")
                : new string[0];
            Array.Sort(pfxFiles, StringComparer.OrdinalIgnoreCase);

            string newDesc = curDesc;
            string newIconPath = "";
            bool doResign = false;
            string chosenPfx = "";
            string editPwd = txtCertPwd.Text;

            using (Form dlg = new Form())
            {
                dlg.Tag = "surface";
                dlg.Text = Lang.T("edit.title");
                dlg.FormBorderStyle = FormBorderStyle.FixedSingle;
                dlg.ShowIcon = true;
                if (_subIcon != null) dlg.Icon = _subIcon;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.ClientSize = new Size(512, 290);
                dlg.Font = this.Font;

                Label lblTarget = new Label
                {
                    Text = Lang.F("edit.target", copyName),
                    Font = new Font("Microsoft JhengHei UI", 10F, FontStyle.Bold),
                    Tag = "title",
                    Location = new Point(18, 14),
                    Size = new Size(476, 22),
                    UseMnemonic = false
                };

                Panel div1 = CreateDivider(18, 42, 476);

                Label lblEditDesc = new Label { Text = Lang.T("lbl.desc"), Location = new Point(18, 56), Size = new Size(108, 22), TextAlign = ContentAlignment.MiddleLeft };
                ThemedTextBox txtEditDesc = new ThemedTextBox { Text = curDesc, Location = new Point(130, 54), Size = new Size(276, 25) };

                Label lblEditIcon = new Label { Text = Lang.T("lbl.icon"), Location = new Point(18, 90), Size = new Size(108, 22), TextAlign = ContentAlignment.MiddleLeft };
                ThemedTextBox txtEditIcon = new ThemedTextBox { Location = new Point(130, 88), Size = new Size(144, 25) };

                FlatRoundedButton btnPick = CreateButton(Lang.T("btn.browse"), 278, 87, 70, 27, ButtonTheme.White);
                FlatRoundedButton btnClr = CreateButton(Lang.T("btn.clear"), 352, 87, 54, 27, ButtonTheme.White);

                Label lblHint = new Label
                {
                    Text = Lang.T("edit.iconHint"),
                    Tag = "muted",
                    Font = new Font("Microsoft JhengHei UI", 8.25F),
                    Location = new Point(130, 117),
                    Size = new Size(278, 18),
                    UseMnemonic = false
                };

                ThemedPictureBox picEdit = new ThemedPictureBox
                {
                    Location = new Point(418, 54),
                    Size = new Size(76, 76)
                };

                Action<Image> setEditPreview = img =>
                {
                    Image old = picEdit.Image;
                    picEdit.Image = img;
                    if (old != null) old.Dispose();
                };
                setEditPreview(ExtractExeIconBitmap(copyPath));

                btnPick.Click += (s, e) =>
                {
                    using (OpenFileDialog ofd = new OpenFileDialog())
                    {
                        ofd.Filter = Lang.T("ofd.img.filter");
                        ofd.Title = Lang.T("ofd.img.title");
                        if (ofd.ShowDialog(dlg) == DialogResult.OK)
                            txtEditIcon.Text = ofd.FileName;
                    }
                };
                btnClr.Click += (s, e) => { txtEditIcon.Text = ""; };
                txtEditIcon.TextChanged += (s, e) =>
                {
                    string p = txtEditIcon.Text.Trim();
                    Bitmap bmp = LoadPreviewBitmap(p);
                    setEditPreview(bmp ?? ExtractExeIconBitmap(copyPath));
                };

                Panel div2 = CreateDivider(18, 144, 476);

                ThemedCheckBox chkResign = new ThemedCheckBox
                {
                    Text = Lang.T("edit.resign"),
                    Location = new Point(18, 154),
                    Size = new Size(476, 22),
                    Checked = pfxFiles.Length > 0,
                    Enabled = pfxFiles.Length > 0
                };

                Label lblCertSel = new Label { Text = Lang.T("edit.certSelect"), Location = new Point(18, 184), Size = new Size(108, 22), TextAlign = ContentAlignment.MiddleLeft };
                ThemedComboBox cboPfx = new ThemedComboBox
                {
                    Location = new Point(130, 182),
                    Size = new Size(364, 25)
                };
                if (pfxFiles.Length > 0)
                {
                    string preferred = txtCertName.Text.Trim() + "_UAC.pfx";
                    int selIdx = 0;
                    for (int i = 0; i < pfxFiles.Length; i++)
                    {
                        string fn = Path.GetFileName(pfxFiles[i]);
                        cboPfx.Items.Add(fn);
                        if (string.Equals(fn, preferred, StringComparison.OrdinalIgnoreCase)) selIdx = i;
                    }
                    cboPfx.SelectedIndex = selIdx;
                }
                else
                {
                    cboPfx.Items.Add(Lang.T("edit.noPfx"));
                    cboPfx.SelectedIndex = 0;
                }

                Label lblEditPwd = new Label { Text = Lang.T("lbl.certPwd"), Location = new Point(18, 214), Size = new Size(108, 22), TextAlign = ContentAlignment.MiddleLeft };
                ThemedTextBox txtEditPwd = new ThemedTextBox
                {
                    Text = txtCertPwd.Text,
                    PasswordChar = '●',
                    Location = new Point(130, 212),
                    Size = new Size(276, 25)
                };
                ThemedCheckBox chkEditShow = new ThemedCheckBox
                {
                    Text = Lang.T("chk.showPwd"),
                    Location = new Point(414, 214),
                    Size = new Size(84, 22)
                };
                chkEditShow.CheckedChanged += (s, e) => txtEditPwd.PasswordChar = chkEditShow.Checked ? '\0' : '●';

                Action syncResignControls = () =>
                {
                    bool en = chkResign.Checked && pfxFiles.Length > 0;
                    cboPfx.Enabled = en;
                    txtEditPwd.Enabled = en;
                    chkEditShow.Enabled = en;
                };
                chkResign.CheckedChanged += (s, e) => syncResignControls();
                syncResignControls();

                FlatRoundedButton btnSave = CreateButton(Lang.T("edit.btnSave"), 308, 248, 90, 30, ButtonTheme.Primary);
                FlatRoundedButton btnCancel = CreateButton(Lang.T("edit.btnCancel"), 404, 248, 90, 30, ButtonTheme.White);
                btnCancel.DialogResult = DialogResult.Cancel;

                btnSave.Click += (s, e) =>
                {
                    string ic = txtEditIcon.Text.Trim();
                    if (!string.IsNullOrEmpty(ic) && !File.Exists(ic))
                    {
                        MessageBox.Show(dlg, Lang.F("log.errNoIcon", ic), Lang.T("dlg.tip"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    if (chkResign.Checked && pfxFiles.Length > 0)
                    {
                        if (string.IsNullOrEmpty(txtEditPwd.Text))
                        {
                            MessageBox.Show(dlg, Lang.T("log.errEmptyCert"), Lang.T("dlg.tip"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            return;
                        }
                        if (txtEditPwd.Text.IndexOf('"') >= 0)
                        {
                            MessageBox.Show(dlg, Lang.T("log.errBadCertPwd"), Lang.T("dlg.tip"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            return;
                        }
                        chosenPfx = pfxFiles[cboPfx.SelectedIndex];
                        editPwd = txtEditPwd.Text;
                        doResign = true;
                    }
                    newDesc = txtEditDesc.Text.Trim();
                    newIconPath = ic;
                    dlg.DialogResult = DialogResult.OK;
                    dlg.Close();
                };

                dlg.FormClosed += (s, e) => setEditPreview(null);
                dlg.Controls.AddRange(new Control[]
                {
                    lblTarget, div1,
                    lblEditDesc, txtEditDesc, lblEditIcon, txtEditIcon, btnPick, btnClr, lblHint, picEdit,
                    div2, chkResign, lblCertSel, cboPfx, lblEditPwd, txtEditPwd, chkEditShow,
                    btnSave, btnCancel
                });
                dlg.AcceptButton = btnSave;
                dlg.CancelButton = btnCancel;
                dlg.Shown += (s, e) => ThemeHelper.ApplyTheme(dlg, _isDark, _useRoundedButtons);
                ThemeHelper.ApplyTheme(dlg, _isDark, _useRoundedButtons);

                if (dlg.ShowDialog(this) != DialogResult.OK) return;
            }

            bool useTimestamp = chkTimestamp.Checked;
            SetBusy(true);
            Thread worker = new Thread(() =>
            {
                try
                {
                    AppendLog("----------------------------------------");
                    AppendLog(Lang.F("log.editStart", copyName));

                    PeResourceHelper.StripExistingSignature(copyPath);

                    List<IconFrame> iconFrames = !string.IsNullOrEmpty(newIconPath)
                        ? PeResourceHelper.LoadIconFrames(newIconPath)
                        : null;

                    if (!PeResourceHelper.UpdateExeResources(copyPath, newDesc, curCompany, iconFrames, out string resErr))
                    {
                        AppendLog(Lang.F("log.editErr", resErr));
                        return;
                    }

                    if (doResign)
                    {
                        string signTool = WorkspaceHelper.FindSignTool(_osInfo, out _);
                        if (string.IsNullOrEmpty(signTool))
                        {
                            AppendLog(Lang.F("log.toolMissingWarn", AppPaths.WorkDir));
                            return;
                        }
                        if (!CertHelper.SignExecutable(signTool, chosenPfx, editPwd, useTimestamp, copyPath, out string signOut))
                        {
                            AppendLog(Lang.F("log.step4Err", signOut));
                            return;
                        }
                        PeResourceHelper.RefreshShellIcon(copyPath);
                        AppendLog(Lang.F("log.editDone", copyName));
                    }
                    else
                    {
                        PeResourceHelper.RefreshShellIcon(copyPath);
                        AppendLog(Lang.F("log.editDoneUnsigned", copyName));
                    }
                }
                catch (Exception ex)
                {
                    AppendLog(Lang.F("log.editErr", ex.Message));
                }
                finally
                {
                    RefreshWorkspaceViews();
                    SetBusy(false);
                }
            });
            worker.IsBackground = true;
            worker.Start();
        }

        // -------------------- 範本與副本操作 --------------------

        private void ToggleWorkDirHidden()
        {
            try
            {
                bool targetHidden = !WorkspaceHelper.IsDirectoryHidden(AppPaths.WorkDir);
                WorkspaceHelper.SetDirectoryHidden(AppPaths.WorkDir, targetHidden);
                AppSettings.HideWorkDir = targetHidden;
                AppSettings.Save();
                RefreshWorkspaceViews();
                AppendLog(targetHidden ? Lang.F("log.dirHiddenOn", AppPaths.WorkDir) : Lang.F("log.dirHiddenOff", AppPaths.WorkDir));
            }
            catch (Exception ex)
            {
                AppendLog(Lang.F("log.dirHiddenErr", ex.Message));
            }
        }

        private void OpenFolder(string dir)
        {
            try
            {
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                Process.Start("explorer.exe", "\"" + dir + "\"");
            }
            catch (Exception ex)
            {
                AppendLog(Lang.F("log.openDirErr", ex.Message));
            }
        }

        private void ImportTemplateInteractive(string presetPath)
        {
            string src = presetPath;
            if (string.IsNullOrEmpty(src))
            {
                using (OpenFileDialog ofd = new OpenFileDialog())
                {
                    ofd.Filter = Lang.T("ofd.exe.filter");
                    ofd.Title = Lang.T("ofd.exe.title");
                    if (ofd.ShowDialog(this) != DialogResult.OK) return;
                    src = ofd.FileName;
                }
            }

            if (WorkspaceHelper.IsProtectedCoreFile(src))
            {
                AppendLog(Lang.T("log.coreAlready"));
                return;
            }

            if (File.Exists(AppPaths.TemplatePath))
            {
                if (MessageBox.Show(this,
                    Lang.F("dlg.replaceTpl.body", AppPaths.TemplatePath, Path.GetFileName(src)),
                    Lang.T("dlg.replaceTpl.title"),
                    MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                    return;
            }

            try
            {
                if (!Directory.Exists(AppPaths.WorkDir)) Directory.CreateDirectory(AppPaths.WorkDir);
                if (File.Exists(AppPaths.TemplatePath)) File.SetAttributes(AppPaths.TemplatePath, FileAttributes.Normal);
                File.Copy(src, AppPaths.TemplatePath, true);
                File.SetAttributes(AppPaths.TemplatePath, FileAttributes.Hidden);
                AppendLog(Lang.F("log.tplImported", AppPaths.TemplatePath));
                RefreshWorkspaceViews();
            }
            catch (Exception ex)
            {
                AppendLog(Lang.F("log.tplImportErr", ex.Message));
            }
        }

        private void LaunchExecutable(string path)
        {
            if (this.IsDisposed) return;
            if (this.InvokeRequired)
            {
                if (this.IsHandleCreated) this.BeginInvoke(new Action<string>(LaunchExecutable), path);
                return;
            }

            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                AppendLog(Lang.F("log.fileNotFound", path));
                return;
            }
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo
                {
                    FileName = path,
                    UseShellExecute = true,
                    WorkingDirectory = Path.GetDirectoryName(path)
                };
                Process.Start(psi);
                AppendLog(Lang.F("log.launched", Path.GetFileName(path)));
            }
            catch (System.ComponentModel.Win32Exception ex)
            {
                if (ex.NativeErrorCode == 1223)
                    AppendLog(Lang.F("log.uacCanceled", Path.GetFileName(path)));
                else
                    AppendLog(Lang.F("log.launchErr", ex.Message));
            }
            catch (Exception ex)
            {
                AppendLog(Lang.F("log.launchErr", ex.Message));
            }
        }

        private void LaunchLatestCopy()
        {
            List<string> copies = WorkspaceHelper.GetGeneratedCopyFiles();
            if (copies.Count == 0) { AppendLog(Lang.T("log.noCopies")); return; }
            LaunchExecutable(copies[copies.Count - 1]);
        }

        private void RunSelectedCopy()
        {
            if (lvCopies.SelectedItems.Count == 0) { AppendLog(Lang.T("log.selectCopyFirst")); return; }
            LaunchExecutable(lvCopies.SelectedItems[0].Tag as string);
        }

        private void DeleteSelectedCopyInteractive()
        {
            if (lvCopies.SelectedItems.Count == 0) { AppendLog(Lang.T("log.selectCopyFirst")); return; }
            string path = lvCopies.SelectedItems[0].Tag as string;
            string name = Path.GetFileName(path);
            if (WorkspaceHelper.IsProtectedCoreFile(path)) return;

            if (MessageBox.Show(this, Lang.F("dlg.deleteCopy.body", name), Lang.T("dlg.deleteCopy.title"), MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            if (WorkspaceHelper.DeleteCopyFile(path, out string err)) AppendLog(Lang.F("log.deletedCopy", name));
            else AppendLog(Lang.F("log.deleteCopyErr", name, err));
            RefreshWorkspaceViews();
        }

        private int DeleteAllCopies(out int failedCount)
        {
            int deleted = 0;
            failedCount = 0;
            foreach (string path in WorkspaceHelper.GetGeneratedCopyFiles())
            {
                if (WorkspaceHelper.DeleteCopyFile(path, out string err)) deleted++;
                else
                {
                    failedCount++;
                    AppendLog(Lang.F("log.deleteCopyErr", Path.GetFileName(path), err));
                }
            }
            return deleted;
        }

        private void ClearAllCopiesInteractive()
        {
            List<string> copies = WorkspaceHelper.GetGeneratedCopyFiles();
            if (copies.Count == 0) { AppendLog(Lang.T("log.clearCopiesEmpty")); return; }
            if (MessageBox.Show(this, Lang.F("dlg.clearCopies.body", copies.Count), Lang.T("dlg.clearCopies.title"), MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;

            int deleted = DeleteAllCopies(out int failed);
            AppendLog(Lang.F("log.clearCopiesDone", deleted, failed));
            RefreshWorkspaceViews();
        }

        // -------------------- 建立副本並簽章 --------------------

        private void BtnCreate_Click(object sender, EventArgs e)
        {
            if (_isBusy) return;

            string fileDesc = txtDesc.Text.Trim();
            string iconPath = txtIcon.Text.Trim();
            string certName = txtCertName.Text.Trim();
            string certPwd = txtCertPwd.Text;
            bool useTimestamp = chkTimestamp.Checked;
            bool launchAfter = chkLaunchAfter.Checked;

            if (!File.Exists(AppPaths.TemplatePath)) { AppendLog(Lang.F("log.errNoTpl", AppPaths.TemplatePath)); return; }
            if (string.IsNullOrEmpty(certName) || string.IsNullOrEmpty(certPwd)) { AppendLog(Lang.T("log.errEmptyCert")); return; }
            if (WorkspaceHelper.ContainsAny(certName, "'\"\\/:*?<>|,+=;")) { AppendLog(Lang.T("log.errBadCertName")); return; }
            if (certPwd.IndexOf('"') >= 0) { AppendLog(Lang.T("log.errBadCertPwd")); return; }
            if (!string.IsNullOrEmpty(iconPath) && !File.Exists(iconPath)) { AppendLog(Lang.F("log.errNoIcon", iconPath)); return; }

            SetBusy(true);

            Thread worker = new Thread(() =>
            {
                string copyPath = null;
                bool success = false;
                try
                {
                    AppendLog("----------------------------------------");

                    string signTool = WorkspaceHelper.FindSignTool(_osInfo, out string toolSource);
                    if (string.IsNullOrEmpty(signTool)) { AppendLog(Lang.F("log.toolMissingWarn", AppPaths.WorkDir)); return; }
                    AppendLog(Lang.F("log.stepUseTool", toolSource));

                    if (!Directory.Exists(AppPaths.WorkDir)) Directory.CreateDirectory(AppPaths.WorkDir);
                    if (!Directory.Exists(AppPaths.CertDir)) Directory.CreateDirectory(AppPaths.CertDir);
                    WorkspaceHelper.EnsureCoreFilesHidden();

                    copyPath = WorkspaceHelper.GetNextCopyPath();
                    string copyName = Path.GetFileName(copyPath);
                    AppendLog(Lang.F("log.step1Copy", copyName));
                    File.Copy(AppPaths.TemplatePath, copyPath, false);
                    File.SetAttributes(copyPath, FileAttributes.Normal);

                    if (!string.IsNullOrEmpty(fileDesc) || !string.IsNullOrEmpty(iconPath))
                    {
                        AppendLog(Lang.F("log.step2Res", copyName));
                        PeResourceHelper.StripExistingSignature(copyPath);

                        List<IconFrame> iconFrames = !string.IsNullOrEmpty(iconPath) ? PeResourceHelper.LoadIconFrames(iconPath) : null;
                        if (!PeResourceHelper.UpdateExeResources(copyPath, fileDesc, certName, iconFrames, out string resErr))
                        {
                            AppendLog(Lang.F("log.step2Err", resErr));
                            return;
                        }
                    }
                    else
                    {
                        AppendLog(Lang.T("log.step2Skip"));
                    }

                    string pfxPath = Path.Combine(AppPaths.CertDir, certName + "_UAC.pfx");
                    string cerPath = Path.Combine(AppPaths.CertDir, certName + "_UAC.cer");

                    AppendLog(Lang.F("log.step3Cert", certName));
                    if (!ProcessRunner.IsAdministrator()) AppendLog(Lang.T("log.uacElevatingCert"));

                    if (!CertHelper.CreateAndTrustCert(certName, certPwd, pfxPath, cerPath, out string thumb, out bool uacCanceled, out bool missingFiles, out string certErr))
                    {
                        if (uacCanceled) AppendLog(Lang.T("log.uacCertCanceled"));
                        else if (missingFiles) AppendLog(Lang.T("log.step3NoFiles"));
                        else AppendLog(Lang.F("log.step3CertErr", certErr));
                        return;
                    }
                    AppendLog(Lang.F("log.step3Ok", thumb));

                    AppendLog(Lang.F("log.step4Sign", copyName));
                    if (!CertHelper.SignExecutable(signTool, pfxPath, certPwd, useTimestamp, copyPath, out string signOut))
                    {
                        AppendLog(Lang.F("log.step4Err", signOut));
                        return;
                    }

                    PeResourceHelper.RefreshShellIcon(copyPath);
                    success = true;
                    AppendLog(Lang.F("log.createDone", copyName));

                    if (launchAfter) LaunchExecutable(copyPath);
                }
                catch (Exception ex)
                {
                    AppendLog(Lang.F("log.exception", ex.Message));
                }
                finally
                {
                    if (!success && !string.IsNullOrEmpty(copyPath) && !WorkspaceHelper.IsProtectedCoreFile(copyPath))
                    {
                        if (WorkspaceHelper.DeleteCopyFile(copyPath, out _))
                            AppendLog(Lang.F("log.cleanupPartial", Path.GetFileName(copyPath)));
                    }
                    RefreshWorkspaceViews();
                    SetBusy(false);
                }
            });
            worker.IsBackground = true;
            worker.Start();
        }

        // -------------------- 憑證清理與一鍵清理 --------------------

        private void RemoveCurrentNameCertInteractive()
        {
            if (_isBusy) return;
            string certName = txtCertName.Text.Trim();
            if (string.IsNullOrEmpty(certName)) { AppendLog(Lang.T("log.errInputCertName")); return; }
            if (MessageBox.Show(this, Lang.F("dlg.removeNameCert.body", certName), Lang.T("dlg.removeNameCert.title"), MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;

            SetBusy(true);
            Thread worker = new Thread(() =>
            {
                try
                {
                    if (!ProcessRunner.IsAdministrator()) AppendLog(Lang.T("log.uacElevatingRemove"));
                    if (!CertHelper.RemoveCertsByExactCNAuto(certName, out int myCount, out int rootCount, out bool uacCanceled, out string err))
                    {
                        if (uacCanceled) AppendLog(Lang.T("log.uacRemoveCanceled"));
                        else AppendLog(Lang.F("log.removeCertErr", err));
                        return;
                    }

                    WorkspaceHelper.TryDeleteFile(Path.Combine(AppPaths.CertDir, certName + "_UAC.pfx"));
                    WorkspaceHelper.TryDeleteFile(Path.Combine(AppPaths.CertDir, certName + "_UAC.cer"));
                    AppendLog(Lang.F("log.removeNameDone", certName, myCount, rootCount));
                }
                catch (Exception ex)
                {
                    AppendLog(Lang.F("log.removeCertErr", ex.Message));
                }
                finally
                {
                    RefreshWorkspaceViews();
                    SetBusy(false);
                }
            });
            worker.IsBackground = true;
            worker.Start();
        }

        private void RemoveSelectedCertInteractive()
        {
            if (_isBusy) return;
            if (lvCerts.SelectedItems.Count == 0) { AppendLog(Lang.T("log.selectCertFirst")); return; }
            string cerPath = lvCerts.SelectedItems[0].Tag as string;
            string thumb = lvCerts.SelectedItems[0].SubItems[2].Text;
            string baseName = Path.GetFileNameWithoutExtension(cerPath);
            string pfxPath = Path.Combine(AppPaths.CertDir, baseName + ".pfx");

            if (MessageBox.Show(this, Lang.F("dlg.removeCert.body", baseName), Lang.T("dlg.removeCert.title"), MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;

            SetBusy(true);
            Thread worker = new Thread(() =>
            {
                try
                {
                    int myCount = 0, rootCount = 0;
                    if (!string.IsNullOrEmpty(thumb))
                    {
                        if (!ProcessRunner.IsAdministrator()) AppendLog(Lang.T("log.uacElevatingRemove"));
                        if (!CertHelper.RemoveCertsByThumbprintsAuto(new[] { thumb }, out myCount, out rootCount, out bool uacCanceled, out string err))
                        {
                            if (uacCanceled) AppendLog(Lang.T("log.uacRemoveCanceled"));
                            else AppendLog(Lang.F("log.removeCertErr", err));
                            return;
                        }
                    }

                    WorkspaceHelper.TryDeleteFile(cerPath);
                    WorkspaceHelper.TryDeleteFile(pfxPath);
                    AppendLog(Lang.F("log.removeCertDone", baseName, myCount, rootCount));
                }
                catch (Exception ex)
                {
                    AppendLog(Lang.F("log.removeCertErr", ex.Message));
                }
                finally
                {
                    RefreshWorkspaceViews();
                    SetBusy(false);
                }
            });
            worker.IsBackground = true;
            worker.Start();
        }

        private bool ClearAllTrackedCertsWorker(out string summary, out bool uacCanceled)
        {
            summary = "";
            uacCanceled = false;
            try
            {
                HashSet<string> thumbs = CertHelper.CollectAllTrackedThumbprints();
                int myCount = 0, rootCount = 0;
                if (thumbs.Count > 0)
                {
                    if (!ProcessRunner.IsAdministrator()) AppendLog(Lang.T("log.uacElevatingRemove"));
                    if (!CertHelper.RemoveCertsByThumbprintsAuto(thumbs, out myCount, out rootCount, out uacCanceled, out string err))
                    {
                        summary = err;
                        return false;
                    }
                }

                int fileCount = 0;
                if (Directory.Exists(AppPaths.CertDir))
                {
                    foreach (string f in Directory.GetFiles(AppPaths.CertDir))
                    {
                        try
                        {
                            File.SetAttributes(f, FileAttributes.Normal);
                            File.Delete(f);
                            fileCount++;
                        }
                        catch { }
                    }
                }
                summary = Lang.F("log.clearCertsSummary", myCount, rootCount, fileCount);
                return true;
            }
            catch (Exception ex)
            {
                summary = ex.Message;
                return false;
            }
        }

        private void ClearAllCertsInteractive()
        {
            if (_isBusy) return;
            if (MessageBox.Show(this, Lang.T("dlg.clearCerts.body"), Lang.T("dlg.clearCerts.title"), MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;

            SetBusy(true);
            Thread worker = new Thread(() =>
            {
                try
                {
                    if (ClearAllTrackedCertsWorker(out string summary, out bool uacCanceled))
                        AppendLog(Lang.F("log.clearCertsDone", summary));
                    else if (uacCanceled)
                        AppendLog(Lang.T("log.uacRemoveCanceled"));
                    else
                        AppendLog(Lang.F("log.clearCertsErr", summary));
                }
                finally
                {
                    RefreshWorkspaceViews();
                    SetBusy(false);
                }
            });
            worker.IsBackground = true;
            worker.Start();
        }

        private void CleanAllInteractive()
        {
            if (_isBusy) return;
            List<string> copies = WorkspaceHelper.GetGeneratedCopyFiles();
            if (MessageBox.Show(this, Lang.F("dlg.cleanAll.body", copies.Count), Lang.T("dlg.cleanAll.title"), MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;

            SetBusy(true);
            Thread worker = new Thread(() =>
            {
                try
                {
                    bool certOk = ClearAllTrackedCertsWorker(out string certSummary, out bool uacCanceled);
                    if (uacCanceled) { AppendLog(Lang.T("log.cleanAllCanceled")); return; }

                    int copyDeleted = DeleteAllCopies(out int copyFail);
                    AppendLog(certOk
                        ? Lang.F("log.cleanAllCertOk", certSummary)
                        : Lang.F("log.cleanAllCertErr", certSummary));
                    AppendLog(Lang.F("log.cleanAllCopyDone", copyDeleted, copyFail));
                }
                finally
                {
                    RefreshWorkspaceViews();
                    SetBusy(false);
                }
            });
            worker.IsBackground = true;
            worker.Start();
        }

        // -------------------- 拖曳與圖示預覽 --------------------

        private void BtnBrowseIcon_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Filter = Lang.T("ofd.img.filter");
                ofd.Title = Lang.T("ofd.img.title");
                if (ofd.ShowDialog(this) == DialogResult.OK) txtIcon.Text = ofd.FileName;
            }
        }

        private void MainForm_DragEnter(object sender, DragEventArgs e)
        {
            e.Effect = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
        }

        private void MainForm_DragDrop(object sender, DragEventArgs e)
        {
            if (!(e.Data.GetData(DataFormats.FileDrop) is string[] files) || files.Length == 0) return;

            foreach (string file in files)
            {
                string ext = Path.GetExtension(file).ToLowerInvariant();
                if (ext == ".exe") ImportTemplateInteractive(file);
                else if (ext == ".ico" || ext == ".png" || ext == ".jpg" ||
                         ext == ".jpeg" || ext == ".bmp" || ext == ".gif")
                {
                    txtIcon.Text = file;
                    AppendLog(Lang.F("log.iconLoaded", Path.GetFileName(file)));
                }
            }
        }

        private void DisposePreviewImage()
        {
            if (picPreview.Image != null)
            {
                Image old = picPreview.Image;
                picPreview.Image = null;
                old.Dispose();
            }
        }

        private void UpdatePreviewImage(string path)
        {
            DisposePreviewImage();
            Bitmap bmp = LoadPreviewBitmap(path);
            if (bmp != null) picPreview.Image = bmp;
        }
    }
}