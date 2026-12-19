using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using EdgeRedirector.Shared;

namespace EdgeRedirectorSetup
{
    public sealed class WizardForm : Form
    {
        private enum WizardPage
        {
            SmartSetup = 0,
            AutoApply = 1,
            Finish = 2,
            Maintenance = 10,
            UninstallProgress = 11
        }

        private sealed class BrowserChoiceItem
        {
            public bool IsAuto { get; set; }
            public string ExePath { get; set; }
            public string FriendlyName { get; set; }
            public string DisplayText { get; set; }

            public override string ToString()
            {
                return DisplayText ?? string.Empty;
            }
        }

        private readonly Color AccentBlue = Color.FromArgb(0, 103, 192);
        private readonly Color SidebarBg = Color.FromArgb(243, 246, 251);
        private readonly Color BorderGray = Color.FromArgb(220, 225, 234);
        private readonly Color TextPrimary = Color.FromArgb(28, 32, 38);
        private readonly Color TextMuted = Color.FromArgb(92, 100, 112);
        private readonly Color SuccessBg = Color.FromArgb(232, 246, 237);
        private readonly Color SuccessBorder = Color.FromArgb(52, 152, 86);
        private readonly Color SuccessText = Color.FromArgb(22, 92, 46);
        private readonly Color InfoBg = Color.FromArgb(238, 245, 255);
        private readonly Color InfoBorder = Color.FromArgb(56, 128, 214);
        private readonly Color WarnBg = Color.FromArgb(255, 248, 225);
        private readonly Color WarnBorder = Color.FromArgb(214, 162, 24);
        private readonly Color WarnText = Color.FromArgb(148, 86, 0);
        private readonly Color CardNeutralBg = Color.FromArgb(249, 250, 252);

        private WizardPage _currentPage;
        private readonly bool _forceUninstallMode;
        private DiagnosticInfo _diag;
        private ConfigStore _config;
        private List<BrowserInfo> _browsers;
        private string _customBrowsedPath = string.Empty;
        private string _wingetPath = string.Empty;
        private bool _operationRunning;
        private bool _suppressLangEvent;
        private bool _suppressBrowserEvent;
        private bool _optsExpanded;
        private bool _settingsOpened;
        private bool _copiedClicked;
        private bool _uninstallDone;
        private int _uninstallExitCode;
        private bool _lastApplyReplaceChecked = true;
        private bool _lastApplyProtocolOnly;
        private SetupScenario _effectiveScenario;
        private string _qaConflictOverride = string.Empty;

        private Font _stepFontActive;
        private Font _stepFontDone;
        private Font _stepFontPending;

        // Chrome layout
        private Icon _appIcon;
        private Bitmap _appIconBitmap;
        private Panel _sidebar;
        private PictureBox _pbBrandIcon;
        private Label _lblSubBrand;
        private Label _lblLangTitle;
        private ComboBox _cbLang;
        private Label[] _stepLabels;
        private Label _lblSidebarNote;
        private Panel _contentHost;
        private Panel _footer;
        private FlowLayoutPanel _footerButtons;
        private Button _btnBack;
        private Button _btnNext;
        private Button _btnCancel;
        private Button _btnFooterUninstall;
        private Timer _pollTimer;

        // Pages
        private Panel _pageSmart;
        private Panel _pageApply;
        private Panel _pageFinish;
        private Panel _pageMaintenance;
        private Panel _pageUninstall;

        // Page 1: SmartSetup controls
        private Label _lblS1Heading;
        private Label _lblS1Sub;
        private Panel _pnlStatusBanner;
        private Label _lblBannerTitle;
        private Label _lblBannerBody;

        private Panel _pnlBrowserCard;
        private Label _lblBrowserTitle;
        private ComboBox _cbBrowsers;
        private Button _btnBrowse;
        private Label _lblBrowserTip;
        private Button _btnTipDefaultApps;

        private Panel _pnlActionCard;
        private Label _lblActionTitle;
        private Label _lblActionBody;
        private CheckBox _chkReplaceConflict;
        private Label _lblConflictUncheckedNote;
        private FlowLayoutPanel _pnlLockoutBtns;
        private Button _btnLockoutWinget;
        private Button _btnLockoutDownload;
        private Button _btnLockoutRecheck;
        private Button _btnLockoutBg;
        private FlowLayoutPanel _pnlNoBrowserBtns;
        private Button _btnNoBrowserChrome;
        private Button _btnNoBrowserBrowse;
        private Button _btnNoBrowserRecheck;

        private Button _btnOptsToggle;
        private Panel _pnlOpts;
        private CheckBox _chkHolo;
        private CheckBox _chkProtocolOnly;

        // Page 2: AutoApply controls
        private Label _lblA2Heading;
        private ProgressBar _pbApply;
        private TextBox _txtApplyLog;
        private Panel _pnlUacRetryCard;
        private Label _lblUacTitle;
        private Label _lblUacBody;
        private Button _btnUacRetry;
        private Button _btnUacManual;

        private Panel _pnlWingetFailCard;
        private Label _lblWingetFailTitle;
        private Label _lblWingetFailBody;
        private Button _btnWingetDownload;
        private Button _btnWingetRecheck;
        private Button _btnWingetBg;

        private Panel _pnlManualGuideCard;
        private Label _lblManualTitle;
        private Label _lblManualSub;
        private Button _btnOpenDefaultApps;
        private Label _lblManualStatus;
        private Label _lblStep1;
        private Button _btnCopyAppName;
        private Label _lblStep2;
        private Label _lblStep3;
        private Label _lblManualHint;
        private Button _btnManualIfeo;

        // Page 3: Finish controls
        private Label _lblF3Heading;
        private Panel _pnlFinishBanner;
        private Label _lblFinishBannerTitle;
        private Label _lblFinishBannerBody;
        private Panel _pnlTestCard;
        private Label _lblTestTitle;
        private Button _btnRunTest;
        private Label _lblTestExpect;
        private Panel _pnlEdgeTipCard;
        private Label _lblEdgeTipText;
        private Button _btnEdgeTipDefaultApps;
        private Panel _pnlRemoveCard;
        private Label _lblRemoveTitle;
        private Label _lblRemovePath;

        // Page 4: Maintenance controls
        private Label _lblMaintHeading;
        private Panel _pnlMaintStatus;
        private Label _lblMaintStatusText;
        private Button _btnMaintTest;
        private Button _btnMaintRepair;
        private Label _lblMaintRepairDesc;
        private Button _btnMaintRemove;
        private Label _lblMaintRemoveDesc;

        // Page 5: UninstallProgress controls
        private Label _lblUninstallTitle;
        private ProgressBar _pbUninstall;
        private TextBox _txtUninstallLog;

        public WizardForm(bool uninstallMode)
        {
            _forceUninstallMode = uninstallMode;
            _diag = RegistryManager.Diagnose();
            _config = ConfigStore.LoadReadOnly();
            _config.Language = Strings.CurrentLanguage;
            _browsers = BrowserResolver.EnumerateInstalledBrowsers();
            _wingetPath = SetupEngine.FindWingetExePath();
            _effectiveScenario = _diag.Scenario;

            SuspendLayout();

            Font = new Font("Malgun Gothic", 9.4f, FontStyle.Regular, GraphicsUnit.Point);
            BackColor = Color.White;
            ForeColor = TextPrimary;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;

            _stepFontActive = new Font("Malgun Gothic", 9.4f, FontStyle.Bold, GraphicsUnit.Point);
            _stepFontDone = new Font("Malgun Gothic", 9.1f, FontStyle.Regular, GraphicsUnit.Point);
            _stepFontPending = new Font("Malgun Gothic", 9.1f, FontStyle.Regular, GraphicsUnit.Point);

            InitializeChrome();
            BuildAllPages();

            // Set AutoScaleMode & ClientSize AFTER all controls are added so WinForms scales uniformly at 125%/150% DPI.
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(820, 580);

            ResumeLayout(false);
            PerformLayout();

            _pollTimer = new Timer();
            _pollTimer.Interval = 1500;
            _pollTimer.Tick += OnPollAssociation;

            PopulateBrowserDropdown(true);
            _chkHolo.Checked = _config.HandleHolographic;
            _chkReplaceConflict.Checked = true;
            _chkProtocolOnly.Checked = false;
            ApplyLanguage();

            if (_forceUninstallMode)
            {
                if (_diag.IsInstalled)
                {
                    ShowPage(WizardPage.Maintenance);
                }
                else
                {
                    ShowLocalizedDialog(
                        Strings.T("uninstall.not_installed"),
                        Strings.T("uninstall.info_title"),
                        false,
                        SystemIcons.Information);
                    Load += delegate { Close(); };
                }
            }
            else if (_diag.IsInstalled && _diag.ProtocolRedirectActive)
            {
                ShowPage(WizardPage.Maintenance);
            }
            else
            {
                ShowPage(WizardPage.SmartSetup);
            }
        }

        private void InitializeChrome()
        {
            Text = Strings.F("win.title", RegistryManager.Version);

            _sidebar = new Panel();
            _sidebar.Size = new Size(216, 518);
            _sidebar.Dock = DockStyle.Left;
            _sidebar.BackColor = SidebarBg;

            try
            {
                _appIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                if (_appIcon != null)
                {
                    Icon = _appIcon;
                    _appIconBitmap = _appIcon.ToBitmap();
                }
            }
            catch
            {
            }

            _pbBrandIcon = new PictureBox();
            _pbBrandIcon.Bounds = new Rectangle(18, 19, 28, 28);
            _pbBrandIcon.SizeMode = PictureBoxSizeMode.Zoom;
            _pbBrandIcon.BackColor = Color.Transparent;
            if (_appIconBitmap != null)
            {
                _pbBrandIcon.Image = _appIconBitmap;
            }
            _sidebar.Controls.Add(_pbBrandIcon);

            Label brand = MakeLabel("EdgeRedirector", 53, 19, 148, 28, AccentBlue);
            brand.Font = new Font("Malgun Gothic", 12.2f, FontStyle.Bold, GraphicsUnit.Point);
            brand.TextAlign = ContentAlignment.MiddleLeft;
            _sidebar.Controls.Add(brand);

            _lblSubBrand = MakeLabel("", 18, 52, 180, 40, TextMuted);
            _lblSubBrand.Font = new Font("Malgun Gothic", 8.4f, FontStyle.Regular, GraphicsUnit.Point);
            _sidebar.Controls.Add(_lblSubBrand);

            Panel sep1 = new Panel();
            sep1.BackColor = BorderGray;
            sep1.Bounds = new Rectangle(18, 96, 180, 1);
            _sidebar.Controls.Add(sep1);

            _lblLangTitle = MakeLabel("", 18, 108, 180, 20, TextMuted);
            _lblLangTitle.Font = new Font("Malgun Gothic", 8.2f, FontStyle.Bold, GraphicsUnit.Point);
            _sidebar.Controls.Add(_lblLangTitle);

            _cbLang = new ComboBox();
            _cbLang.DropDownStyle = ComboBoxStyle.DropDownList;
            _cbLang.Font = new Font("Malgun Gothic", 9f, FontStyle.Regular, GraphicsUnit.Point);
            _cbLang.Items.Add("English");
            _cbLang.Items.Add("한국어");
            _cbLang.Bounds = new Rectangle(18, 130, 180, 26);
            _suppressLangEvent = true;
            _cbLang.SelectedIndex = string.Equals(Strings.CurrentLanguage, "ko", StringComparison.OrdinalIgnoreCase) ? 1 : 0;
            _suppressLangEvent = false;
            _cbLang.SelectedIndexChanged += OnLanguageChanged;
            _sidebar.Controls.Add(_cbLang);

            Panel sep2 = new Panel();
            sep2.BackColor = BorderGray;
            sep2.Bounds = new Rectangle(18, 168, 180, 1);
            _sidebar.Controls.Add(sep2);

            _stepLabels = new Label[3];
            for (int i = 0; i < _stepLabels.Length; i++)
            {
                Label lbl = MakeLabel("", 18, 186 + (i * 40), 182, 28, TextMuted);
                lbl.TextAlign = ContentAlignment.MiddleLeft;
                _stepLabels[i] = lbl;
                _sidebar.Controls.Add(lbl);
            }

            _lblSidebarNote = MakeLabel("", 0, 0, 216, 80, TextMuted);
            _lblSidebarNote.Font = new Font("Malgun Gothic", 8.2f, FontStyle.Regular, GraphicsUnit.Point);
            _lblSidebarNote.Dock = DockStyle.Bottom;
            _lblSidebarNote.Padding = new Padding(18, 0, 14, 18);
            _lblSidebarNote.TextAlign = ContentAlignment.BottomLeft;
            _sidebar.Controls.Add(_lblSidebarNote);

            _footer = new Panel();
            _footer.Size = new Size(820, 62);
            _footer.Dock = DockStyle.Bottom;
            _footer.BackColor = Color.FromArgb(248, 249, 251);

            Panel footerLine = new Panel();
            footerLine.Dock = DockStyle.Top;
            footerLine.Height = 1;
            footerLine.BackColor = BorderGray;
            _footer.Controls.Add(footerLine);

            _footerButtons = new FlowLayoutPanel();
            _footerButtons.Dock = DockStyle.Right;
            _footerButtons.FlowDirection = FlowDirection.RightToLeft;
            _footerButtons.AutoSize = true;
            _footerButtons.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            _footerButtons.WrapContents = false;
            _footerButtons.Padding = new Padding(0, 13, 20, 13);
            _footerButtons.BackColor = Color.Transparent;

            _btnCancel = MakeButton("", 0, 0, 96, 34, false);
            _btnCancel.Margin = new Padding(10, 0, 0, 0);
            _btnCancel.Click += delegate { Close(); };

            _btnNext = MakeButton("", 0, 0, 174, 34, true);
            _btnNext.Margin = new Padding(10, 0, 0, 0);
            _btnNext.Click += OnNextClick;

            _btnBack = MakeButton("", 0, 0, 96, 34, false);
            _btnBack.Margin = new Padding(10, 0, 0, 0);
            _btnBack.Click += OnBackClick;

            _btnFooterUninstall = MakeButton("", 0, 0, 96, 34, false);
            _btnFooterUninstall.Margin = new Padding(10, 0, 0, 0);
            _btnFooterUninstall.Click += OnRemoveClick;

            // RTL order renders visually left-to-right: [Uninstall] [Back] [1-Click Auto Setup] [Cancel]
            _footerButtons.Controls.Add(_btnCancel);
            _footerButtons.Controls.Add(_btnNext);
            _footerButtons.Controls.Add(_btnBack);
            _footerButtons.Controls.Add(_btnFooterUninstall);
            _footer.Controls.Add(_footerButtons);

            _contentHost = new Panel();
            _contentHost.Size = new Size(604, 518);
            _contentHost.Dock = DockStyle.Fill;
            _contentHost.BackColor = Color.White;
            _contentHost.AutoScroll = true;

            // Reverse priority dock order: Fill -> Left -> Bottom so footer spans full 820px width.
            Controls.Add(_contentHost);
            Controls.Add(_sidebar);
            Controls.Add(_footer);

            FormClosing += delegate(object s, FormClosingEventArgs e)
            {
                if (_operationRunning)
                {
                    e.Cancel = true;
                    return;
                }
                if (_pollTimer != null)
                {
                    _pollTimer.Stop();
                }
            };

            FormClosed += delegate
            {
                if (_pollTimer != null) { _pollTimer.Dispose(); _pollTimer = null; }
                if (_stepFontActive != null) { _stepFontActive.Dispose(); _stepFontActive = null; }
                if (_stepFontDone != null) { _stepFontDone.Dispose(); _stepFontDone = null; }
                if (_stepFontPending != null) { _stepFontPending.Dispose(); _stepFontPending = null; }
                if (_pbBrandIcon != null) { _pbBrandIcon.Image = null; }
                if (_appIconBitmap != null) { _appIconBitmap.Dispose(); _appIconBitmap = null; }
                if (_appIcon != null) { _appIcon.Dispose(); _appIcon = null; }
            };

            AcceptButton = _btnNext;
            CancelButton = _btnCancel;
        }

        private void BuildAllPages()
        {
            _pageSmart = BuildSmartSetupPage();
            _pageApply = BuildAutoApplyPage();
            _pageFinish = BuildFinishPage();
            _pageMaintenance = BuildMaintenancePage();
            _pageUninstall = BuildUninstallPage();

            Panel[] pages = new Panel[]
            {
                _pageSmart, _pageApply, _pageFinish, _pageMaintenance, _pageUninstall
            };
            for (int i = 0; i < pages.Length; i++)
            {
                pages[i].Dock = DockStyle.Fill;
                pages[i].BackColor = Color.White;
                pages[i].Visible = false;
                _contentHost.Controls.Add(pages[i]);
            }
        }

        private Panel BuildSmartSetupPage()
        {
            Panel p = new Panel();

            _lblS1Heading = MakeLabel("", 30, 16, 542, 30, TextPrimary);
            _lblS1Heading.Font = new Font("Malgun Gothic", 14.5f, FontStyle.Bold, GraphicsUnit.Point);
            p.Controls.Add(_lblS1Heading);

            _lblS1Sub = MakeLabel("", 30, 48, 542, 20, TextMuted);
            _lblS1Sub.Font = new Font("Malgun Gothic", 8.9f, FontStyle.Regular, GraphicsUnit.Point);
            p.Controls.Add(_lblS1Sub);

            // 1. Color-coded Scenario Status Banner
            _pnlStatusBanner = MakeCard(30, 76, 542, 74, InfoBg, InfoBorder);
            _lblBannerTitle = MakeLabel("", 16, 10, 510, 22, AccentBlue);
            _lblBannerTitle.Font = new Font("Malgun Gothic", 9.7f, FontStyle.Bold, GraphicsUnit.Point);
            _lblBannerBody = MakeLabel("", 16, 33, 510, 34, TextPrimary);
            _lblBannerBody.Font = new Font("Malgun Gothic", 8.6f, FontStyle.Regular, GraphicsUnit.Point);
            _pnlStatusBanner.Controls.Add(_lblBannerTitle);
            _pnlStatusBanner.Controls.Add(_lblBannerBody);
            p.Controls.Add(_pnlStatusBanner);

            // 2. Inline Target Browser Card
            _pnlBrowserCard = MakeCard(30, 160, 542, 96, CardNeutralBg, BorderGray);
            _lblBrowserTitle = MakeLabel("", 16, 9, 510, 20, TextPrimary);
            _lblBrowserTitle.Font = new Font("Malgun Gothic", 9.2f, FontStyle.Bold, GraphicsUnit.Point);
            _pnlBrowserCard.Controls.Add(_lblBrowserTitle);

            _cbBrowsers = new ComboBox();
            _cbBrowsers.DropDownStyle = ComboBoxStyle.DropDownList;
            _cbBrowsers.Font = new Font("Malgun Gothic", 9.1f, FontStyle.Regular, GraphicsUnit.Point);
            _cbBrowsers.Bounds = new Rectangle(16, 33, 396, 26);
            _cbBrowsers.SelectedIndexChanged += OnBrowserSelectionChanged;
            _pnlBrowserCard.Controls.Add(_cbBrowsers);

            _btnBrowse = MakeButton("", 422, 31, 104, 30, false);
            _btnBrowse.Font = new Font("Malgun Gothic", 8.8f, FontStyle.Regular, GraphicsUnit.Point);
            _btnBrowse.Click += OnBrowseBrowserClick;
            _pnlBrowserCard.Controls.Add(_btnBrowse);

            _lblBrowserTip = MakeLabel("", 16, 65, 376, 24, TextMuted);
            _lblBrowserTip.Font = new Font("Malgun Gothic", 8.2f, FontStyle.Regular, GraphicsUnit.Point);
            _lblBrowserTip.TextAlign = ContentAlignment.MiddleLeft;
            _pnlBrowserCard.Controls.Add(_lblBrowserTip);

            _btnTipDefaultApps = MakeButton("", 398, 63, 128, 25, false);
            _btnTipDefaultApps.Font = new Font("Malgun Gothic", 8.0f, FontStyle.Regular, GraphicsUnit.Point);
            _btnTipDefaultApps.Click += OnOpenDefaultAppsClick;
            _btnTipDefaultApps.Visible = false;
            _pnlBrowserCard.Controls.Add(_btnTipDefaultApps);

            p.Controls.Add(_pnlBrowserCard);

            // 3. Dynamic Scenario Auto-Action Card
            _pnlActionCard = MakeCard(30, 266, 542, 146, Color.White, BorderGray);
            _lblActionTitle = MakeLabel("", 16, 10, 510, 22, TextPrimary);
            _lblActionTitle.Font = new Font("Malgun Gothic", 9.4f, FontStyle.Bold, GraphicsUnit.Point);
            _pnlActionCard.Controls.Add(_lblActionTitle);

            _lblActionBody = MakeLabel("", 16, 34, 510, 62, TextMuted);
            _lblActionBody.Font = new Font("Malgun Gothic", 8.7f, FontStyle.Regular, GraphicsUnit.Point);
            _pnlActionCard.Controls.Add(_lblActionBody);

            // Conflict consent checkbox (only in ConflictReplaceOneClick)
            _chkReplaceConflict = new CheckBox();
            _chkReplaceConflict.Bounds = new Rectangle(16, 86, 510, 26);
            _chkReplaceConflict.UseMnemonic = false;
            _chkReplaceConflict.Font = new Font("Malgun Gothic", 9.0f, FontStyle.Bold, GraphicsUnit.Point);
            _chkReplaceConflict.ForeColor = TextPrimary;
            _chkReplaceConflict.CheckedChanged += delegate { UpdateSmartActionVisuals(); };
            _chkReplaceConflict.Visible = false;
            _pnlActionCard.Controls.Add(_chkReplaceConflict);

            _lblConflictUncheckedNote = MakeLabel("", 36, 113, 490, 24, WarnText);
            _lblConflictUncheckedNote.Font = new Font("Malgun Gothic", 8.1f, FontStyle.Regular, GraphicsUnit.Point);
            _lblConflictUncheckedNote.Visible = false;
            _pnlActionCard.Controls.Add(_lblConflictUncheckedNote);

            // EdgeRemovedLockout recovery buttons
            _pnlLockoutBtns = new FlowLayoutPanel();
            _pnlLockoutBtns.Bounds = new Rectangle(14, 98, 514, 38);
            _pnlLockoutBtns.WrapContents = false;
            _pnlLockoutBtns.FlowDirection = FlowDirection.LeftToRight;
            _pnlLockoutBtns.BackColor = Color.Transparent;
            _pnlLockoutBtns.Visible = false;

            _btnLockoutWinget = MakeButton("", 0, 0, 180, 32, true);
            _btnLockoutWinget.Font = new Font("Malgun Gothic", 8.3f, FontStyle.Bold, GraphicsUnit.Point);
            _btnLockoutWinget.Margin = new Padding(0, 0, 6, 0);
            _btnLockoutWinget.Click += OnLockoutWingetClick;

            _btnLockoutDownload = MakeButton("", 0, 0, 116, 32, false);
            _btnLockoutDownload.Font = new Font("Malgun Gothic", 8.2f, FontStyle.Regular, GraphicsUnit.Point);
            _btnLockoutDownload.Margin = new Padding(0, 0, 6, 0);
            _btnLockoutDownload.Click += OnDownloadEdgeClick;

            _btnLockoutRecheck = MakeButton("", 0, 0, 82, 32, false);
            _btnLockoutRecheck.Font = new Font("Malgun Gothic", 8.2f, FontStyle.Regular, GraphicsUnit.Point);
            _btnLockoutRecheck.Margin = new Padding(0, 0, 6, 0);
            _btnLockoutRecheck.Click += OnRecheckClick;

            _btnLockoutBg = MakeButton("", 0, 0, 116, 32, false);
            _btnLockoutBg.Font = new Font("Malgun Gothic", 8.2f, FontStyle.Regular, GraphicsUnit.Point);
            _btnLockoutBg.Margin = new Padding(0, 0, 0, 0);
            _btnLockoutBg.Click += OnOpenBackgroundSettingsClick;

            _pnlLockoutBtns.Controls.Add(_btnLockoutWinget);
            _pnlLockoutBtns.Controls.Add(_btnLockoutDownload);
            _pnlLockoutBtns.Controls.Add(_btnLockoutRecheck);
            _pnlLockoutBtns.Controls.Add(_btnLockoutBg);
            _pnlActionCard.Controls.Add(_pnlLockoutBtns);

            // NoOtherBrowserInstalled recovery buttons
            _pnlNoBrowserBtns = new FlowLayoutPanel();
            _pnlNoBrowserBtns.Bounds = new Rectangle(14, 98, 514, 38);
            _pnlNoBrowserBtns.WrapContents = false;
            _pnlNoBrowserBtns.FlowDirection = FlowDirection.LeftToRight;
            _pnlNoBrowserBtns.BackColor = Color.Transparent;
            _pnlNoBrowserBtns.Visible = false;

            _btnNoBrowserChrome = MakeButton("", 0, 0, 190, 32, true);
            _btnNoBrowserChrome.Font = new Font("Malgun Gothic", 8.4f, FontStyle.Bold, GraphicsUnit.Point);
            _btnNoBrowserChrome.Margin = new Padding(0, 0, 8, 0);
            _btnNoBrowserChrome.Click += OnDownloadChromeClick;

            _btnNoBrowserBrowse = MakeButton("", 0, 0, 114, 32, false);
            _btnNoBrowserBrowse.Font = new Font("Malgun Gothic", 8.4f, FontStyle.Regular, GraphicsUnit.Point);
            _btnNoBrowserBrowse.Margin = new Padding(0, 0, 8, 0);
            _btnNoBrowserBrowse.Click += OnBrowseBrowserClick;

            _btnNoBrowserRecheck = MakeButton("", 0, 0, 92, 32, false);
            _btnNoBrowserRecheck.Font = new Font("Malgun Gothic", 8.4f, FontStyle.Regular, GraphicsUnit.Point);
            _btnNoBrowserRecheck.Margin = new Padding(0, 0, 0, 0);
            _btnNoBrowserRecheck.Click += OnRecheckClick;

            _pnlNoBrowserBtns.Controls.Add(_btnNoBrowserChrome);
            _pnlNoBrowserBtns.Controls.Add(_btnNoBrowserBrowse);
            _pnlNoBrowserBtns.Controls.Add(_btnNoBrowserRecheck);
            _pnlActionCard.Controls.Add(_pnlNoBrowserBtns);

            p.Controls.Add(_pnlActionCard);

            // 4. Collapsible Options toggle & panel
            _btnOptsToggle = new Button();
            _btnOptsToggle.Bounds = new Rectangle(26, 420, 180, 24);
            _btnOptsToggle.FlatStyle = FlatStyle.Flat;
            _btnOptsToggle.FlatAppearance.BorderSize = 0;
            _btnOptsToggle.BackColor = Color.White;
            _btnOptsToggle.ForeColor = TextMuted;
            _btnOptsToggle.TextAlign = ContentAlignment.MiddleLeft;
            _btnOptsToggle.UseMnemonic = false;
            _btnOptsToggle.Font = new Font("Malgun Gothic", 8.5f, FontStyle.Bold, GraphicsUnit.Point);
            _btnOptsToggle.Cursor = Cursors.Hand;
            _btnOptsToggle.Click += delegate
            {
                _optsExpanded = !_optsExpanded;
                _pnlOpts.Visible = _optsExpanded;
                UpdateOptsToggleText();
            };
            p.Controls.Add(_btnOptsToggle);

            _pnlOpts = MakeCard(30, 446, 542, 60, CardNeutralBg, BorderGray);
            _pnlOpts.Visible = false;

            _chkHolo = new CheckBox();
            _chkHolo.Bounds = new Rectangle(14, 6, 514, 24);
            _chkHolo.UseMnemonic = false;
            _chkHolo.Font = new Font("Malgun Gothic", 8.5f, FontStyle.Regular, GraphicsUnit.Point);
            _pnlOpts.Controls.Add(_chkHolo);

            _chkProtocolOnly = new CheckBox();
            _chkProtocolOnly.Bounds = new Rectangle(14, 30, 514, 24);
            _chkProtocolOnly.UseMnemonic = false;
            _chkProtocolOnly.Font = new Font("Malgun Gothic", 8.5f, FontStyle.Regular, GraphicsUnit.Point);
            _chkProtocolOnly.CheckedChanged += delegate { UpdateSmartScenarioUi(); };
            _pnlOpts.Controls.Add(_chkProtocolOnly);

            p.Controls.Add(_pnlOpts);
            return p;
        }

        private Panel BuildAutoApplyPage()
        {
            Panel p = new Panel();

            _lblA2Heading = MakeLabel("", 30, 20, 542, 32, TextPrimary);
            _lblA2Heading.Font = new Font("Malgun Gothic", 14.5f, FontStyle.Bold, GraphicsUnit.Point);
            p.Controls.Add(_lblA2Heading);

            _pbApply = new ProgressBar();
            _pbApply.Bounds = new Rectangle(30, 60, 542, 18);
            _pbApply.Style = ProgressBarStyle.Continuous;
            _pbApply.Maximum = 100;
            p.Controls.Add(_pbApply);

            _txtApplyLog = new TextBox();
            _txtApplyLog.Bounds = new Rectangle(30, 88, 542, 98);
            _txtApplyLog.Multiline = true;
            _txtApplyLog.ReadOnly = true;
            _txtApplyLog.ScrollBars = ScrollBars.Vertical;
            _txtApplyLog.BackColor = Color.FromArgb(248, 249, 251);
            _txtApplyLog.BorderStyle = BorderStyle.FixedSingle;
            _txtApplyLog.Font = new Font("Malgun Gothic", 8.7f, FontStyle.Regular, GraphicsUnit.Point);
            p.Controls.Add(_txtApplyLog);

            // UAC Canceled Retry card
            _pnlUacRetryCard = MakeCard(30, 202, 542, 168, WarnBg, WarnBorder);
            _pnlUacRetryCard.Visible = false;
            _lblUacTitle = MakeLabel("", 18, 16, 506, 26, WarnText);
            _lblUacTitle.Font = new Font("Malgun Gothic", 10.6f, FontStyle.Bold, GraphicsUnit.Point);
            _lblUacBody = MakeLabel("", 18, 46, 506, 62, TextPrimary);
            _lblUacBody.Font = new Font("Malgun Gothic", 9.0f, FontStyle.Regular, GraphicsUnit.Point);
            _btnUacRetry = MakeButton("", 18, 118, 196, 34, true);
            _btnUacRetry.Click += OnUacRetryClick;
            _btnUacManual = MakeButton("", 226, 118, 250, 34, false);
            _btnUacManual.Click += OnShowManualGuideClick;
            _pnlUacRetryCard.Controls.Add(_lblUacTitle);
            _pnlUacRetryCard.Controls.Add(_lblUacBody);
            _pnlUacRetryCard.Controls.Add(_btnUacRetry);
            _pnlUacRetryCard.Controls.Add(_btnUacManual);
            p.Controls.Add(_pnlUacRetryCard);

            // Winget fail card
            _pnlWingetFailCard = MakeCard(30, 202, 542, 168, WarnBg, WarnBorder);
            _pnlWingetFailCard.Visible = false;
            _lblWingetFailTitle = MakeLabel("", 18, 16, 506, 26, WarnText);
            _lblWingetFailTitle.Font = new Font("Malgun Gothic", 10.6f, FontStyle.Bold, GraphicsUnit.Point);
            _lblWingetFailBody = MakeLabel("", 18, 48, 506, 56, TextPrimary);
            _lblWingetFailBody.Font = new Font("Malgun Gothic", 9.0f, FontStyle.Regular, GraphicsUnit.Point);
            _btnWingetDownload = MakeButton("", 18, 116, 174, 34, true);
            _btnWingetDownload.Click += OnDownloadEdgeClick;
            _btnWingetRecheck = MakeButton("", 202, 116, 116, 34, false);
            _btnWingetRecheck.Click += OnWingetRecheckClick;
            _btnWingetBg = MakeButton("", 328, 116, 154, 34, false);
            _btnWingetBg.Click += OnOpenBackgroundSettingsClick;
            _pnlWingetFailCard.Controls.Add(_lblWingetFailTitle);
            _pnlWingetFailCard.Controls.Add(_lblWingetFailBody);
            _pnlWingetFailCard.Controls.Add(_btnWingetDownload);
            _pnlWingetFailCard.Controls.Add(_btnWingetRecheck);
            _pnlWingetFailCard.Controls.Add(_btnWingetBg);
            p.Controls.Add(_pnlWingetFailCard);

            // Manual Default Apps fallback card
            _pnlManualGuideCard = MakeCard(30, 202, 542, 290, WarnBg, WarnBorder);
            _pnlManualGuideCard.Visible = false;

            _lblManualTitle = MakeLabel("", 18, 14, 506, 24, WarnText);
            _lblManualTitle.Font = new Font("Malgun Gothic", 10.3f, FontStyle.Bold, GraphicsUnit.Point);
            _lblManualSub = MakeLabel("", 18, 40, 506, 22, TextPrimary);
            _lblManualSub.Font = new Font("Malgun Gothic", 8.9f, FontStyle.Regular, GraphicsUnit.Point);

            _btnOpenDefaultApps = MakeButton("", 18, 68, 228, 34, true);
            _btnOpenDefaultApps.Click += OnOpenDefaultAppsClick;

            _lblManualStatus = MakeLabel("", 258, 72, 266, 28, WarnText);
            _lblManualStatus.Font = new Font("Malgun Gothic", 8.4f, FontStyle.Bold, GraphicsUnit.Point);
            _lblManualStatus.TextAlign = ContentAlignment.MiddleLeft;

            _lblStep1 = MakeLabel("", 18, 114, 424, 30, TextPrimary);
            _lblStep1.Font = new Font("Malgun Gothic", 8.8f, FontStyle.Regular, GraphicsUnit.Point);

            _btnCopyAppName = MakeButton("", 450, 112, 74, 28, false);
            _btnCopyAppName.Font = new Font("Malgun Gothic", 8.3f, FontStyle.Regular, GraphicsUnit.Point);
            _btnCopyAppName.Click += OnCopyAppNameClick;

            _lblStep2 = MakeLabel("", 18, 148, 506, 28, TextPrimary);
            _lblStep2.Font = new Font("Malgun Gothic", 8.8f, FontStyle.Regular, GraphicsUnit.Point);

            _lblStep3 = MakeLabel("", 18, 178, 506, 28, TextPrimary);
            _lblStep3.Font = new Font("Malgun Gothic", 8.8f, FontStyle.Regular, GraphicsUnit.Point);

            _lblManualHint = MakeLabel("", 18, 212, 506, 22, TextMuted);
            _lblManualHint.Font = new Font("Malgun Gothic", 8.2f, FontStyle.Regular, GraphicsUnit.Point);

            _btnManualIfeo = MakeButton("", 18, 242, 266, 34, false);
            _btnManualIfeo.Font = new Font("Malgun Gothic", 8.6f, FontStyle.Bold, GraphicsUnit.Point);
            _btnManualIfeo.Click += OnUacRetryClick;

            _pnlManualGuideCard.Controls.Add(_lblManualTitle);
            _pnlManualGuideCard.Controls.Add(_lblManualSub);
            _pnlManualGuideCard.Controls.Add(_btnOpenDefaultApps);
            _pnlManualGuideCard.Controls.Add(_lblManualStatus);
            _pnlManualGuideCard.Controls.Add(_lblStep1);
            _pnlManualGuideCard.Controls.Add(_btnCopyAppName);
            _pnlManualGuideCard.Controls.Add(_lblStep2);
            _pnlManualGuideCard.Controls.Add(_lblStep3);
            _pnlManualGuideCard.Controls.Add(_lblManualHint);
            _pnlManualGuideCard.Controls.Add(_btnManualIfeo);
            p.Controls.Add(_pnlManualGuideCard);

            return p;
        }

        private Panel BuildFinishPage()
        {
            Panel p = new Panel();

            _lblF3Heading = MakeLabel("", 30, 22, 542, 34, TextPrimary);
            _lblF3Heading.Font = new Font("Malgun Gothic", 15f, FontStyle.Bold, GraphicsUnit.Point);
            p.Controls.Add(_lblF3Heading);

            _pnlFinishBanner = MakeCard(30, 66, 542, 82, SuccessBg, SuccessBorder);
            _lblFinishBannerTitle = MakeLabel("", 18, 14, 506, 24, SuccessText);
            _lblFinishBannerTitle.Font = new Font("Malgun Gothic", 10.6f, FontStyle.Bold, GraphicsUnit.Point);
            _lblFinishBannerBody = MakeLabel("", 18, 42, 506, 32, TextPrimary);
            _lblFinishBannerBody.Font = new Font("Malgun Gothic", 9.0f, FontStyle.Regular, GraphicsUnit.Point);
            _pnlFinishBanner.Controls.Add(_lblFinishBannerTitle);
            _pnlFinishBanner.Controls.Add(_lblFinishBannerBody);
            p.Controls.Add(_pnlFinishBanner);

            _pnlTestCard = MakeCard(30, 162, 542, 142, CardNeutralBg, BorderGray);
            _lblTestTitle = MakeLabel("", 18, 14, 506, 22, TextPrimary);
            _lblTestTitle.Font = new Font("Malgun Gothic", 9.8f, FontStyle.Bold, GraphicsUnit.Point);
            _btnRunTest = MakeButton("", 18, 44, 246, 40, true);
            _btnRunTest.Click += OnRunTestClick;
            _lblTestExpect = MakeLabel("", 18, 92, 506, 40, TextMuted);
            _lblTestExpect.Font = new Font("Malgun Gothic", 8.7f, FontStyle.Regular, GraphicsUnit.Point);
            _pnlTestCard.Controls.Add(_lblTestTitle);
            _pnlTestCard.Controls.Add(_btnRunTest);
            _pnlTestCard.Controls.Add(_lblTestExpect);
            p.Controls.Add(_pnlTestCard);

            _pnlEdgeTipCard = MakeCard(30, 318, 542, 68, InfoBg, InfoBorder);
            _lblEdgeTipText = MakeLabel("", 18, 18, 360, 34, TextPrimary);
            _lblEdgeTipText.Font = new Font("Malgun Gothic", 8.7f, FontStyle.Regular, GraphicsUnit.Point);
            _lblEdgeTipText.TextAlign = ContentAlignment.MiddleLeft;
            _btnEdgeTipDefaultApps = MakeButton("", 386, 17, 138, 34, false);
            _btnEdgeTipDefaultApps.Font = new Font("Malgun Gothic", 8.4f, FontStyle.Regular, GraphicsUnit.Point);
            _btnEdgeTipDefaultApps.Click += OnOpenDefaultAppsClick;
            _pnlEdgeTipCard.Controls.Add(_lblEdgeTipText);
            _pnlEdgeTipCard.Controls.Add(_btnEdgeTipDefaultApps);
            _pnlEdgeTipCard.Visible = false;
            p.Controls.Add(_pnlEdgeTipCard);

            _pnlRemoveCard = MakeCard(30, 400, 542, 74, Color.White, BorderGray);
            _lblRemoveTitle = MakeLabel("", 18, 12, 506, 22, TextPrimary);
            _lblRemoveTitle.Font = new Font("Malgun Gothic", 9.3f, FontStyle.Bold, GraphicsUnit.Point);
            _lblRemovePath = MakeLabel("", 18, 38, 506, 26, TextMuted);
            _lblRemovePath.Font = new Font("Malgun Gothic", 8.7f, FontStyle.Regular, GraphicsUnit.Point);
            _pnlRemoveCard.Controls.Add(_lblRemoveTitle);
            _pnlRemoveCard.Controls.Add(_lblRemovePath);
            p.Controls.Add(_pnlRemoveCard);

            return p;
        }

        private Panel BuildMaintenancePage()
        {
            Panel p = new Panel();

            _lblMaintHeading = MakeLabel("", 30, 26, 542, 34, SuccessText);
            _lblMaintHeading.Font = new Font("Malgun Gothic", 15f, FontStyle.Bold, GraphicsUnit.Point);
            p.Controls.Add(_lblMaintHeading);

            _pnlMaintStatus = MakeCard(30, 70, 542, 70, SuccessBg, SuccessBorder);
            _lblMaintStatusText = MakeLabel("", 18, 14, 506, 44, TextPrimary);
            _lblMaintStatusText.Font = new Font("Malgun Gothic", 9.2f, FontStyle.Regular, GraphicsUnit.Point);
            _pnlMaintStatus.Controls.Add(_lblMaintStatusText);
            p.Controls.Add(_pnlMaintStatus);

            _btnMaintTest = MakeButton("", 30, 158, 286, 42, true);
            _btnMaintTest.Click += OnRunTestClick;
            p.Controls.Add(_btnMaintTest);

            _btnMaintRepair = MakeButton("", 30, 220, 286, 42, false);
            _btnMaintRepair.Click += delegate
            {
                _diag = RegistryManager.Diagnose();
                _browsers = BrowserResolver.EnumerateInstalledBrowsers();
                _effectiveScenario = _diag.Scenario;
                PopulateBrowserDropdown(false);
                UpdateSmartScenarioUi();
                ShowPage(WizardPage.SmartSetup);
            };
            p.Controls.Add(_btnMaintRepair);

            _lblMaintRepairDesc = MakeLabel("", 30, 268, 542, 28, TextMuted);
            _lblMaintRepairDesc.Font = new Font("Malgun Gothic", 8.7f, FontStyle.Regular, GraphicsUnit.Point);
            p.Controls.Add(_lblMaintRepairDesc);

            _btnMaintRemove = MakeButton("", 30, 314, 286, 42, false);
            _btnMaintRemove.Click += OnRemoveClick;
            p.Controls.Add(_btnMaintRemove);

            _lblMaintRemoveDesc = MakeLabel("", 30, 362, 542, 36, TextMuted);
            _lblMaintRemoveDesc.Font = new Font("Malgun Gothic", 8.7f, FontStyle.Regular, GraphicsUnit.Point);
            p.Controls.Add(_lblMaintRemoveDesc);

            return p;
        }

        private Panel BuildUninstallPage()
        {
            Panel p = new Panel();

            _lblUninstallTitle = MakeLabel("", 30, 28, 542, 34, TextPrimary);
            _lblUninstallTitle.Font = new Font("Malgun Gothic", 15f, FontStyle.Bold, GraphicsUnit.Point);
            p.Controls.Add(_lblUninstallTitle);

            _pbUninstall = new ProgressBar();
            _pbUninstall.Bounds = new Rectangle(30, 74, 542, 20);
            _pbUninstall.Style = ProgressBarStyle.Continuous;
            _pbUninstall.Maximum = 100;
            p.Controls.Add(_pbUninstall);

            _txtUninstallLog = new TextBox();
            _txtUninstallLog.Bounds = new Rectangle(30, 110, 542, 230);
            _txtUninstallLog.Multiline = true;
            _txtUninstallLog.ReadOnly = true;
            _txtUninstallLog.ScrollBars = ScrollBars.Vertical;
            _txtUninstallLog.BackColor = Color.FromArgb(248, 249, 251);
            _txtUninstallLog.BorderStyle = BorderStyle.FixedSingle;
            _txtUninstallLog.Font = new Font("Malgun Gothic", 9f, FontStyle.Regular, GraphicsUnit.Point);
            p.Controls.Add(_txtUninstallLog);

            return p;
        }

        private void PopulateBrowserDropdown(bool initialLoad)
        {
            string prevExe = null;
            bool prevWasAuto = true;
            if (!initialLoad)
            {
                BrowserChoiceItem oldSel = _cbBrowsers.SelectedItem as BrowserChoiceItem;
                if (oldSel != null)
                {
                    prevWasAuto = oldSel.IsAuto;
                    prevExe = oldSel.ExePath;
                }
            }
            else if (string.Equals(_config.Mode, "custom", StringComparison.OrdinalIgnoreCase) &&
                     !string.IsNullOrWhiteSpace(_config.CustomBrowserPath))
            {
                prevWasAuto = false;
                prevExe = BrowserResolver.NormalizePathSafe(_config.CustomBrowserPath);
                _customBrowsedPath = prevExe;
            }

            _suppressBrowserEvent = true;
            _cbBrowsers.Items.Clear();

            BrowserInfo bestFallback = BrowserResolver.SelectBestFallbackBrowser(_browsers);
            string autoLabel;
            string autoFriendly = string.Empty;
            if (_diag.DefaultBrowser != null && !_diag.DefaultBrowser.IsEdge && !_diag.DefaultBrowser.IsSelf &&
                !string.IsNullOrWhiteSpace(_diag.DefaultBrowser.ExePath))
            {
                autoFriendly = !string.IsNullOrWhiteSpace(_diag.DefaultBrowser.DisplayName)
                    ? _diag.DefaultBrowser.DisplayName
                    : BrowserResolver.SafeGetFileNameWithoutExtension(_diag.DefaultBrowser.ExePath);
                autoLabel = Strings.F("s1.auto_item_fallback", autoFriendly);
            }
            else if (bestFallback != null)
            {
                autoFriendly = bestFallback.ToString();
                autoLabel = Strings.F("s1.auto_item", autoFriendly);
            }
            else
            {
                autoLabel = Strings.T("s1.auto_item_plain");
            }

            _cbBrowsers.Items.Add(new BrowserChoiceItem
            {
                IsAuto = true,
                ExePath = (bestFallback != null) ? bestFallback.ExePath : string.Empty,
                FriendlyName = autoFriendly,
                DisplayText = autoLabel
            });

            int selectedIndex = 0;
            bool foundPrev = false;
            for (int i = 0; i < _browsers.Count; i++)
            {
                BrowserInfo b = _browsers[i];
                if (b == null || string.IsNullOrWhiteSpace(b.ExePath))
                {
                    continue;
                }
                int idx = _cbBrowsers.Items.Add(new BrowserChoiceItem
                {
                    IsAuto = false,
                    ExePath = b.ExePath,
                    FriendlyName = b.ToString(),
                    DisplayText = b.ToString()
                });
                if (!prevWasAuto && !string.IsNullOrEmpty(prevExe) &&
                    string.Equals(b.ExePath, prevExe, StringComparison.OrdinalIgnoreCase))
                {
                    selectedIndex = idx;
                    foundPrev = true;
                }
            }

            if (!string.IsNullOrEmpty(_customBrowsedPath) && File.Exists(_customBrowsedPath) &&
                !BrowserResolver.IsBlockedTarget(_customBrowsedPath, null))
            {
                bool alreadyListed = false;
                for (int i = 1; i < _cbBrowsers.Items.Count; i++)
                {
                    BrowserChoiceItem it = _cbBrowsers.Items[i] as BrowserChoiceItem;
                    if (it != null && string.Equals(it.ExePath, _customBrowsedPath, StringComparison.OrdinalIgnoreCase))
                    {
                        alreadyListed = true;
                        break;
                    }
                }
                if (!alreadyListed)
                {
                    int idx = _cbBrowsers.Items.Add(new BrowserChoiceItem
                    {
                        IsAuto = false,
                        ExePath = _customBrowsedPath,
                        FriendlyName = BrowserResolver.SafeGetFileNameWithoutExtension(_customBrowsedPath),
                        DisplayText = BrowserResolver.SafeGetFileNameWithoutExtension(_customBrowsedPath)
                    });
                    if (!prevWasAuto && !foundPrev &&
                        string.Equals(_customBrowsedPath, prevExe, StringComparison.OrdinalIgnoreCase))
                    {
                        selectedIndex = idx;
                    }
                }
            }

            if (_cbBrowsers.Items.Count > 0)
            {
                _cbBrowsers.SelectedIndex = selectedIndex;
            }
            _suppressBrowserEvent = false;
        }

        private void OnBrowserSelectionChanged(object sender, EventArgs e)
        {
            if (_suppressBrowserEvent)
            {
                return;
            }
            UpdateSmartScenarioUi();
            UpdateFooterButtons(_currentPage);
        }

        private void OnLanguageChanged(object sender, EventArgs e)
        {
            if (_suppressLangEvent)
            {
                return;
            }
            Strings.CurrentLanguage = (_cbLang.SelectedIndex == 1) ? "ko" : "en";
            _config.Language = Strings.CurrentLanguage;
            ApplyLanguage();
        }

        private void ApplyLanguage()
        {
            Text = Strings.F("win.title", RegistryManager.Version);
            _lblSubBrand.Text = Strings.F("sidebar.sub", RegistryManager.Version);
            _lblLangTitle.Text = Strings.T("sidebar.lang");
            _stepLabels[0].Text = Strings.T("sidebar.step1");
            _stepLabels[1].Text = Strings.T("sidebar.step2");
            _stepLabels[2].Text = Strings.T("sidebar.step3");
            _lblSidebarNote.Text = Strings.T("sidebar.note");

            _lblS1Heading.Text = Strings.T("s1.heading");
            _lblS1Sub.Text = Strings.T("s1.sub");
            _lblBrowserTitle.Text = Strings.T("s1.browser_title");
            _btnBrowse.Text = Strings.T("btn.browse");
            _btnTipDefaultApps.Text = Strings.T("btn.open_default_apps");

            _btnLockoutWinget.Text = Strings.T("s1.act_lockout.btn_winget");
            _btnLockoutDownload.Text = Strings.T("s1.act_lockout.btn_download");
            _btnLockoutRecheck.Text = Strings.T("btn.recheck");
            _btnLockoutBg.Text = Strings.T("s1.act_lockout.btn_bg");
            _btnNoBrowserChrome.Text = Strings.T("s1.act_nobrowser.btn_chrome");
            _btnNoBrowserBrowse.Text = Strings.T("btn.browse");
            _btnNoBrowserRecheck.Text = Strings.T("btn.recheck");

            UpdateOptsToggleText();
            _chkHolo.Text = Strings.T("s1.opt_holo");
            _chkProtocolOnly.Text = Strings.T("s1.opt_protocol_only");

            PopulateBrowserDropdown(false);
            UpdateSmartScenarioUi();

            // Step 2
            _lblA2Heading.Text = _operationRunning ? Strings.T("a2.heading_running") : Strings.T("a2.heading_action");
            _lblUacTitle.Text = Strings.T("a2.uac_title");
            _lblUacBody.Text = Strings.T("a2.uac_body");
            _btnUacRetry.Text = Strings.T("a2.uac_retry_btn");
            _btnUacManual.Text = Strings.T("a2.uac_manual_btn");
            _lblWingetFailTitle.Text = Strings.T("a2.winget_fail_title");
            _lblWingetFailBody.Text = Strings.T("a2.winget_fail_body");
            _btnWingetDownload.Text = Strings.T("s1.act_lockout.btn_download");
            _btnWingetRecheck.Text = Strings.T("btn.recheck");
            _btnWingetBg.Text = Strings.T("s1.act_lockout.btn_bg");
            _lblManualTitle.Text = Strings.T("a2.manual_title");
            _lblManualSub.Text = Strings.T("a2.manual_sub");
            _btnOpenDefaultApps.Text = Strings.T("a2.open_settings");
            _lblManualStatus.Text = _settingsOpened ? Strings.T("a2.opened_settings") : Strings.T("a2.waiting");
            _lblStep1.Text = Strings.T("a2.step1");
            _btnCopyAppName.Text = _copiedClicked ? Strings.T("btn.copied") : Strings.T("btn.copy");
            _lblStep2.Text = Strings.T("a2.step2");
            _lblStep3.Text = Strings.T("a2.step3");
            _lblManualHint.Text = Strings.T("a2.hint");
            _btnManualIfeo.Text = Strings.T("a2.manual_ifeo_btn");

            // Step 3
            UpdateFinishLabels();

            // Maintenance
            UpdateMaintenanceLabels();

            // Uninstall
            if (_operationRunning && _currentPage == WizardPage.UninstallProgress)
            {
                _lblUninstallTitle.Text = Strings.T("uninst.heading_running");
            }
            else if (_uninstallDone)
            {
                _lblUninstallTitle.Text = Strings.T("uninst.heading_done");
            }
            else if (_uninstallExitCode != 0)
            {
                _lblUninstallTitle.Text = Strings.T("uninst.heading_fail");
            }
            else
            {
                _lblUninstallTitle.Text = Strings.T("uninst.heading_running");
            }

            UpdateFooterButtons(_currentPage);
        }

        private void UpdateOptsToggleText()
        {
            _btnOptsToggle.Text = Strings.T(_optsExpanded ? "s1.opts_hide" : "s1.opts_show");
        }

        private bool HasUsableSelectedBrowser()
        {
            BrowserChoiceItem sel = _cbBrowsers.SelectedItem as BrowserChoiceItem;
            if (sel == null)
            {
                return false;
            }
            if (!sel.IsAuto)
            {
                return !string.IsNullOrEmpty(sel.ExePath) &&
                       File.Exists(sel.ExePath) &&
                       !BrowserResolver.IsBlockedTarget(sel.ExePath, null);
            }
            if (_diag.DefaultBrowser != null && !_diag.DefaultBrowser.IsEdge && !_diag.DefaultBrowser.IsSelf &&
                !string.IsNullOrEmpty(_diag.DefaultBrowser.ExePath) && File.Exists(_diag.DefaultBrowser.ExePath))
            {
                return true;
            }
            BrowserInfo best = BrowserResolver.SelectBestFallbackBrowser(_browsers);
            return (best != null && !string.IsNullOrEmpty(best.ExePath));
        }

        private void UpdateSmartScenarioUi()
        {
            string targetName = GetFriendlyTargetBrowserName();
            string conflictName = !string.IsNullOrEmpty(_qaConflictOverride)
                ? _qaConflictOverride
                : RegistryManager.FormatIfeoConflictDetail(_diag);
            if (string.IsNullOrWhiteSpace(conflictName))
            {
                conflictName = Strings.T("tool.other_redirector");
            }

            // Recompute effective scenario only when user browsed a valid custom .exe while no browsers were detected.
            SetupScenario scn = _effectiveScenario;
            if (scn == SetupScenario.NoOtherBrowserInstalled && !string.IsNullOrEmpty(_customBrowsedPath) && HasUsableSelectedBrowser())
            {
                if (!_diag.EdgeInstalled && _diag.EdgeRemovedLockout)
                {
                    scn = SetupScenario.EdgeRemovedLockout;
                }
                else if (_diag.EdgeInstalled && _diag.IfeoStatus == IfeoState.Conflict)
                {
                    scn = SetupScenario.ConflictReplaceOneClick;
                }
                else if (_diag.EdgeInstalled)
                {
                    scn = SetupScenario.ReadyOneClickIfeo;
                }
                else
                {
                    scn = SetupScenario.DirectProtocolReady;
                }
            }

            bool edgeIsDefault = (_diag.DefaultBrowser != null && _diag.DefaultBrowser.IsEdge);
            if (edgeIsDefault && HasUsableSelectedBrowser())
            {
                _lblBrowserTip.Bounds = new Rectangle(16, 65, 376, 24);
                _lblBrowserTip.Text = Strings.F("s1.edge_default_tip", targetName);
                _lblBrowserTip.ForeColor = AccentBlue;
                _btnTipDefaultApps.Visible = true;
            }
            else
            {
                _lblBrowserTip.Bounds = new Rectangle(16, 65, 510, 24);
                _lblBrowserTip.Text = Strings.T("s1.normal_tip");
                _lblBrowserTip.ForeColor = TextMuted;
                _btnTipDefaultApps.Visible = false;
            }

            _chkProtocolOnly.Visible = _diag.EdgeInstalled;

            string inactivePrefix = (_diag.IsInstalled && !_diag.ProtocolRedirectActive)
                ? Strings.T("scn.installed_inactive.prefix")
                : string.Empty;

            if (scn == SetupScenario.AlreadyActive)
            {
                SetCardColors(_pnlStatusBanner, SuccessBg, SuccessBorder);
                _lblBannerTitle.ForeColor = SuccessText;
                _lblBannerTitle.Text = Strings.T("scn.active.title");
                _lblBannerBody.Text = Strings.F("scn.active.body", targetName, GetActiveMethodLabel());
            }
            else if (scn == SetupScenario.ConflictReplaceOneClick)
            {
                SetCardColors(_pnlStatusBanner, WarnBg, WarnBorder);
                _lblBannerTitle.ForeColor = WarnText;
                _lblBannerTitle.Text = inactivePrefix + Strings.F("scn.conflict.title", conflictName);
                _lblBannerBody.Text = Strings.T("scn.conflict.body");
            }
            else if (scn == SetupScenario.EdgeRemovedLockout)
            {
                SetCardColors(_pnlStatusBanner, WarnBg, WarnBorder);
                _lblBannerTitle.ForeColor = WarnText;
                _lblBannerTitle.Text = inactivePrefix + Strings.T("scn.lockout.title");
                _lblBannerBody.Text = Strings.T("scn.lockout.body");
            }
            else if (scn == SetupScenario.NoOtherBrowserInstalled)
            {
                SetCardColors(_pnlStatusBanner, WarnBg, WarnBorder);
                _lblBannerTitle.ForeColor = WarnText;
                _lblBannerTitle.Text = inactivePrefix + Strings.T("scn.nobrowser.title");
                _lblBannerBody.Text = Strings.T("scn.nobrowser.body");
            }
            else if (scn == SetupScenario.DirectProtocolReady || (_chkProtocolOnly.Checked && _diag.EdgeInstalled))
            {
                SetCardColors(_pnlStatusBanner, InfoBg, InfoBorder);
                _lblBannerTitle.ForeColor = AccentBlue;
                _lblBannerTitle.Text = inactivePrefix + Strings.T("scn.direct.title");
                _lblBannerBody.Text = Strings.T("scn.direct.body");
            }
            else
            {
                SetCardColors(_pnlStatusBanner, InfoBg, InfoBorder);
                _lblBannerTitle.ForeColor = AccentBlue;
                _lblBannerTitle.Text = inactivePrefix + Strings.T("scn.ready_ifeo.title");
                _lblBannerBody.Text = Strings.T("scn.ready_ifeo.body");
            }

            _chkReplaceConflict.Visible = false;
            _lblConflictUncheckedNote.Visible = false;
            _pnlLockoutBtns.Visible = false;
            _pnlNoBrowserBtns.Visible = false;

            if (scn == SetupScenario.ConflictReplaceOneClick && !_chkProtocolOnly.Checked)
            {
                _lblActionTitle.Text = Strings.T("s1.act_conflict.title");
                _lblActionBody.Bounds = new Rectangle(16, 34, 510, 48);
                _lblActionBody.Text = Strings.F("s1.act_conflict.body", conflictName);
                _chkReplaceConflict.Text = Strings.F("s1.act_conflict.chk", conflictName);
                _chkReplaceConflict.Visible = true;
                _lblConflictUncheckedNote.Text = Strings.T("s1.act_conflict.unchecked_note");
                _lblConflictUncheckedNote.Visible = !_chkReplaceConflict.Checked;
            }
            else if (scn == SetupScenario.EdgeRemovedLockout)
            {
                _lblActionTitle.Text = Strings.T("s1.act_lockout.title");
                _lblActionBody.Bounds = new Rectangle(16, 34, 510, 58);
                _lblActionBody.Text = Strings.F("s1.act_lockout.body", targetName);
                _btnLockoutWinget.Visible = !string.IsNullOrEmpty(_wingetPath);
                _pnlLockoutBtns.Visible = true;
            }
            else if (scn == SetupScenario.NoOtherBrowserInstalled)
            {
                _lblActionTitle.Text = Strings.T("s1.act_nobrowser.title");
                _lblActionBody.Bounds = new Rectangle(16, 34, 510, 58);
                _lblActionBody.Text = Strings.T("s1.act_nobrowser.body");
                _pnlNoBrowserBtns.Visible = true;
            }
            else if (scn == SetupScenario.DirectProtocolReady || (_chkProtocolOnly.Checked && _diag.EdgeInstalled))
            {
                _lblActionTitle.Text = Strings.T("s1.act_direct.title");
                _lblActionBody.Bounds = new Rectangle(16, 36, 510, 96);
                _lblActionBody.Text = Strings.F("s1.act_direct.body", targetName);
            }
            else
            {
                _lblActionTitle.Text = Strings.T("s1.act_ready.title");
                _lblActionBody.Bounds = new Rectangle(16, 36, 510, 96);
                _lblActionBody.Text = Strings.F("s1.act_ready.body", targetName);
            }
        }

        private void UpdateSmartActionVisuals()
        {
            _lblConflictUncheckedNote.Visible = _chkReplaceConflict.Visible && !_chkReplaceConflict.Checked;
        }

        private void UpdateFinishLabels()
        {
            string target = GetFriendlyTargetBrowserName();
            if (_diag.ProtocolRedirectActive)
            {
                _lblF3Heading.Text = Strings.T("f3.heading_ok");
                SetCardColors(_pnlFinishBanner, SuccessBg, SuccessBorder);
                _lblFinishBannerTitle.ForeColor = SuccessText;
                _lblFinishBannerTitle.Text = Strings.F("f3.status_ok_title", GetActiveMethodLabel());
                _lblFinishBannerBody.Text = Strings.F("f3.status_ok_body", target);
            }
            else
            {
                _lblF3Heading.Text = Strings.T("f3.heading_pending");
                SetCardColors(_pnlFinishBanner, WarnBg, WarnBorder);
                _lblFinishBannerTitle.ForeColor = WarnText;
                _lblFinishBannerTitle.Text = Strings.T("f3.status_pending_title");
                _lblFinishBannerBody.Text = Strings.T("f3.status_pending_body");
            }

            _lblTestTitle.Text = Strings.T("f3.test_title");
            _btnRunTest.Text = Strings.T("f3.test_btn");
            _lblTestExpect.Text = Strings.F("f3.test_expect", target);

            bool showEdgeTip = (_diag.DefaultBrowser != null && _diag.DefaultBrowser.IsEdge);
            _pnlEdgeTipCard.Visible = showEdgeTip;
            _lblEdgeTipText.Text = Strings.T("f3.edge_tip_text");
            _btnEdgeTipDefaultApps.Text = Strings.T("btn.open_default_apps");

            _pnlRemoveCard.Top = showEdgeTip ? 400 : 318;
            _lblRemoveTitle.Text = Strings.T("f3.remove_title");
            _lblRemovePath.Text = Strings.T("f3.remove_path");
        }

        private void UpdateMaintenanceLabels()
        {
            string target = GetFriendlyTargetBrowserName();
            if (_forceUninstallMode)
            {
                _lblMaintHeading.ForeColor = TextPrimary;
                _lblMaintHeading.Text = Strings.T("maint.heading_uninstall");
                SetCardColors(_pnlMaintStatus, WarnBg, WarnBorder);
            }
            else
            {
                _lblMaintHeading.ForeColor = SuccessText;
                _lblMaintHeading.Text = Strings.T("maint.heading_active");
                SetCardColors(_pnlMaintStatus, SuccessBg, SuccessBorder);
            }

            _lblMaintStatusText.Text = Strings.F("maint.status_line", target, GetActiveMethodLabel());
            _btnMaintTest.Visible = !_forceUninstallMode;
            _btnMaintTest.Text = Strings.T("maint.test_btn");
            _btnMaintRepair.Text = Strings.T("maint.repair_btn");
            _lblMaintRepairDesc.Text = Strings.T("maint.repair_desc");
            _btnMaintRemove.Text = Strings.T("maint.remove_btn");
            _lblMaintRemoveDesc.Text = Strings.T("maint.remove_desc");
        }

        private void ShowPage(WizardPage page)
        {
            _currentPage = page;
            _pollTimer.Stop();

            _pageSmart.Visible = (page == WizardPage.SmartSetup);
            _pageApply.Visible = (page == WizardPage.AutoApply);
            _pageFinish.Visible = (page == WizardPage.Finish);
            _pageMaintenance.Visible = (page == WizardPage.Maintenance);
            _pageUninstall.Visible = (page == WizardPage.UninstallProgress);

            int activeIdx = (int)page;
            for (int i = 0; i < _stepLabels.Length; i++)
            {
                if (activeIdx >= 0 && activeIdx < _stepLabels.Length)
                {
                    if (i == activeIdx)
                    {
                        _stepLabels[i].Font = _stepFontActive;
                        _stepLabels[i].ForeColor = AccentBlue;
                    }
                    else if (i < activeIdx)
                    {
                        _stepLabels[i].Font = _stepFontDone;
                        _stepLabels[i].ForeColor = Color.FromArgb(46, 125, 72);
                    }
                    else
                    {
                        _stepLabels[i].Font = _stepFontPending;
                        _stepLabels[i].ForeColor = TextMuted;
                    }
                }
                else
                {
                    _stepLabels[i].Font = _stepFontPending;
                    _stepLabels[i].ForeColor = TextMuted;
                }
            }

            if (page == WizardPage.SmartSetup)
            {
                UpdateSmartScenarioUi();
            }
            else if (page == WizardPage.Finish)
            {
                _diag = RegistryManager.Diagnose();
                UpdateFinishLabels();
            }
            else if (page == WizardPage.Maintenance)
            {
                _diag = RegistryManager.Diagnose();
                UpdateMaintenanceLabels();
            }

            UpdateFooterButtons(page);
        }

        private void UpdateFooterButtons(WizardPage page)
        {
            _btnBack.Text = Strings.T("btn.back");
            _btnFooterUninstall.Text = Strings.T("btn.uninstall");
            _btnFooterUninstall.Visible = false;

            if (page == WizardPage.SmartSetup)
            {
                _btnFooterUninstall.Visible = _diag.IsInstalled && !_diag.ProtocolRedirectActive;
                _btnFooterUninstall.Enabled = !_operationRunning;
                _btnBack.Visible = false;
                _btnNext.Visible = true;
                _btnNext.Text = Strings.T("btn.oneclick");
                bool canRun = HasUsableSelectedBrowser() && _effectiveScenario != SetupScenario.EdgeRemovedLockout;
                _btnNext.Enabled = !_operationRunning && canRun;
                _btnCancel.Visible = true;
                _btnCancel.Enabled = !_operationRunning;
                _btnCancel.Text = Strings.T("btn.cancel");
            }
            else if (page == WizardPage.AutoApply)
            {
                _btnBack.Visible = true;
                _btnBack.Enabled = !_operationRunning;
                _btnNext.Visible = true;
                _btnNext.Enabled = !_operationRunning;
                _btnNext.Text = Strings.T("btn.next");
                _btnCancel.Visible = true;
                _btnCancel.Enabled = !_operationRunning;
                _btnCancel.Text = Strings.T("btn.cancel");
            }
            else if (page == WizardPage.Finish)
            {
                _btnBack.Visible = true;
                _btnBack.Enabled = true;
                _btnNext.Visible = true;
                _btnNext.Enabled = true;
                _btnNext.Text = Strings.T("btn.finish");
                _btnCancel.Visible = false;
            }
            else if (page == WizardPage.Maintenance)
            {
                _btnBack.Visible = false;
                _btnNext.Visible = false;
                _btnCancel.Visible = true;
                _btnCancel.Enabled = true;
                _btnCancel.Text = Strings.T("btn.close");
            }
            else if (page == WizardPage.UninstallProgress)
            {
                _btnBack.Visible = false;
                _btnNext.Visible = _uninstallDone;
                _btnNext.Enabled = _uninstallDone;
                _btnNext.Text = Strings.T("btn.finish");
                _btnCancel.Visible = !_uninstallDone;
                _btnCancel.Enabled = !_operationRunning;
                _btnCancel.Text = Strings.T("btn.close");
            }
        }

        private void OnBackClick(object sender, EventArgs e)
        {
            if (_currentPage == WizardPage.AutoApply || _currentPage == WizardPage.Finish)
            {
                _diag = RegistryManager.Diagnose();
                _browsers = BrowserResolver.EnumerateInstalledBrowsers();
                _effectiveScenario = _diag.Scenario;
                PopulateBrowserDropdown(false);
                ShowPage(WizardPage.SmartSetup);
            }
        }

        private void OnNextClick(object sender, EventArgs e)
        {
            if (_currentPage == WizardPage.SmartSetup)
            {
                if (!ValidateAndCaptureBrowserConfig())
                {
                    return;
                }
                _lastApplyReplaceChecked = _chkReplaceConflict.Checked;
                _lastApplyProtocolOnly = _chkProtocolOnly.Checked;
                ShowPage(WizardPage.AutoApply);
                ExecuteOneClickSetup();
            }
            else if (_currentPage == WizardPage.AutoApply)
            {
                ShowPage(WizardPage.Finish);
            }
            else if (_currentPage == WizardPage.Finish || _currentPage == WizardPage.UninstallProgress)
            {
                Close();
            }
        }

        private bool ValidateAndCaptureBrowserConfig()
        {
            BrowserChoiceItem sel = _cbBrowsers.SelectedItem as BrowserChoiceItem;
            if (sel == null)
            {
                ShowLocalizedDialog(Strings.T("w2.need_browser_msg"), Strings.T("w2.need_browser_title"), false, SystemIcons.Information);
                return false;
            }

            if (!sel.IsAuto)
            {
                if (string.IsNullOrEmpty(sel.ExePath) || !File.Exists(sel.ExePath))
                {
                    ShowLocalizedDialog(Strings.T("w2.need_browser_msg"), Strings.T("w2.need_browser_title"), false, SystemIcons.Information);
                    return false;
                }
                if (BrowserResolver.IsBlockedTarget(sel.ExePath, null))
                {
                    ShowLocalizedDialog(Strings.T("w2.blocked_msg"), Strings.T("w2.blocked_title"), false, SystemIcons.Warning);
                    return false;
                }
            }

            _config = SetupEngine.BuildSmartConfig(_diag, sel.ExePath, sel.IsAuto, _chkHolo.Checked, Strings.CurrentLanguage);
            return true;
        }

        private void ExecuteOneClickSetup()
        {
            _operationRunning = true;
            _lblA2Heading.Text = Strings.T("a2.heading_running");
            _pbApply.Value = 15;
            _txtApplyLog.Clear();
            HideApplyCards();
            UpdateFooterButtons(WizardPage.AutoApply);

            ConfigStore snapshot = new ConfigStore();
            snapshot.Mode = _config.Mode;
            snapshot.CustomBrowserPath = _config.CustomBrowserPath;
            snapshot.FallbackBrowserPath = _config.FallbackBrowserPath;
            snapshot.HandleHolographic = _config.HandleHolographic;
            snapshot.Language = Strings.CurrentLanguage;

            bool replaceConflict = _lastApplyReplaceChecked;
            bool protocolOnly = _lastApplyProtocolOnly;
            string selfExe = Process.GetCurrentProcess().MainModule.FileName;
            string lang = Strings.CurrentLanguage;

            System.Threading.Thread worker = new System.Threading.Thread(delegate()
            {
                DiagnosticInfo resultDiag = null;
                Exception error = null;
                bool triedIfeo = false;
                bool uacCanceled = false;
                int ifeoExitCode = 0;

                try
                {
                    SafeInvoke(delegate { AppendLog(_txtApplyLog, Strings.T("a2.log_start")); });
                    resultDiag = SetupEngine.Install(snapshot, false, delegate(string msg)
                    {
                        SafeInvoke(delegate { AppendLog(_txtApplyLog, msg); });
                    });

                    SafeInvoke(delegate { _pbApply.Value = 55; });

                    bool shouldTryIfeo =
                        resultDiag.EdgeInstalled &&
                        !protocolOnly &&
                        !resultDiag.ProtocolRedirectActive &&
                        (resultDiag.IfeoStatus != IfeoState.Conflict || replaceConflict);

                    if (shouldTryIfeo)
                    {
                        triedIfeo = true;
                        bool doReplace = (resultDiag.IfeoStatus == IfeoState.Conflict) && replaceConflict;
                        SafeInvoke(delegate
                        {
                            AppendLog(_txtApplyLog, Strings.T(doReplace ? "a2.log_ifeo_replace_prompt" : "a2.log_ifeo_prompt"));
                        });
                        SetupEngine.RunElevatedIfeoApply(selfExe, doReplace, lang, out ifeoExitCode, out uacCanceled);
                        if (!uacCanceled && ifeoExitCode == 0)
                        {
                            resultDiag = RegistryManager.Diagnose();
                        }
                    }
                }
                catch (Exception ex)
                {
                    error = ex;
                }

                SafeInvoke(delegate
                {
                    _operationRunning = false;

                    if (error != null)
                    {
                        string friendlyErr = FormatExceptionForUser(error);
                        _pbApply.Value = 0;
                        _lblA2Heading.Text = Strings.T("a2.heading_action");
                        AppendLog(_txtApplyLog, Strings.F("w4.install_err_log", friendlyErr));
                        ShowLocalizedDialog(Strings.F("w4.install_err_msg", friendlyErr), Strings.T("w4.install_err_title"), false, SystemIcons.Warning);
                        UpdateFooterButtons(WizardPage.AutoApply);
                        return;
                    }

                    _diag = resultDiag;
                    _effectiveScenario = _diag.Scenario;
                    _pbApply.Value = 100;

                    if (_diag.ProtocolRedirectActive)
                    {
                        if (triedIfeo && ifeoExitCode == 0)
                        {
                            AppendLog(_txtApplyLog, Strings.T("a2.log_ifeo_ok"));
                        }
                        ShowPage(WizardPage.Finish);
                        return;
                    }

                    _lblA2Heading.Text = Strings.T("a2.heading_action");
                    UpdateFooterButtons(WizardPage.AutoApply);

                    if (triedIfeo && uacCanceled)
                    {
                        AppendLog(_txtApplyLog, Strings.T("a2.log_ifeo_canceled"));
                        _pnlUacRetryCard.Visible = true;
                    }
                    else if (triedIfeo && ifeoExitCode == 6)
                    {
                        AppendLog(_txtApplyLog, Strings.T("a2.log_ifeo_conflict"));
                        ShowManualGuideCard();
                    }
                    else if (triedIfeo && ifeoExitCode != 0)
                    {
                        AppendLog(_txtApplyLog, Strings.F("a2.log_ifeo_fail", ifeoExitCode));
                        _pnlUacRetryCard.Visible = true;
                    }
                    else
                    {
                        ShowManualGuideCard();
                    }
                });
            });
            worker.IsBackground = true;
            worker.Start();
        }

        private void ExecuteEdgeReinstallThenSetup()
        {
            if (!ValidateAndCaptureBrowserConfig())
            {
                return;
            }
            _lastApplyReplaceChecked = true;
            _lastApplyProtocolOnly = false;
            ShowPage(WizardPage.AutoApply);

            _operationRunning = true;
            _lblA2Heading.Text = Strings.T("a2.heading_running");
            _pbApply.Value = 15;
            _txtApplyLog.Clear();
            HideApplyCards();
            UpdateFooterButtons(WizardPage.AutoApply);

            string wingetExe = _wingetPath;
            System.Threading.Thread worker = new System.Threading.Thread(delegate()
            {
                int exitCode = -1;
                bool missing = string.IsNullOrEmpty(wingetExe) || !File.Exists(wingetExe);

                if (!missing)
                {
                    SafeInvoke(delegate { AppendLog(_txtApplyLog, Strings.T("a2.log_winget_start")); });
                    try
                    {
                        ProcessStartInfo psi = new ProcessStartInfo();
                        psi.FileName = wingetExe;
                        psi.Arguments = "install --id Microsoft.Edge --exact --source winget --accept-package-agreements --accept-source-agreements";
                        psi.UseShellExecute = false;
                        psi.CreateNoWindow = false;
                        using (Process proc = Process.Start(psi))
                        {
                            if (proc != null)
                            {
                                proc.WaitForExit();
                                exitCode = proc.ExitCode;
                            }
                        }
                    }
                    catch
                    {
                        exitCode = -1;
                    }
                }

                DiagnosticInfo fresh = RegistryManager.Diagnose();
                SafeInvoke(delegate
                {
                    _diag = fresh;
                    _effectiveScenario = fresh.Scenario;
                    if (missing)
                    {
                        _operationRunning = false;
                        _pbApply.Value = 0;
                        _lblA2Heading.Text = Strings.T("a2.heading_action");
                        AppendLog(_txtApplyLog, Strings.T("a2.log_winget_missing"));
                        _pnlWingetFailCard.Visible = true;
                        UpdateFooterButtons(WizardPage.AutoApply);
                        return;
                    }

                    if (fresh.EdgeInstalled)
                    {
                        AppendLog(_txtApplyLog, Strings.T("a2.log_winget_ok"));
                        _pbApply.Value = 45;
                        ExecuteOneClickSetup();
                        return;
                    }

                    _operationRunning = false;
                    _pbApply.Value = 0;
                    _lblA2Heading.Text = Strings.T("a2.heading_action");
                    AppendLog(_txtApplyLog, Strings.F("a2.log_winget_fail", exitCode));
                    _pnlWingetFailCard.Visible = true;
                    UpdateFooterButtons(WizardPage.AutoApply);
                });
            });
            worker.IsBackground = true;
            worker.Start();
        }

        private void OnUacRetryClick(object sender, EventArgs e)
        {
            _lastApplyProtocolOnly = false;
            _lastApplyReplaceChecked = true;
            ExecuteOneClickSetup();
        }

        private void OnShowManualGuideClick(object sender, EventArgs e)
        {
            HideApplyCards();
            ShowManualGuideCard();
        }

        private void ShowManualGuideCard()
        {
            _pnlManualGuideCard.Visible = true;
            _btnManualIfeo.Visible = _diag.EdgeInstalled;
            _lblManualStatus.Text = _settingsOpened ? Strings.T("a2.opened_settings") : Strings.T("a2.waiting");
            _pollTimer.Start();
        }

        private void HideApplyCards()
        {
            _pnlUacRetryCard.Visible = false;
            _pnlWingetFailCard.Visible = false;
            _pnlManualGuideCard.Visible = false;
        }

        private void OnPollAssociation(object sender, EventArgs e)
        {
            DiagnosticInfo fresh = RegistryManager.Diagnose();
            if (fresh.ProtocolRedirectActive)
            {
                _diag = fresh;
                _effectiveScenario = fresh.Scenario;
                _pollTimer.Stop();
                AppendLog(_txtApplyLog, Strings.T("a2.auto_detected"));
                ShowPage(WizardPage.Finish);
            }
        }

        private void OnLockoutWingetClick(object sender, EventArgs e)
        {
            ExecuteEdgeReinstallThenSetup();
        }

        private void OnWingetRecheckClick(object sender, EventArgs e)
        {
            _diag = RegistryManager.Diagnose();
            _effectiveScenario = _diag.Scenario;
            if (_diag.EdgeInstalled)
            {
                ExecuteOneClickSetup();
            }
            else
            {
                ShowLocalizedDialog(Strings.T("scn.lockout.body"), Strings.T("scn.lockout.title"), false, SystemIcons.Information);
            }
        }

        private void OnRecheckClick(object sender, EventArgs e)
        {
            _diag = RegistryManager.Diagnose();
            _browsers = BrowserResolver.EnumerateInstalledBrowsers();
            _wingetPath = SetupEngine.FindWingetExePath();
            _effectiveScenario = _diag.Scenario;
            PopulateBrowserDropdown(false);
            UpdateSmartScenarioUi();
            UpdateFooterButtons(_currentPage);
        }

        private void OnBrowseBrowserClick(object sender, EventArgs e)
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Title = Strings.T("w2.browse_title");
                ofd.Filter = Strings.T("w2.browse_filter");
                ofd.CheckFileExists = true;
                if (ofd.ShowDialog(this) == DialogResult.OK)
                {
                    string chosen = BrowserResolver.NormalizePathSafe(ofd.FileName);
                    if (BrowserResolver.IsBlockedTarget(chosen, null))
                    {
                        ShowLocalizedDialog(Strings.T("w2.blocked_msg"), Strings.T("w2.blocked_title"), false, SystemIcons.Warning);
                        return;
                    }
                    _customBrowsedPath = chosen;
                    _config.Mode = "custom";
                    _config.CustomBrowserPath = chosen;
                    PopulateBrowserDropdown(true);
                    UpdateSmartScenarioUi();
                    UpdateFooterButtons(_currentPage);
                }
            }
        }

        private void OnDownloadEdgeClick(object sender, EventArgs e)
        {
            string err;
            if (!BrowserResolver.LaunchUrl("https://www.microsoft.com/edge", _config, out err))
            {
                ShowLocalizedDialog(Strings.T("s1.edge_open_fail"), Strings.T("uninstall.info_title"), false, SystemIcons.Information);
            }
        }

        private void OnDownloadChromeClick(object sender, EventArgs e)
        {
            string err;
            if (!BrowserResolver.LaunchUrl("https://www.google.com/chrome", _config, out err))
            {
                ShowLocalizedDialog(Strings.T("s1.chrome_open_fail"), Strings.T("uninstall.info_title"), false, SystemIcons.Information);
            }
        }

        private void OnOpenBackgroundSettingsClick(object sender, EventArgs e)
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = "ms-settings:personalization-background";
                psi.UseShellExecute = true;
                using (Process proc = Process.Start(psi))
                {
                }
            }
            catch
            {
                ShowLocalizedDialog(Strings.T("a2.settings_fail"), Strings.T("a2.settings_fail_title"), false, SystemIcons.Information);
            }
        }

        private void OnOpenDefaultAppsClick(object sender, EventArgs e)
        {
            bool opened = false;
            string[] uris = new string[]
            {
                "ms-settings:defaultapps?registeredAppUser=EdgeRedirector",
                "ms-settings:defaultapps"
            };
            for (int i = 0; i < uris.Length; i++)
            {
                try
                {
                    ProcessStartInfo psi = new ProcessStartInfo();
                    psi.FileName = uris[i];
                    psi.UseShellExecute = true;
                    Process.Start(psi);
                    opened = true;
                    break;
                }
                catch
                {
                }
            }

            if (opened)
            {
                _settingsOpened = true;
                _lblManualStatus.Text = Strings.T("a2.opened_settings");
            }
            else
            {
                ShowLocalizedDialog(Strings.T("a2.settings_fail"), Strings.T("a2.settings_fail_title"), false, SystemIcons.Information);
            }
        }

        private void OnCopyAppNameClick(object sender, EventArgs e)
        {
            try
            {
                Clipboard.SetText(RegistryManager.AppName);
                _copiedClicked = true;
                _btnCopyAppName.Text = Strings.T("btn.copied");
            }
            catch
            {
            }
        }

        private void OnRunTestClick(object sender, EventArgs e)
        {
            _diag = RegistryManager.Diagnose();
            if (_currentPage == WizardPage.Finish)
            {
                UpdateFinishLabels();
            }

            if (!_diag.ProtocolRedirectActive)
            {
                if (_diag.EdgeRemovedLockout)
                {
                    ShowLocalizedDialog(Strings.T("w5.test_edge_removed_lockout"), Strings.T("w5.test_fail_title"), false, SystemIcons.Information);
                    return;
                }
                DialogResult goBack = ShowLocalizedDialog(Strings.T("w5.test_not_connected"), Strings.T("w5.test_fail_title"), true, SystemIcons.Information);
                if (goBack == DialogResult.Yes)
                {
                    _effectiveScenario = _diag.Scenario;
                    ShowPage(WizardPage.SmartSetup);
                }
                return;
            }

            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = "microsoft-edge:https://example.com/";
                psi.UseShellExecute = true;
                using (Process proc = Process.Start(psi))
                {
                }
            }
            catch (Exception ex)
            {
                ShowLocalizedDialog(Strings.F("w5.test_fail", FormatExceptionForUser(ex)), Strings.T("w5.test_fail_title"), false, SystemIcons.Information);
            }
        }

        private void OnRemoveClick(object sender, EventArgs e)
        {
            DialogResult confirm = ShowLocalizedDialog(Strings.T("maint.confirm_msg"), Strings.T("maint.confirm_title"), true, SystemIcons.Question);
            if (confirm != DialogResult.Yes)
            {
                return;
            }

            ShowPage(WizardPage.UninstallProgress);
            _operationRunning = true;
            _uninstallDone = false;
            _uninstallExitCode = 0;
            _lblUninstallTitle.Text = Strings.T("uninst.heading_running");
            _pbUninstall.Value = 30;
            _txtUninstallLog.Clear();
            UpdateFooterButtons(WizardPage.UninstallProgress);

            System.Threading.Thread worker = new System.Threading.Thread(delegate()
            {
                int exitCode = 0;
                try
                {
                    exitCode = SetupEngine.Uninstall(false, delegate(string msg)
                    {
                        SafeInvoke(delegate { AppendLog(_txtUninstallLog, msg); });
                    });
                }
                catch (Exception ex)
                {
                    exitCode = 1;
                    SafeInvoke(delegate { AppendLog(_txtUninstallLog, FormatExceptionForUser(ex)); });
                }

                SafeInvoke(delegate
                {
                    _operationRunning = false;
                    _uninstallExitCode = exitCode;
                    _pbUninstall.Value = (exitCode == 0) ? 100 : 0;
                    _uninstallDone = (exitCode == 0);
                    _lblUninstallTitle.Text = Strings.T(_uninstallDone ? "uninst.heading_done" : "uninst.heading_fail");
                    if (!_uninstallDone)
                    {
                        AppendLog(_txtUninstallLog, Strings.F("uninst.fail_log", exitCode));
                    }
                    UpdateFooterButtons(WizardPage.UninstallProgress);
                });
            });
            worker.IsBackground = true;
            worker.Start();
        }

        private string GetFriendlyTargetBrowserName()
        {
            BrowserChoiceItem sel = _cbBrowsers != null ? (_cbBrowsers.SelectedItem as BrowserChoiceItem) : null;
            if (sel != null && !sel.IsAuto && !string.IsNullOrWhiteSpace(sel.FriendlyName))
            {
                return sel.FriendlyName;
            }
            if (_diag.DefaultBrowser != null && !_diag.DefaultBrowser.IsEdge && !_diag.DefaultBrowser.IsSelf &&
                !string.IsNullOrWhiteSpace(_diag.DefaultBrowser.DisplayName))
            {
                return _diag.DefaultBrowser.DisplayName;
            }
            BrowserInfo best = BrowserResolver.SelectBestFallbackBrowser(_browsers);
            if (best != null)
            {
                return best.ToString();
            }
            return Strings.T("browser.default_fallback");
        }

        private string GetActiveMethodLabel()
        {
            if (string.Equals(_diag.ActiveMethod, "ifeo", StringComparison.OrdinalIgnoreCase))
            {
                return Strings.T("method.ifeo");
            }
            if (string.Equals(_diag.ActiveMethod, "protocol", StringComparison.OrdinalIgnoreCase))
            {
                return Strings.T("method.protocol");
            }
            return Strings.T("method.none");
        }

        private string FormatExceptionForUser(Exception ex)
        {
            Win32Exception wex = ex as Win32Exception;
            if (wex == null && ex != null)
            {
                wex = ex.InnerException as Win32Exception;
            }
            if (wex != null)
            {
                if (wex.NativeErrorCode == 1155)
                {
                    return Strings.T(_diag.EdgeInstalled ? "err.no_association_edge_installed" : "err.no_association");
                }
                if (wex.NativeErrorCode == 1223)
                {
                    return Strings.T("err.canceled");
                }
                return Strings.F("err.win32_code", wex.NativeErrorCode);
            }
            if (ex == null)
            {
                return Strings.F("err.win32_code", -1);
            }
            return ex.GetType().Name;
        }

        private DialogResult ShowLocalizedDialog(string message, string title, bool isQuestion, Icon dialogIcon)
        {
            using (Form dlg = CreateLocalizedDialog(message, title, isQuestion, dialogIcon))
            {
                return dlg.ShowDialog(this);
            }
        }

        private Form CreateLocalizedDialog(string message, string title, bool isQuestion, Icon dialogIcon)
        {
            Form dlg = new Form();
            dlg.SuspendLayout();
            dlg.Text = title;
            Font dlgFont = new Font("Malgun Gothic", 9.4f, FontStyle.Regular, GraphicsUnit.Point);
            dlg.Font = dlgFont;
            dlg.BackColor = Color.White;
            dlg.ForeColor = TextPrimary;
            dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
            dlg.MaximizeBox = false;
            dlg.MinimizeBox = false;
            dlg.ShowInTaskbar = false;
            dlg.StartPosition = FormStartPosition.CenterParent;
            if (_appIcon != null)
            {
                dlg.Icon = _appIcon;
            }

            float scale = (DeviceDpi > 0) ? (DeviceDpi / 96.0f) : 1.0f;
            int padX = (int)Math.Round(24 * scale);
            int padY = (int)Math.Round(22 * scale);
            int iconSz = (int)Math.Round(32 * scale);
            int gapX = (int)Math.Round(16 * scale);
            int textWidth = (int)Math.Round(384 * scale);
            int dlgWidth = padX + iconSz + gapX + textWidth + padX;

            PictureBox pbIcon = new PictureBox();
            pbIcon.Bounds = new Rectangle(padX, padY, iconSz, iconSz);
            pbIcon.SizeMode = PictureBoxSizeMode.Zoom;
            if (dialogIcon != null)
            {
                pbIcon.Image = dialogIcon.ToBitmap();
            }
            dlg.Controls.Add(pbIcon);

            Size measured = TextRenderer.MeasureText(
                message ?? string.Empty,
                dlgFont,
                new Size(textWidth, int.MaxValue),
                TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl);
            int maxBodyH = Math.Max((int)Math.Round(160 * scale), Screen.FromControl(this).WorkingArea.Height - (int)Math.Round(200 * scale));
            int textHeight = Math.Min(maxBodyH, Math.Max((int)Math.Round(48 * scale), measured.Height + (int)Math.Round(12 * scale)));

            if (measured.Height > maxBodyH)
            {
                TextBox txtMsg = new TextBox();
                txtMsg.Multiline = true;
                txtMsg.ReadOnly = true;
                txtMsg.BorderStyle = BorderStyle.None;
                txtMsg.BackColor = Color.White;
                txtMsg.ForeColor = TextPrimary;
                txtMsg.ScrollBars = ScrollBars.Vertical;
                txtMsg.Text = (message ?? string.Empty).Replace("\n", Environment.NewLine);
                txtMsg.Bounds = new Rectangle(padX + iconSz + gapX, padY, textWidth, textHeight);
                dlg.Controls.Add(txtMsg);
            }
            else
            {
                Label lblMsg = MakeLabel(message ?? string.Empty, padX + iconSz + gapX, padY, textWidth, textHeight, TextPrimary);
                dlg.Controls.Add(lblMsg);
            }

            int footerH = (int)Math.Round(56 * scale);
            int bodyBottom = Math.Max(padY + iconSz, padY + textHeight) + (int)Math.Round(18 * scale);

            Panel dlgFooter = new Panel();
            dlgFooter.Size = new Size(dlgWidth, footerH);
            dlgFooter.BackColor = Color.FromArgb(248, 249, 251);
            dlgFooter.Dock = DockStyle.Bottom;

            Panel sep = new Panel();
            sep.Dock = DockStyle.Top;
            sep.Height = 1;
            sep.BackColor = BorderGray;
            dlgFooter.Controls.Add(sep);

            FlowLayoutPanel btnBar = new FlowLayoutPanel();
            btnBar.Dock = DockStyle.Right;
            btnBar.FlowDirection = FlowDirection.RightToLeft;
            btnBar.AutoSize = true;
            btnBar.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            btnBar.WrapContents = false;
            btnBar.Padding = new Padding(0, (int)Math.Round(11 * scale), (int)Math.Round(18 * scale), (int)Math.Round(11 * scale));

            int btnW = (int)Math.Round(94 * scale);
            int btnH = (int)Math.Round(32 * scale);
            int btnGap = (int)Math.Round(8 * scale);

            if (isQuestion)
            {
                Button btnNo = MakeButton(Strings.T("btn.no"), 0, 0, btnW, btnH, false);
                btnNo.Margin = new Padding(btnGap, 0, 0, 0);
                btnNo.DialogResult = DialogResult.No;

                Button btnYes = MakeButton(Strings.T("btn.yes"), 0, 0, btnW, btnH, true);
                btnYes.Margin = new Padding(btnGap, 0, 0, 0);
                btnYes.DialogResult = DialogResult.Yes;

                btnBar.Controls.Add(btnNo);
                btnBar.Controls.Add(btnYes);
                dlg.AcceptButton = btnYes;
                dlg.CancelButton = btnNo;
            }
            else
            {
                Button btnOk = MakeButton(Strings.T("btn.ok"), 0, 0, btnW, btnH, true);
                btnOk.Margin = new Padding(btnGap, 0, 0, 0);
                btnOk.DialogResult = DialogResult.OK;
                btnBar.Controls.Add(btnOk);
                dlg.AcceptButton = btnOk;
                dlg.CancelButton = btnOk;
            }

            dlgFooter.Controls.Add(btnBar);
            dlg.Controls.Add(dlgFooter);

            dlg.AutoScaleMode = AutoScaleMode.None;
            dlg.ClientSize = new Size(dlgWidth, bodyBottom + footerH);
            dlg.ResumeLayout(false);
            dlg.PerformLayout();

            dlg.Disposed += delegate
            {
                if (pbIcon.Image != null)
                {
                    pbIcon.Image.Dispose();
                    pbIcon.Image = null;
                }
                dlgFont.Dispose();
            };

            return dlg;
        }

        private void AppendLog(TextBox box, string line)
        {
            if (box == null || box.IsDisposed)
            {
                return;
            }
            if (box.TextLength > 0)
            {
                box.AppendText(Environment.NewLine);
            }
            box.AppendText(line);
        }

        private void SafeInvoke(Action action)
        {
            if (IsDisposed)
            {
                return;
            }
            if (InvokeRequired)
            {
                try
                {
                    BeginInvoke(action);
                }
                catch
                {
                }
            }
            else
            {
                action();
            }
        }

        private Label MakeLabel(string text, int x, int y, int w, int h, Color color)
        {
            Label lbl = new Label();
            lbl.Text = text;
            lbl.Bounds = new Rectangle(x, y, w, h);
            lbl.ForeColor = color;
            lbl.BackColor = Color.Transparent;
            lbl.UseMnemonic = false;
            return lbl;
        }

        private Button MakeButton(string text, int x, int y, int w, int h, bool primary)
        {
            Button btn = new Button();
            btn.Text = text;
            btn.Bounds = new Rectangle(x, y, w, h);
            btn.FlatStyle = FlatStyle.Flat;
            btn.UseMnemonic = false;
            btn.Cursor = Cursors.Hand;
            if (primary)
            {
                btn.BackColor = AccentBlue;
                btn.ForeColor = Color.White;
                btn.FlatAppearance.BorderColor = AccentBlue;
                btn.FlatAppearance.BorderSize = 1;
                btn.Font = new Font("Malgun Gothic", 9.2f, FontStyle.Bold, GraphicsUnit.Point);
            }
            else
            {
                btn.BackColor = Color.White;
                btn.ForeColor = TextPrimary;
                btn.FlatAppearance.BorderColor = Color.FromArgb(196, 202, 212);
                btn.FlatAppearance.BorderSize = 1;
                btn.Font = new Font("Malgun Gothic", 9.1f, FontStyle.Regular, GraphicsUnit.Point);
            }
            return btn;
        }

        private Panel MakeCard(int x, int y, int w, int h, Color bg, Color border)
        {
            Panel panel = new Panel();
            panel.Bounds = new Rectangle(x, y, w, h);
            panel.BackColor = bg;
            panel.Tag = border;
            panel.Paint += delegate(object s, PaintEventArgs e)
            {
                Color b = (panel.Tag is Color) ? (Color)panel.Tag : BorderGray;
                using (Pen pen = new Pen(b, 1))
                {
                    e.Graphics.DrawRectangle(pen, 0, 0, panel.Width - 1, panel.Height - 1);
                }
            };
            return panel;
        }

        private void SetCardColors(Panel panel, Color bg, Color border)
        {
            panel.BackColor = bg;
            panel.Tag = border;
            panel.Invalidate();
        }

        // ==================== QA Inspection Hooks ====================
        public Panel QaFooter { get { return _footer; } }
        public FlowLayoutPanel QaFooterButtons { get { return _footerButtons; } }

        public void QaSetLanguage(string lang)
        {
            _suppressLangEvent = true;
            Strings.CurrentLanguage = lang;
            _cbLang.SelectedIndex = string.Equals(lang, "ko", StringComparison.OrdinalIgnoreCase) ? 1 : 0;
            _suppressLangEvent = false;
            ApplyLanguage();
        }

        public Form QaCreateSampleDialog(string msgKey, string titleKey, bool isQuestion)
        {
            return CreateLocalizedDialog(Strings.T(msgKey), Strings.T(titleKey), isQuestion, SystemIcons.Information);
        }

        public void QaSanitizeWelcomeForDocs()
        {
            _qaConflictOverride = string.Empty;
            _diag.IfeoStatus = IfeoState.None;
            _diag.IfeoConflictDetail = string.Empty;
            _diag.IfeoConflictErrorType = string.Empty;
            _diag.EdgeInstalled = true;
            _diag.DefaultBrowser = new BrowserInfo { DisplayName = "Google Chrome", ExePath = @"C:\Program Files\Google\Chrome\Application\chrome.exe", IsEdge = false, IsSelf = false };
            _effectiveScenario = SetupScenario.ReadyOneClickIfeo;
            PopulateBrowserDropdown(false);
            UpdateSmartScenarioUi();
        }

        public void QaShowScreen(string name)
        {
            _operationRunning = false;
            _uninstallDone = false;
            _uninstallExitCode = 0;
            _optsExpanded = false;
            _pnlOpts.Visible = false;
            _qaConflictOverride = string.Empty;

            if (name == "smart_ready")
            {
                _diag.EdgeInstalled = true;
                _diag.IfeoStatus = IfeoState.None;
                _diag.ProtocolRedirectActive = false;
                _effectiveScenario = SetupScenario.ReadyOneClickIfeo;
                _chkProtocolOnly.Checked = false;
                ShowPage(WizardPage.SmartSetup);
            }
            else if (name == "smart_conflict")
            {
                _diag.EdgeInstalled = true;
                _diag.IfeoStatus = IfeoState.Conflict;
                _diag.ProtocolRedirectActive = false;
                _qaConflictOverride = "MSEdgeRedirect";
                _chkReplaceConflict.Checked = true;
                _chkProtocolOnly.Checked = false;
                _effectiveScenario = SetupScenario.ConflictReplaceOneClick;
                ShowPage(WizardPage.SmartSetup);
            }
            else if (name == "smart_lockout")
            {
                _diag.EdgeInstalled = false;
                _diag.EdgeRemovedLockout = true;
                _diag.ProtocolRedirectActive = false;
                _effectiveScenario = SetupScenario.EdgeRemovedLockout;
                ShowPage(WizardPage.SmartSetup);
            }
            else if (name == "smart_nobrowser")
            {
                _diag.EdgeInstalled = true;
                _diag.ProtocolRedirectActive = false;
                _effectiveScenario = SetupScenario.NoOtherBrowserInstalled;
                ShowPage(WizardPage.SmartSetup);
            }
            else if (name == "smart_options")
            {
                _diag.EdgeInstalled = true;
                _diag.IfeoStatus = IfeoState.None;
                _diag.ProtocolRedirectActive = false;
                _effectiveScenario = SetupScenario.ReadyOneClickIfeo;
                _optsExpanded = true;
                _pnlOpts.Visible = true;
                UpdateOptsToggleText();
                ShowPage(WizardPage.SmartSetup);
            }
            else if (name == "apply_uac_retry")
            {
                _pbApply.Value = 100;
                _lblA2Heading.Text = Strings.T("a2.heading_action");
                _txtApplyLog.Text = Strings.T("a2.log_start") + Environment.NewLine + Strings.T("a2.log_ifeo_canceled");
                HideApplyCards();
                _pnlUacRetryCard.Visible = true;
                ShowPage(WizardPage.AutoApply);
            }
            else if (name == "apply_manual")
            {
                _diag.EdgeInstalled = true;
                _pbApply.Value = 100;
                _lblA2Heading.Text = Strings.T("a2.heading_action");
                _txtApplyLog.Text = Strings.T("eng.done_manual");
                HideApplyCards();
                ShowManualGuideCard();
                ShowPage(WizardPage.AutoApply);
            }
            else if (name == "finish")
            {
                _diag.ProtocolRedirectActive = true;
                _diag.ActiveMethod = "ifeo";
                ShowPage(WizardPage.Finish);
                _diag.ProtocolRedirectActive = true;
                _diag.ActiveMethod = "ifeo";
                UpdateFinishLabels();
            }
            else if (name == "maintenance")
            {
                _diag.IsInstalled = true;
                _diag.ProtocolRedirectActive = true;
                _diag.ActiveMethod = "ifeo";
                ShowPage(WizardPage.Maintenance);
                _diag.IsInstalled = true;
                _diag.ProtocolRedirectActive = true;
                _diag.ActiveMethod = "ifeo";
                UpdateMaintenanceLabels();
            }
            else if (name == "uninstall")
            {
                _uninstallDone = true;
                _pbUninstall.Value = 100;
                _lblUninstallTitle.Text = Strings.T("uninst.heading_done");
                _txtUninstallLog.Text = Strings.T("eng.removed_all");
                ShowPage(WizardPage.UninstallProgress);
            }
        }
    }
}
