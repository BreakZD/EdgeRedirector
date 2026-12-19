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
            Welcome = 0,
            BrowserSelect = 1,
            Summary = 2,
            InstallAndVerify = 3,
            Finish = 4,
            Maintenance = 10,
            UninstallProgress = 11
        }

        private readonly Color AccentBlue = Color.FromArgb(0, 103, 192);
        private readonly Color SidebarBg = Color.FromArgb(243, 246, 251);
        private readonly Color BorderGray = Color.FromArgb(222, 226, 234);
        private readonly Color TextPrimary = Color.FromArgb(28, 32, 38);
        private readonly Color TextMuted = Color.FromArgb(92, 100, 112);
        private readonly Color SuccessBg = Color.FromArgb(232, 246, 237);
        private readonly Color SuccessBorder = Color.FromArgb(52, 152, 86);
        private readonly Color InfoBg = Color.FromArgb(255, 248, 225);
        private readonly Color InfoBorder = Color.FromArgb(214, 162, 24);
        private readonly Color WarnText = Color.FromArgb(148, 86, 0);

        private WizardPage _currentPage;
        private readonly bool _forceUninstallMode;
        private DiagnosticInfo _diag;
        private ConfigStore _config;
        private List<BrowserInfo> _browsers;
        private bool _installDone;
        private bool _uninstallDone;
        private bool _operationRunning;
        private bool _suppressLangEvent;
        private bool _settingsOpened;
        private bool _copiedClicked;
        private bool _holoExpanded;
        private bool _ifeoExpanded;
        private int _uninstallExitCode;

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
        private Timer _pollTimer;

        // Page panels
        private Panel _pageWelcome;
        private Panel _pageBrowser;
        private Panel _pageSummary;
        private Panel _pageInstall;
        private Panel _pageFinish;
        private Panel _pageMaintenance;
        private Panel _pageUninstall;

        // Welcome controls
        private Label _lblW1Heading;
        private Label _lblW1Body;
        private Label _lblW1CardTitle;
        private Label _lblW1RowBrowserKey;
        private Label _lblW1RowBrowserVal;
        private Label _lblW1RowEdgeKey;
        private Label _lblW1RowEdgeVal;
        private Label _lblW1RowLinkKey;
        private Label _lblW1RowLinkVal;
        private Label _lblW1RowConflictKey;
        private Label _lblW1RowConflictVal;
        private Label _lblW1Footer;

        // Browser select controls
        private Label _lblW2Heading;
        private Label _lblW2Body;
        private RadioButton _rbAuto;
        private Label _lblW2AutoDesc;
        private RadioButton _rbCustom;
        private ComboBox _cbBrowsers;
        private Button _btnBrowse;
        private CheckBox _chkHolo;
        private Panel _holoPanel;
        private Button _btnHoloToggle;
        private Label _lblBrowserHint;

        // Summary controls
        private Label _lblW3Heading;
        private Label _lblW3ChangeTitle;
        private Label _lblW3Change1;
        private Label _lblW3Change2;
        private Label _lblSummaryBrowser;
        private Label _lblSummaryHolo;
        private Label _lblW3SafeTitle;
        private Label _lblW3SafeBody;
        private Label _lblW3Footer;

        // Install controls
        private Label _lblW4Heading;
        private ProgressBar _pbInstall;
        private TextBox _txtInstallLog;
        private Panel _pnlAutoSuccess;
        private Label _lblOkTitle;
        private Label _lblAutoSuccessText;
        private Panel _pnlManualGuide;
        private Label _lblManualTitle;
        private Label _lblManualSub;
        private Label _lblManualStatus;
        private Button _btnOpenDefaultApps;
        private Label _lblStep1;
        private Button _btnCopyAppName;
        private Label _lblStep2;
        private Label _lblStep3;
        private Label _lblManualHint;
        private Panel _pnlAdvancedIfeo;
        private Button _btnIfeoToggle;
        private Panel _pnlIfeoBody;
        private Label _lblIfeoDesc;
        private Button _btnApplyIfeo;
        private Panel _pnlLockoutCard;
        private Label _lblLockoutTitle;
        private Label _lblLockoutBody;
        private Button _btnDownloadEdge;
        private Button _btnBgSettings;

        // Finish controls
        private Label _lblW5Heading;
        private Label _lblFinishStatus;
        private Label _lblW5TestTitle;
        private Label _lblTestExpect;
        private Button _btnRunTest;
        private Label _lblW5RemoveTitle;
        private Label _lblW5RemovePath;
        private Label _lblW5Footer;

        // Maintenance & uninstall controls
        private Label _lblMaintHeading;
        private Label _lblMaintSub;
        private Button _btnMaintRepair;
        private Label _lblMaintRepairDesc;
        private Button _btnMaintRemove;
        private Label _lblMaintRemoveDesc;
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

            SuspendLayout();

            Font = new Font("Malgun Gothic", 9.5f, FontStyle.Regular, GraphicsUnit.Point);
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

            // Set AutoScaleMode & ClientSize AFTER all controls are added so WinForms scales every control uniformly at 125%/150% DPI.
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(820, 580);

            ResumeLayout(false);
            PerformLayout();

            _pollTimer = new Timer();
            _pollTimer.Interval = 1500;
            _pollTimer.Tick += OnPollAssociation;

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
            else if (_diag.IsInstalled)
            {
                ShowPage(WizardPage.Maintenance);
            }
            else
            {
                ShowPage(WizardPage.Welcome);
            }
        }

        private void InitializeChrome()
        {
            Text = Strings.F("win.title", RegistryManager.Version);

            // Left sidebar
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
                // Non-fatal: continue without custom icon if extraction fails.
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

            Label brand = MakeLabel("EdgeRedirector", 53, 19, 148, 28, TextPrimary);
            brand.Font = new Font("Malgun Gothic", 12.2f, FontStyle.Bold, GraphicsUnit.Point);
            brand.ForeColor = AccentBlue;
            brand.TextAlign = ContentAlignment.MiddleLeft;
            _sidebar.Controls.Add(brand);

            _lblSubBrand = MakeLabel("", 18, 52, 180, 40, TextMuted);
            _lblSubBrand.Font = new Font("Malgun Gothic", 8.5f, FontStyle.Regular, GraphicsUnit.Point);
            _sidebar.Controls.Add(_lblSubBrand);

            Panel sep = new Panel();
            sep.BackColor = BorderGray;
            sep.Bounds = new Rectangle(18, 96, 180, 1);
            _sidebar.Controls.Add(sep);

            // Language switcher (English default, Korean selectable)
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

            _stepLabels = new Label[5];
            for (int i = 0; i < _stepLabels.Length; i++)
            {
                Label lbl = MakeLabel("", 18, 184 + (i * 38), 182, 28, TextMuted);
                lbl.TextAlign = ContentAlignment.MiddleLeft;
                _stepLabels[i] = lbl;
                _sidebar.Controls.Add(lbl);
            }

            _lblSidebarNote = MakeLabel("", 0, 0, 216, 72, TextMuted);
            _lblSidebarNote.Font = new Font("Malgun Gothic", 8.2f, FontStyle.Regular, GraphicsUnit.Point);
            _lblSidebarNote.Dock = DockStyle.Bottom;
            _lblSidebarNote.Padding = new Padding(18, 0, 14, 18);
            _lblSidebarNote.TextAlign = ContentAlignment.BottomLeft;
            _sidebar.Controls.Add(_lblSidebarNote);

            // Bottom footer bar (spans FULL form width because it is added LAST to Controls!)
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

            _btnCancel = MakeButton("", 0, 0, 100, 34, false);
            _btnCancel.Margin = new Padding(10, 0, 0, 0);
            _btnCancel.Click += delegate { Close(); };

            _btnNext = MakeButton("", 0, 0, 124, 34, true);
            _btnNext.Margin = new Padding(10, 0, 0, 0);
            _btnNext.Click += OnNextClick;

            _btnBack = MakeButton("", 0, 0, 100, 34, false);
            _btnBack.Margin = new Padding(10, 0, 0, 0);
            _btnBack.Click += OnBackClick;

            // RTL order renders visually as: [Back] [Next] [Cancel]
            _footerButtons.Controls.Add(_btnCancel);
            _footerButtons.Controls.Add(_btnNext);
            _footerButtons.Controls.Add(_btnBack);
            _footer.Controls.Add(_footerButtons);

            // Right content host
            _contentHost = new Panel();
            _contentHost.Size = new Size(604, 518);
            _contentHost.Dock = DockStyle.Fill;
            _contentHost.BackColor = Color.White;
            _contentHost.AutoScroll = true;

            // CRITICAL WinForms dock order (reverse priority): Fill -> Left -> Bottom.
            // This ensures _footer spans the FULL 820px width beneath both _sidebar and _contentHost.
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
                if (_pollTimer != null)
                {
                    _pollTimer.Dispose();
                    _pollTimer = null;
                }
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
            _pageWelcome = BuildWelcomePage();
            _pageBrowser = BuildBrowserPage();
            _pageSummary = BuildSummaryPage();
            _pageInstall = BuildInstallPage();
            _pageFinish = BuildFinishPage();
            _pageMaintenance = BuildMaintenancePage();
            _pageUninstall = BuildUninstallPage();

            Panel[] pages = new Panel[]
            {
                _pageWelcome, _pageBrowser, _pageSummary, _pageInstall,
                _pageFinish, _pageMaintenance, _pageUninstall
            };
            for (int i = 0; i < pages.Length; i++)
            {
                pages[i].Bounds = new Rectangle(0, 0, 604, 518);
                pages[i].Dock = DockStyle.Fill;
                pages[i].Visible = false;
                _contentHost.Controls.Add(pages[i]);
            }
        }

        private Panel BuildWelcomePage()
        {
            Panel p = new Panel();
            p.Size = new Size(604, 518);

            _lblW1Heading = AddHeading(p, "", 28, 24, 548);
            _lblW1Body = AddBody(p, "", 28, 60, 548, 76, TextPrimary);

            Panel box = MakeCard(28, 146, 548, 248, Color.FromArgb(248, 250, 253), BorderGray);

            _lblW1CardTitle = MakeLabel("", 18, 14, 512, 26, TextPrimary);
            _lblW1CardTitle.Font = new Font("Malgun Gothic", 10f, FontStyle.Bold, GraphicsUnit.Point);
            box.Controls.Add(_lblW1CardTitle);

            AddStatusRow(box, 52, out _lblW1RowBrowserKey, out _lblW1RowBrowserVal);
            AddStatusRow(box, 98, out _lblW1RowEdgeKey, out _lblW1RowEdgeVal);
            AddStatusRow(box, 144, out _lblW1RowLinkKey, out _lblW1RowLinkVal);
            AddStatusRow(box, 190, out _lblW1RowConflictKey, out _lblW1RowConflictVal);

            p.Controls.Add(box);
            _lblW1Footer = AddBody(p, "", 28, 412, 548, 52, TextMuted);
            return p;
        }

        private Panel BuildBrowserPage()
        {
            Panel p = new Panel();
            p.Size = new Size(604, 518);

            _lblW2Heading = AddHeading(p, "", 28, 24, 548);
            _lblW2Body = AddBody(p, "", 28, 60, 548, 38, TextPrimary);

            _rbAuto = new RadioButton();
            _rbAuto.UseMnemonic = false;
            _rbAuto.Font = new Font("Malgun Gothic", 10f, FontStyle.Bold, GraphicsUnit.Point);
            _rbAuto.Bounds = new Rectangle(30, 112, 542, 28);
            _rbAuto.Checked = !string.Equals(_config.Mode, "custom", StringComparison.OrdinalIgnoreCase);
            _rbAuto.CheckedChanged += OnBrowserModeChanged;
            p.Controls.Add(_rbAuto);

            _lblW2AutoDesc = AddBody(p, "", 54, 144, 522, 56, TextMuted);

            _rbCustom = new RadioButton();
            _rbCustom.UseMnemonic = false;
            _rbCustom.Font = new Font("Malgun Gothic", 10f, FontStyle.Bold, GraphicsUnit.Point);
            _rbCustom.Bounds = new Rectangle(30, 206, 542, 28);
            _rbCustom.Checked = string.Equals(_config.Mode, "custom", StringComparison.OrdinalIgnoreCase);
            _rbCustom.CheckedChanged += OnBrowserModeChanged;
            p.Controls.Add(_rbCustom);

            _cbBrowsers = new ComboBox();
            _cbBrowsers.DropDownStyle = ComboBoxStyle.DropDownList;
            _cbBrowsers.Bounds = new Rectangle(54, 240, 400, 28);
            for (int i = 0; i < _browsers.Count; i++)
            {
                _cbBrowsers.Items.Add(_browsers[i]);
            }
            if (!string.IsNullOrEmpty(_config.CustomBrowserPath))
            {
                SelectOrAddBrowserInCombo(_config.CustomBrowserPath);
            }
            else if (_cbBrowsers.Items.Count > 0)
            {
                _cbBrowsers.SelectedIndex = 0;
            }
            p.Controls.Add(_cbBrowsers);

            _btnBrowse = MakeButton("", 464, 238, 110, 30, false);
            _btnBrowse.Click += OnBrowseBrowser;
            p.Controls.Add(_btnBrowse);

            _lblBrowserHint = MakeLabel("", 54, 278, 520, 48, WarnText);
            _lblBrowserHint.Font = new Font("Malgun Gothic", 8.8f, FontStyle.Regular, GraphicsUnit.Point);
            p.Controls.Add(_lblBrowserHint);

            _btnHoloToggle = new Button();
            _btnHoloToggle.UseMnemonic = false;
            _btnHoloToggle.FlatStyle = FlatStyle.Flat;
            _btnHoloToggle.FlatAppearance.BorderSize = 0;
            _btnHoloToggle.ForeColor = TextMuted;
            _btnHoloToggle.TextAlign = ContentAlignment.MiddleLeft;
            _btnHoloToggle.Bounds = new Rectangle(28, 336, 520, 26);
            _btnHoloToggle.Cursor = Cursors.Hand;
            _btnHoloToggle.Click += delegate
            {
                _holoExpanded = !_holoExpanded;
                _holoPanel.Visible = _holoExpanded;
                UpdateHoloToggleText();
            };
            p.Controls.Add(_btnHoloToggle);

            _holoPanel = MakeCard(30, 368, 544, 62, Color.FromArgb(248, 250, 253), BorderGray);
            _holoPanel.Visible = false;
            _chkHolo = new CheckBox();
            _chkHolo.UseMnemonic = false;
            _chkHolo.Checked = _config.HandleHolographic;
            _chkHolo.Bounds = new Rectangle(16, 18, 512, 26);
            _holoPanel.Controls.Add(_chkHolo);
            p.Controls.Add(_holoPanel);

            OnBrowserModeChanged(this, EventArgs.Empty);
            return p;
        }

        private Panel BuildSummaryPage()
        {
            Panel p = new Panel();
            p.Size = new Size(604, 518);

            _lblW3Heading = AddHeading(p, "", 28, 24, 548);

            Panel changeCard = MakeCard(28, 68, 548, 178, Color.FromArgb(248, 250, 253), BorderGray);
            _lblW3ChangeTitle = MakeLabel("", 18, 14, 512, 26, TextPrimary);
            _lblW3ChangeTitle.Font = new Font("Malgun Gothic", 10f, FontStyle.Bold, GraphicsUnit.Point);
            changeCard.Controls.Add(_lblW3ChangeTitle);

            _lblW3Change1 = MakeLabel("", 22, 48, 506, 24, TextPrimary);
            changeCard.Controls.Add(_lblW3Change1);

            _lblW3Change2 = MakeLabel("", 22, 76, 506, 24, TextPrimary);
            changeCard.Controls.Add(_lblW3Change2);

            _lblSummaryBrowser = MakeLabel("", 22, 110, 506, 24, AccentBlue);
            _lblSummaryBrowser.Font = new Font("Malgun Gothic", 9.3f, FontStyle.Bold, GraphicsUnit.Point);
            changeCard.Controls.Add(_lblSummaryBrowser);

            _lblSummaryHolo = MakeLabel("", 22, 140, 506, 22, TextMuted);
            _lblSummaryHolo.Font = new Font("Malgun Gothic", 8.8f, FontStyle.Regular, GraphicsUnit.Point);
            changeCard.Controls.Add(_lblSummaryHolo);

            p.Controls.Add(changeCard);

            Panel safeCard = MakeCard(28, 266, 548, 134, SuccessBg, SuccessBorder);
            _lblW3SafeTitle = MakeLabel("", 18, 14, 512, 26, Color.FromArgb(24, 96, 48));
            _lblW3SafeTitle.Font = new Font("Malgun Gothic", 9.8f, FontStyle.Bold, GraphicsUnit.Point);
            safeCard.Controls.Add(_lblW3SafeTitle);

            _lblW3SafeBody = MakeLabel("", 18, 44, 512, 82, Color.FromArgb(30, 66, 40));
            safeCard.Controls.Add(_lblW3SafeBody);
            p.Controls.Add(safeCard);

            _lblW3Footer = AddBody(p, "", 28, 418, 548, 32, TextMuted);
            return p;
        }

        private Panel BuildInstallPage()
        {
            Panel p = new Panel();
            p.Size = new Size(604, 518);

            _lblW4Heading = AddHeading(p, "", 28, 20, 548);

            _pbInstall = new ProgressBar();
            _pbInstall.Bounds = new Rectangle(28, 54, 548, 16);
            _pbInstall.Minimum = 0;
            _pbInstall.Maximum = 100;
            _pbInstall.Value = 0;
            p.Controls.Add(_pbInstall);

            _txtInstallLog = new TextBox();
            _txtInstallLog.Multiline = true;
            _txtInstallLog.ReadOnly = true;
            _txtInstallLog.ScrollBars = ScrollBars.Vertical;
            _txtInstallLog.BackColor = Color.FromArgb(248, 250, 253);
            _txtInstallLog.BorderStyle = BorderStyle.FixedSingle;
            _txtInstallLog.Font = new Font("Malgun Gothic", 8.8f, FontStyle.Regular, GraphicsUnit.Point);
            _txtInstallLog.Bounds = new Rectangle(28, 80, 548, 76);
            p.Controls.Add(_txtInstallLog);

            // Auto-success card
            _pnlAutoSuccess = MakeCard(28, 170, 548, 144, SuccessBg, SuccessBorder);
            _pnlAutoSuccess.Visible = false;
            _lblOkTitle = MakeLabel("", 20, 18, 508, 28, Color.FromArgb(24, 96, 48));
            _lblOkTitle.Font = new Font("Malgun Gothic", 11f, FontStyle.Bold, GraphicsUnit.Point);
            _pnlAutoSuccess.Controls.Add(_lblOkTitle);

            _lblAutoSuccessText = MakeLabel("", 20, 54, 508, 72, Color.FromArgb(30, 66, 40));
            _lblAutoSuccessText.Font = new Font("Malgun Gothic", 9.6f, FontStyle.Regular, GraphicsUnit.Point);
            _pnlAutoSuccess.Controls.Add(_lblAutoSuccessText);
            p.Controls.Add(_pnlAutoSuccess);

            // Guided Default Apps fallback card
            _pnlManualGuide = MakeCard(28, 166, 548, 224, InfoBg, InfoBorder);
            _pnlManualGuide.Visible = false;
            _lblManualTitle = MakeLabel("", 18, 12, 512, 24, WarnText);
            _lblManualTitle.Font = new Font("Malgun Gothic", 10f, FontStyle.Bold, GraphicsUnit.Point);
            _pnlManualGuide.Controls.Add(_lblManualTitle);

            _lblManualSub = MakeLabel("", 18, 38, 512, 24, TextPrimary);
            _lblManualSub.Font = new Font("Malgun Gothic", 8.8f, FontStyle.Regular, GraphicsUnit.Point);
            _pnlManualGuide.Controls.Add(_lblManualSub);

            _btnOpenDefaultApps = MakeButton("", 18, 66, 246, 34, true);
            _btnOpenDefaultApps.Click += OnOpenDefaultApps;
            _pnlManualGuide.Controls.Add(_btnOpenDefaultApps);

            _lblManualStatus = MakeLabel("", 274, 66, 258, 34, TextMuted);
            _lblManualStatus.TextAlign = ContentAlignment.MiddleLeft;
            _lblManualStatus.Font = new Font("Malgun Gothic", 8.5f, FontStyle.Regular, GraphicsUnit.Point);
            _pnlManualGuide.Controls.Add(_lblManualStatus);

            _lblStep1 = MakeLabel("", 18, 108, 428, 34, TextPrimary);
            _lblStep1.TextAlign = ContentAlignment.MiddleLeft;
            _pnlManualGuide.Controls.Add(_lblStep1);

            _btnCopyAppName = MakeButton("", 452, 111, 78, 28, false);
            _btnCopyAppName.Click += delegate
            {
                try
                {
                    Clipboard.SetText("EdgeRedirector");
                    _copiedClicked = true;
                    _btnCopyAppName.Text = Strings.T("btn.copied");
                }
                catch { }
            };
            _pnlManualGuide.Controls.Add(_btnCopyAppName);

            _lblStep2 = MakeLabel("", 18, 142, 512, 26, TextPrimary);
            _pnlManualGuide.Controls.Add(_lblStep2);

            _lblStep3 = MakeLabel("", 18, 168, 512, 26, TextPrimary);
            _pnlManualGuide.Controls.Add(_lblStep3);

            _lblManualHint = MakeLabel("", 18, 196, 512, 22, TextMuted);
            _lblManualHint.Font = new Font("Malgun Gothic", 8.4f, FontStyle.Regular, GraphicsUnit.Point);
            _pnlManualGuide.Controls.Add(_lblManualHint);
            p.Controls.Add(_pnlManualGuide);

            // Optional collapsible advanced IFEO section (shown ONLY when Edge is installed)
            _pnlAdvancedIfeo = new Panel();
            _pnlAdvancedIfeo.Bounds = new Rectangle(28, 400, 548, 86);
            _pnlAdvancedIfeo.Visible = false;

            _btnIfeoToggle = new Button();
            _btnIfeoToggle.UseMnemonic = false;
            _btnIfeoToggle.FlatStyle = FlatStyle.Flat;
            _btnIfeoToggle.FlatAppearance.BorderSize = 0;
            _btnIfeoToggle.ForeColor = TextMuted;
            _btnIfeoToggle.TextAlign = ContentAlignment.MiddleLeft;
            _btnIfeoToggle.Bounds = new Rectangle(0, 0, 480, 26);
            _btnIfeoToggle.Cursor = Cursors.Hand;
            _btnIfeoToggle.Click += delegate
            {
                _ifeoExpanded = !_ifeoExpanded;
                _pnlIfeoBody.Visible = _ifeoExpanded;
                UpdateIfeoToggleText();
            };
            _pnlAdvancedIfeo.Controls.Add(_btnIfeoToggle);

            _pnlIfeoBody = new Panel();
            _pnlIfeoBody.Bounds = new Rectangle(0, 28, 548, 52);
            _pnlIfeoBody.Visible = false;

            _lblIfeoDesc = MakeLabel("", 4, 6, 362, 42, TextMuted);
            _lblIfeoDesc.Font = new Font("Malgun Gothic", 8.4f, FontStyle.Regular, GraphicsUnit.Point);
            _pnlIfeoBody.Controls.Add(_lblIfeoDesc);

            _btnApplyIfeo = MakeButton("", 374, 8, 172, 34, false);
            _btnApplyIfeo.Click += OnApplyIfeoClick;
            _pnlIfeoBody.Controls.Add(_btnApplyIfeo);

            _pnlAdvancedIfeo.Controls.Add(_pnlIfeoBody);
            p.Controls.Add(_pnlAdvancedIfeo);

            // Non-EEA Windows 11 Edge-removed lockout card (stops pointless Default Apps loop)
            _pnlLockoutCard = MakeCard(28, 166, 548, 304, InfoBg, InfoBorder);
            _pnlLockoutCard.Visible = false;

            _lblLockoutTitle = MakeLabel("", 18, 14, 512, 26, WarnText);
            _lblLockoutTitle.Font = new Font("Malgun Gothic", 9.8f, FontStyle.Bold, GraphicsUnit.Point);
            _pnlLockoutCard.Controls.Add(_lblLockoutTitle);

            _lblLockoutBody = MakeLabel("", 18, 46, 512, 194, TextPrimary);
            _lblLockoutBody.Font = new Font("Malgun Gothic", 9.0f, FontStyle.Regular, GraphicsUnit.Point);
            _pnlLockoutCard.Controls.Add(_lblLockoutBody);

            _btnDownloadEdge = MakeButton("", 18, 250, 224, 36, true);
            _btnDownloadEdge.Click += OnDownloadEdgeClick;
            _pnlLockoutCard.Controls.Add(_btnDownloadEdge);

            _btnBgSettings = MakeButton("", 254, 250, 224, 36, false);
            _btnBgSettings.Click += OnOpenBackgroundSettingsClick;
            _pnlLockoutCard.Controls.Add(_btnBgSettings);

            p.Controls.Add(_pnlLockoutCard);

            return p;
        }

        private Panel BuildFinishPage()
        {
            Panel p = new Panel();
            p.Size = new Size(604, 518);

            _lblW5Heading = AddHeading(p, "", 28, 24, 548);

            _lblFinishStatus = MakeLabel("", 28, 62, 548, 48, TextPrimary);
            _lblFinishStatus.Font = new Font("Malgun Gothic", 9.6f, FontStyle.Regular, GraphicsUnit.Point);
            p.Controls.Add(_lblFinishStatus);

            Panel testCard = MakeCard(28, 124, 548, 184, Color.FromArgb(248, 250, 253), BorderGray);
            _lblW5TestTitle = MakeLabel("", 20, 14, 508, 26, TextPrimary);
            _lblW5TestTitle.Font = new Font("Malgun Gothic", 10f, FontStyle.Bold, GraphicsUnit.Point);
            testCard.Controls.Add(_lblW5TestTitle);

            _btnRunTest = MakeButton("", 20, 48, 320, 40, true);
            _btnRunTest.Click += OnRunTestClick;
            testCard.Controls.Add(_btnRunTest);

            _lblTestExpect = MakeLabel("", 20, 100, 508, 72, TextPrimary);
            testCard.Controls.Add(_lblTestExpect);
            p.Controls.Add(testCard);

            Panel removeCard = MakeCard(28, 328, 548, 84, Color.FromArgb(248, 249, 251), BorderGray);
            _lblW5RemoveTitle = MakeLabel("", 18, 12, 512, 24, TextPrimary);
            _lblW5RemoveTitle.Font = new Font("Malgun Gothic", 9.4f, FontStyle.Bold, GraphicsUnit.Point);
            removeCard.Controls.Add(_lblW5RemoveTitle);

            _lblW5RemovePath = MakeLabel("", 18, 40, 512, 32, TextMuted);
            removeCard.Controls.Add(_lblW5RemovePath);
            p.Controls.Add(removeCard);

            _lblW5Footer = AddBody(p, "", 28, 430, 548, 32, TextMuted);
            return p;
        }

        private Panel BuildMaintenancePage()
        {
            Panel p = new Panel();
            p.Size = new Size(604, 518);

            _lblMaintHeading = AddHeading(p, "", 28, 26, 548);
            _lblMaintSub = AddBody(p, "", 28, 64, 548, 30, TextMuted);

            Panel repairCard = MakeCard(28, 114, 548, 104, Color.FromArgb(248, 250, 253), BorderGray);
            _btnMaintRepair = MakeButton("", 20, 28, 254, 44, !_forceUninstallMode);
            _btnMaintRepair.Click += delegate
            {
                _installDone = false;
                ShowPage(WizardPage.BrowserSelect);
            };
            repairCard.Controls.Add(_btnMaintRepair);

            _lblMaintRepairDesc = MakeLabel("", 288, 24, 242, 58, TextMuted);
            repairCard.Controls.Add(_lblMaintRepairDesc);
            p.Controls.Add(repairCard);

            Panel removeCard = MakeCard(28, 238, 548, 108, Color.FromArgb(255, 245, 245), Color.FromArgb(214, 150, 150));
            _btnMaintRemove = MakeButton("", 20, 30, 254, 44, _forceUninstallMode);
            _btnMaintRemove.Click += delegate
            {
                DialogResult ans = ShowLocalizedDialog(
                    Strings.T("maint.confirm_msg"),
                    Strings.T("maint.confirm_title"),
                    true,
                    SystemIcons.Question);
                if (ans == DialogResult.Yes)
                {
                    ShowPage(WizardPage.UninstallProgress);
                    ExecuteUninstall();
                }
            };
            removeCard.Controls.Add(_btnMaintRemove);

            _lblMaintRemoveDesc = MakeLabel("", 288, 26, 242, 58, Color.FromArgb(120, 48, 48));
            removeCard.Controls.Add(_lblMaintRemoveDesc);
            p.Controls.Add(removeCard);

            return p;
        }

        private Panel BuildUninstallPage()
        {
            Panel p = new Panel();
            p.Size = new Size(604, 518);

            _lblUninstallTitle = AddHeading(p, "", 28, 26, 548);

            _pbUninstall = new ProgressBar();
            _pbUninstall.Bounds = new Rectangle(28, 68, 548, 18);
            _pbUninstall.Minimum = 0;
            _pbUninstall.Maximum = 100;
            p.Controls.Add(_pbUninstall);

            _txtUninstallLog = new TextBox();
            _txtUninstallLog.Multiline = true;
            _txtUninstallLog.ReadOnly = true;
            _txtUninstallLog.ScrollBars = ScrollBars.Vertical;
            _txtUninstallLog.BackColor = Color.FromArgb(248, 250, 253);
            _txtUninstallLog.Bounds = new Rectangle(28, 104, 548, 240);
            p.Controls.Add(_txtUninstallLog);

            return p;
        }

        private void OnLanguageChanged(object sender, EventArgs e)
        {
            if (_suppressLangEvent)
            {
                return;
            }
            string selected = (_cbLang.SelectedIndex == 1) ? "ko" : "en";
            Strings.CurrentLanguage = selected;
            _config.Language = selected;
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
            _stepLabels[3].Text = Strings.T("sidebar.step4");
            _stepLabels[4].Text = Strings.T("sidebar.step5");
            _lblSidebarNote.Text = Strings.T("sidebar.note");

            // Welcome
            _lblW1Heading.Text = Strings.T("w1.heading");
            _lblW1Body.Text = Strings.T("w1.body");
            _lblW1CardTitle.Text = Strings.T("w1.card_title");
            _lblW1RowBrowserKey.Text = Strings.T("w1.row.browser");
            _lblW1RowEdgeKey.Text = Strings.T("w1.row.edge");
            _lblW1RowLinkKey.Text = Strings.T("w1.row.link");
            _lblW1RowConflictKey.Text = Strings.T("w1.row.conflict");
            _lblW1RowBrowserVal.Text = GetFriendlyTargetBrowserName();
            _lblW1RowBrowserVal.ForeColor = (_diag.DefaultBrowser != null && _diag.DefaultBrowser.IsEdge) ? WarnText : TextPrimary;
            _lblW1RowEdgeVal.Text = _diag.EdgeInstalled ? Strings.T("w1.edge.installed") : Strings.T("w1.edge.missing");
            _lblW1RowEdgeVal.ForeColor = TextPrimary;
            _lblW1RowLinkVal.Text = _diag.ProtocolRedirectActive
                ? Strings.T("w1.link.connected")
                : (_diag.EdgeRemovedLockout
                    ? Strings.T("w1.link.edge_removed_lockout")
                    : (_diag.NeedsDefaultAppsConfirmation
                        ? Strings.T("w1.link.pending_confirm")
                        : (_diag.EdgeInstalled ? Strings.T("w1.link.edge") : Strings.T("w1.link.none"))));
            _lblW1RowLinkVal.ForeColor = _diag.ProtocolRedirectActive
                ? SuccessBorder
                : ((_diag.EdgeRemovedLockout || _diag.NeedsDefaultAppsConfirmation) ? WarnText : AccentBlue);
            _lblW1RowConflictVal.Text = (_diag.IfeoStatus == IfeoState.Conflict)
                ? Strings.F("w1.conflict.yes", RegistryManager.FormatIfeoConflictDetail(_diag))
                : Strings.T("w1.conflict.no");
            _lblW1RowConflictVal.ForeColor = (_diag.IfeoStatus == IfeoState.Conflict) ? WarnText : TextPrimary;
            _lblW1Footer.Text = Strings.T("w1.footer");

            // Browser select
            _lblW2Heading.Text = Strings.T("w2.heading");
            _lblW2Body.Text = Strings.T("w2.body");
            _rbAuto.Text = Strings.T("w2.auto_title");
            if (_diag.DefaultBrowser != null && !_diag.DefaultBrowser.IsEdge && !_diag.DefaultBrowser.IsSelf && !string.IsNullOrEmpty(_diag.DefaultBrowser.DisplayName))
            {
                _lblW2AutoDesc.Text = Strings.F("w2.auto_desc_with_name", _diag.DefaultBrowser.DisplayName);
            }
            else
            {
                string effectiveName = GetFriendlyTargetBrowserName();
                if (!string.IsNullOrEmpty(effectiveName) && effectiveName != Strings.T("browser.default_fallback"))
                {
                    _lblW2AutoDesc.Text = Strings.F("w2.auto_desc_with_name", effectiveName);
                }
                else
                {
                    _lblW2AutoDesc.Text = Strings.T("w2.auto_desc_plain");
                }
            }
            _rbCustom.Text = Strings.T("w2.custom_title");
            _btnBrowse.Text = Strings.T("btn.browse");
            if (_diag.DefaultBrowser != null && _diag.DefaultBrowser.IsEdge)
            {
                _lblBrowserHint.Text = Strings.T("w2.hint_edge_default");
            }
            else if (_browsers.Count == 0)
            {
                _lblBrowserHint.Text = Strings.T("w2.hint_no_browsers");
            }
            else
            {
                _lblBrowserHint.Text = string.Empty;
            }
            UpdateHoloToggleText();
            _chkHolo.Text = Strings.T("w2.holo_chk");

            // Summary
            _lblW3Heading.Text = Strings.T("w3.heading");
            _lblW3ChangeTitle.Text = Strings.T("w3.change_title");
            _lblW3Change1.Text = Strings.T("w3.change_1");
            _lblW3Change2.Text = Strings.T("w3.change_2");
            UpdateSummaryLabels();
            _lblW3SafeTitle.Text = Strings.T("w3.safe_title");
            _lblW3SafeBody.Text = Strings.T("w3.safe_body");
            _lblW3Footer.Text = Strings.T("w3.footer");

            // Install & verify
            _lblW4Heading.Text = Strings.T("w4.heading");
            _lblOkTitle.Text = Strings.T("w4.ok_title");
            _lblManualTitle.Text = Strings.T("w4.manual_title");
            _lblManualSub.Text = Strings.T("w4.manual_sub");
            _btnOpenDefaultApps.Text = Strings.T("w4.open_settings");
            _lblManualStatus.Text = _settingsOpened ? Strings.T("w4.opened_settings") : Strings.T("w4.waiting");
            _lblStep1.Text = Strings.T("w4.step1");
            _btnCopyAppName.Text = _copiedClicked ? Strings.T("btn.copied") : Strings.T("btn.copy");
            _lblStep2.Text = Strings.T("w4.step2");
            _lblStep3.Text = Strings.T("w4.step3");
            _lblManualHint.Text = Strings.T("w4.hint");
            UpdateIfeoToggleText();
            _lblIfeoDesc.Text = Strings.T("w4.ifeo_desc");
            _btnApplyIfeo.Text = Strings.T("w4.ifeo_btn");
            _lblLockoutTitle.Text = Strings.T("w4.lockout_title");
            _lblLockoutBody.Text = Strings.F("w4.lockout_body", GetFriendlyTargetBrowserName());
            _btnDownloadEdge.Text = Strings.T("w4.btn_download_edge");
            _btnBgSettings.Text = Strings.T("w4.btn_bg_settings");
            if (_installDone)
            {
                UpdateInstallResultCards();
            }

            // Finish
            _lblW5Heading.Text = Strings.T("w5.heading");
            _lblW5TestTitle.Text = Strings.T("w5.test_title");
            _btnRunTest.Text = Strings.T("w5.test_btn");
            _lblW5RemoveTitle.Text = Strings.T("w5.remove_title");
            _lblW5RemovePath.Text = Strings.T("w5.remove_path");
            _lblW5Footer.Text = Strings.T("w5.footer");
            UpdateFinishLabels();

            // Maintenance & uninstall
            _lblMaintHeading.Text = _forceUninstallMode ? Strings.T("maint.heading_uninstall") : Strings.T("maint.heading_installed");
            _lblMaintSub.Text = Strings.T("maint.sub");
            _btnMaintRepair.Text = Strings.T("maint.repair_btn");
            _lblMaintRepairDesc.Text = Strings.T("maint.repair_desc");
            _btnMaintRemove.Text = Strings.T("maint.remove_btn");
            _lblMaintRemoveDesc.Text = Strings.T("maint.remove_desc");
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

        private void UpdateHoloToggleText()
        {
            _btnHoloToggle.Text = Strings.T(_holoExpanded ? "w2.holo_toggle_hide" : "w2.holo_toggle_show");
        }

        private void UpdateIfeoToggleText()
        {
            _btnIfeoToggle.Text = Strings.T(_ifeoExpanded ? "w4.ifeo_toggle_hide" : "w4.ifeo_toggle_show");
        }

        private void ShowPage(WizardPage page)
        {
            _currentPage = page;
            _pollTimer.Stop();

            _pageWelcome.Visible = (page == WizardPage.Welcome);
            _pageBrowser.Visible = (page == WizardPage.BrowserSelect);
            _pageSummary.Visible = (page == WizardPage.Summary);
            _pageInstall.Visible = (page == WizardPage.InstallAndVerify);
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

            if (page == WizardPage.Summary)
            {
                UpdateSummaryLabels();
            }
            else if (page == WizardPage.Finish)
            {
                _diag = RegistryManager.Diagnose();
                UpdateFinishLabels();
            }
            else if (page == WizardPage.Maintenance)
            {
                _diag = RegistryManager.Diagnose();
            }

            UpdateFooterButtons(page);
        }

        private void UpdateFooterButtons(WizardPage page)
        {
            _btnBack.Text = Strings.T("btn.back");
            if (page == WizardPage.Welcome)
            {
                _btnBack.Visible = false;
                _btnNext.Visible = true;
                _btnNext.Enabled = true;
                _btnNext.Text = Strings.T("btn.next");
                _btnCancel.Visible = true;
                _btnCancel.Enabled = true;
                _btnCancel.Text = Strings.T("btn.cancel");
            }
            else if (page == WizardPage.BrowserSelect)
            {
                _btnBack.Visible = true;
                _btnBack.Enabled = true;
                _btnNext.Visible = true;
                _btnNext.Enabled = true;
                _btnNext.Text = Strings.T("btn.next");
                _btnCancel.Visible = true;
                _btnCancel.Enabled = true;
                _btnCancel.Text = Strings.T("btn.cancel");
            }
            else if (page == WizardPage.Summary)
            {
                _btnBack.Visible = true;
                _btnBack.Enabled = true;
                _btnNext.Visible = true;
                _btnNext.Enabled = true;
                _btnNext.Text = Strings.T("btn.install");
                _btnCancel.Visible = true;
                _btnCancel.Enabled = true;
                _btnCancel.Text = Strings.T("btn.cancel");
            }
            else if (page == WizardPage.InstallAndVerify)
            {
                _btnBack.Visible = true;
                _btnBack.Enabled = _installDone;
                _btnNext.Visible = true;
                _btnNext.Enabled = _installDone;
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
                _btnNext.Visible = true;
                _btnNext.Enabled = _uninstallDone || _uninstallExitCode != 0;
                _btnNext.Text = Strings.T("btn.finish");
                _btnCancel.Visible = false;
            }
        }

        private void OnBackClick(object sender, EventArgs e)
        {
            if (_currentPage == WizardPage.BrowserSelect)
            {
                ShowPage(_diag.IsInstalled ? WizardPage.Maintenance : WizardPage.Welcome);
            }
            else if (_currentPage == WizardPage.Summary)
            {
                ShowPage(WizardPage.BrowserSelect);
            }
            else if (_currentPage == WizardPage.InstallAndVerify)
            {
                ShowPage(WizardPage.Summary);
            }
            else if (_currentPage == WizardPage.Finish)
            {
                ShowPage(WizardPage.InstallAndVerify);
            }
        }

        private void OnNextClick(object sender, EventArgs e)
        {
            if (_currentPage == WizardPage.Welcome)
            {
                ShowPage(WizardPage.BrowserSelect);
            }
            else if (_currentPage == WizardPage.BrowserSelect)
            {
                if (!SaveBrowserSelectionFromUi())
                {
                    return;
                }
                ShowPage(WizardPage.Summary);
            }
            else if (_currentPage == WizardPage.Summary)
            {
                ShowPage(WizardPage.InstallAndVerify);
                ExecuteInstall();
            }
            else if (_currentPage == WizardPage.InstallAndVerify)
            {
                ShowPage(WizardPage.Finish);
            }
            else if (_currentPage == WizardPage.Finish || _currentPage == WizardPage.UninstallProgress)
            {
                Close();
            }
        }

        private void OnBrowserModeChanged(object sender, EventArgs e)
        {
            bool custom = _rbCustom.Checked;
            _cbBrowsers.Enabled = custom;
            _btnBrowse.Enabled = custom;
        }

        private void OnBrowseBrowser(object sender, EventArgs e)
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Title = Strings.T("w2.browse_title");
                ofd.Filter = Strings.T("w2.browse_filter");
                if (ofd.ShowDialog(this) == DialogResult.OK)
                {
                    string selected = BrowserResolver.NormalizePathSafe(ofd.FileName);
                    if (BrowserResolver.IsBlockedTarget(selected, null))
                    {
                        ShowLocalizedDialog(
                            Strings.T("w2.blocked_msg"),
                            Strings.T("w2.blocked_title"),
                            false,
                            SystemIcons.Information);
                        return;
                    }
                    SelectOrAddBrowserInCombo(selected);
                    _rbCustom.Checked = true;
                }
            }
        }

        private void SelectOrAddBrowserInCombo(string exePath)
        {
            string norm = BrowserResolver.NormalizePathSafe(exePath);
            for (int i = 0; i < _cbBrowsers.Items.Count; i++)
            {
                BrowserInfo b = _cbBrowsers.Items[i] as BrowserInfo;
                if (b != null && string.Equals(BrowserResolver.NormalizePathSafe(b.ExePath), norm, StringComparison.OrdinalIgnoreCase))
                {
                    _cbBrowsers.SelectedIndex = i;
                    return;
                }
            }

            BrowserInfo added = new BrowserInfo();
            added.DisplayName = BrowserResolver.GetFriendlyNameForPath(norm);
            added.ExePath = norm;
            _cbBrowsers.Items.Add(added);
            _cbBrowsers.SelectedItem = added;
        }

        private bool SaveBrowserSelectionFromUi()
        {
            _config.HandleHolographic = _chkHolo.Checked;
            _config.Language = Strings.CurrentLanguage;
            if (_rbCustom.Checked)
            {
                BrowserInfo sel = _cbBrowsers.SelectedItem as BrowserInfo;
                if (sel == null || string.IsNullOrEmpty(sel.ExePath) || !File.Exists(sel.ExePath))
                {
                    ShowLocalizedDialog(
                        Strings.T("w2.need_browser_msg"),
                        Strings.T("w2.need_browser_title"),
                        false,
                        SystemIcons.Information);
                    return false;
                }
                if (BrowserResolver.IsBlockedTarget(sel.ExePath, null))
                {
                    ShowLocalizedDialog(
                        Strings.T("w2.blocked_msg"),
                        Strings.T("w2.blocked_title"),
                        false,
                        SystemIcons.Information);
                    return false;
                }
                _config.Mode = "custom";
                _config.CustomBrowserPath = sel.ExePath;
            }
            else
            {
                _config.Mode = "auto";
                _config.CustomBrowserPath = string.Empty;
            }
            return true;
        }

        private void UpdateSummaryLabels()
        {
            _lblSummaryBrowser.Text = Strings.F("w3.target_browser", GetFriendlyTargetBrowserName());
            _lblSummaryHolo.Text = Strings.T(_config.HandleHolographic ? "w3.holo_on" : "w3.holo_off");
        }

        private void ExecuteInstall()
        {
            _installDone = false;
            _operationRunning = true;
            _btnBack.Enabled = false;
            _btnNext.Enabled = false;
            _btnCancel.Enabled = false;
            _txtInstallLog.Clear();
            _pnlAutoSuccess.Visible = false;
            _pnlManualGuide.Visible = false;
            _pnlAdvancedIfeo.Visible = false;
            _pnlLockoutCard.Visible = false;
            _pbInstall.Value = 20;

            ConfigStore configSnapshot = new ConfigStore();
            configSnapshot.Mode = _config.Mode;
            configSnapshot.CustomBrowserPath = _config.CustomBrowserPath;
            configSnapshot.FallbackBrowserPath = _config.FallbackBrowserPath;
            configSnapshot.HandleHolographic = _config.HandleHolographic;
            configSnapshot.Language = Strings.CurrentLanguage;

            System.Threading.Thread worker = new System.Threading.Thread(delegate()
            {
                DiagnosticInfo resultDiag = null;
                Exception error = null;
                try
                {
                    resultDiag = SetupEngine.Install(configSnapshot, false, delegate(string msg)
                    {
                        SafeInvoke(delegate { AppendLog(_txtInstallLog, msg); });
                    });
                }
                catch (Exception ex)
                {
                    error = ex;
                }

                SafeInvoke(delegate
                {
                    _operationRunning = false;
                    _btnCancel.Enabled = true;
                    if (error != null)
                    {
                        string friendlyErr = FormatExceptionForUser(error);
                        _pbInstall.Value = 0;
                        AppendLog(_txtInstallLog, Strings.F("w4.install_err_log", friendlyErr));
                        ShowLocalizedDialog(
                            Strings.F("w4.install_err_msg", friendlyErr),
                            Strings.T("w4.install_err_title"),
                            false,
                            SystemIcons.Warning);
                        _btnBack.Enabled = true;
                    }
                    else
                    {
                        _diag = resultDiag;
                        _pbInstall.Value = 100;
                        _installDone = true;
                        _btnBack.Enabled = true;
                        _btnNext.Enabled = true;
                        UpdateInstallResultCards();
                    }
                });
            });
            worker.IsBackground = true;
            worker.Start();
        }

        private void UpdateInstallResultCards()
        {
            string targetName = GetFriendlyTargetBrowserName();
            if (_diag.ProtocolRedirectActive)
            {
                _pollTimer.Stop();
                _pnlManualGuide.Visible = false;
                _pnlAdvancedIfeo.Visible = false;
                _pnlLockoutCard.Visible = false;
                _lblAutoSuccessText.Text = Strings.F("w4.ok_body", targetName);
                _pnlAutoSuccess.Visible = true;
            }
            else if (_diag.EdgeRemovedLockout)
            {
                _pollTimer.Stop();
                _pnlAutoSuccess.Visible = false;
                _pnlManualGuide.Visible = false;
                _pnlAdvancedIfeo.Visible = false;
                _lblLockoutTitle.Text = Strings.T("w4.lockout_title");
                _lblLockoutBody.Text = Strings.F("w4.lockout_body", targetName);
                _pnlLockoutCard.Visible = true;
            }
            else
            {
                _pnlAutoSuccess.Visible = false;
                _pnlLockoutCard.Visible = false;
                _pnlManualGuide.Visible = true;
                _pnlAdvancedIfeo.Visible = _diag.EdgeInstalled;
                // Auto-expand IFEO option when Edge is installed so non-EEA users immediately see the working button.
                if (_diag.EdgeInstalled && !_ifeoExpanded)
                {
                    _ifeoExpanded = true;
                    _pnlIfeoBody.Visible = true;
                    UpdateIfeoToggleText();
                }
                _lblManualStatus.Text = _settingsOpened ? Strings.T("w4.opened_settings") : Strings.T("w4.waiting");
                _pollTimer.Start();
            }
        }

        private void OnDownloadEdgeClick(object sender, EventArgs e)
        {
            string err;
            if (!BrowserResolver.LaunchUrl("https://www.microsoft.com/edge", _config, out err))
            {
                ShowLocalizedDialog(Strings.T("w4.edge_open_fail"), Strings.T("uninstall.info_title"), false, SystemIcons.Information);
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
                ShowLocalizedDialog(Strings.T("w4.settings_fail"), Strings.T("w4.settings_fail_title"), false, SystemIcons.Information);
            }
        }

        private void OnPollAssociation(object sender, EventArgs e)
        {
            DiagnosticInfo fresh = RegistryManager.Diagnose();
            if (fresh.ProtocolRedirectActive)
            {
                _diag = fresh;
                UpdateInstallResultCards();
                AppendLog(_txtInstallLog, Strings.T("w4.auto_detected"));
            }
        }

        private void OnOpenDefaultApps(object sender, EventArgs e)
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
                _lblManualStatus.Text = Strings.T("w4.opened_settings");
            }
            else
            {
                ShowLocalizedDialog(
                    Strings.T("w4.settings_fail"),
                    Strings.T("w4.settings_fail_title"),
                    false,
                    SystemIcons.Information);
            }
        }

        private void OnApplyIfeoClick(object sender, EventArgs e)
        {
            _diag = RegistryManager.Diagnose();
            if (_diag.IfeoStatus == IfeoState.Conflict)
            {
                ShowLocalizedDialog(
                    Strings.F("w4.ifeo_conflict_msg", RegistryManager.FormatIfeoConflictDetail(_diag)),
                    Strings.T("w4.ifeo_conflict_title"),
                    false,
                    SystemIcons.Information);
                return;
            }

            _operationRunning = true;
            _btnApplyIfeo.Enabled = false;
            _btnCancel.Enabled = false;

            string selfExe = Process.GetCurrentProcess().MainModule.FileName;
            string currentLang = Strings.CurrentLanguage;
            System.Threading.Thread worker = new System.Threading.Thread(delegate()
            {
                int exitCode = -1;
                bool canceled = false;
                try
                {
                    ProcessStartInfo psi = new ProcessStartInfo();
                    psi.FileName = selfExe;
                    psi.Arguments = "/ifeo-apply /lang " + currentLang;
                    psi.UseShellExecute = true;
                    psi.Verb = "runas";
                    Process proc = Process.Start(psi);
                    if (proc != null)
                    {
                        proc.WaitForExit();
                        exitCode = proc.ExitCode;
                    }
                }
                catch
                {
                    canceled = true;
                }

                SafeInvoke(delegate
                {
                    _operationRunning = false;
                    _btnApplyIfeo.Enabled = true;
                    _btnCancel.Enabled = true;

                    if (canceled)
                    {
                        AppendLog(_txtInstallLog, Strings.T("w4.ifeo_canceled"));
                    }
                    else if (exitCode == 0)
                    {
                        _diag = RegistryManager.Diagnose();
                        UpdateInstallResultCards();
                        AppendLog(_txtInstallLog, Strings.T("w4.ifeo_ok_log"));
                        ShowLocalizedDialog(Strings.T("w4.ifeo_ok_msg"), Strings.T("uninstall.info_title"), false, SystemIcons.Information);
                    }
                    else if (exitCode == 6)
                    {
                        ShowLocalizedDialog(Strings.T("w4.ifeo_conflict_code6"), Strings.T("uninstall.info_title"), false, SystemIcons.Information);
                    }
                    else
                    {
                        ShowLocalizedDialog(Strings.F("w4.ifeo_fail_msg", exitCode), Strings.T("uninstall.info_title"), false, SystemIcons.Warning);
                    }
                });
            });
            worker.IsBackground = true;
            worker.Start();
        }

        private void UpdateFinishLabels()
        {
            string target = GetFriendlyTargetBrowserName();
            if (_diag.ProtocolRedirectActive)
            {
                _lblFinishStatus.Text = Strings.F("w5.status_ok", target);
                _lblFinishStatus.ForeColor = Color.FromArgb(24, 96, 48);
            }
            else
            {
                _lblFinishStatus.Text = Strings.T("w5.status_pending");
                _lblFinishStatus.ForeColor = WarnText;
            }

            _lblTestExpect.Text = Strings.F("w5.test_expect", target);
        }

        private void OnRunTestClick(object sender, EventArgs e)
        {
            _diag = RegistryManager.Diagnose();
            UpdateFinishLabels();

            if (!_diag.ProtocolRedirectActive)
            {
                if (_diag.EdgeRemovedLockout)
                {
                    ShowLocalizedDialog(
                        Strings.T("w5.test_edge_removed_lockout"),
                        Strings.T("w5.test_fail_title"),
                        false,
                        SystemIcons.Information);
                    return;
                }
                DialogResult openNow = ShowLocalizedDialog(
                    Strings.T("w5.test_not_connected"),
                    Strings.T("w5.test_fail_title"),
                    true,
                    SystemIcons.Information);
                if (openNow == DialogResult.Yes)
                {
                    _installDone = true;
                    ShowPage(WizardPage.InstallAndVerify);
                    UpdateInstallResultCards();
                    OnOpenDefaultApps(this, EventArgs.Empty);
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
                ShowLocalizedDialog(
                    Strings.F("w5.test_fail", FormatExceptionForUser(ex)),
                    Strings.T("w5.test_fail_title"),
                    false,
                    SystemIcons.Information);
            }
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

            // Use explicit DPI ratio so we NEVER double-scale measured height at 125%/150%/200% DPI.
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
                    Image img = pbIcon.Image;
                    pbIcon.Image = null;
                    img.Dispose();
                }
                dlgFont.Dispose();
            };
            return dlg;
        }

        private void ExecuteUninstall()
        {
            _uninstallDone = false;
            _uninstallExitCode = 0;
            _operationRunning = true;
            _btnNext.Enabled = false;
            _txtUninstallLog.Clear();
            _lblUninstallTitle.Text = Strings.T("uninst.heading_running");
            _pbUninstall.Value = 25;

            System.Threading.Thread worker = new System.Threading.Thread(delegate()
            {
                int code = SetupEngine.Uninstall(false, delegate(string msg)
                {
                    SafeInvoke(delegate { AppendLog(_txtUninstallLog, msg); });
                });

                SafeInvoke(delegate
                {
                    _operationRunning = false;
                    _uninstallExitCode = code;
                    if (code == 0)
                    {
                        _pbUninstall.Value = 100;
                        _lblUninstallTitle.Text = Strings.T("uninst.heading_done");
                        _uninstallDone = true;
                        _btnNext.Enabled = true;
                    }
                    else
                    {
                        _pbUninstall.Value = 0;
                        _lblUninstallTitle.Text = Strings.T("uninst.heading_fail");
                        AppendLog(_txtUninstallLog, Strings.F("uninst.fail_log", code));
                        _btnNext.Enabled = true;
                    }
                });
            });
            worker.IsBackground = true;
            worker.Start();
        }

        private string GetFriendlyTargetBrowserName()
        {
            string resolvedExe = BrowserResolver.ResolveTargetExe(_config);
            if (!string.IsNullOrEmpty(resolvedExe))
            {
                return BrowserResolver.GetFriendlyNameForPath(resolvedExe);
            }

            if (_diag.DefaultBrowser != null && !_diag.DefaultBrowser.IsEdge && !string.IsNullOrEmpty(_diag.DefaultBrowser.DisplayName))
            {
                return _diag.DefaultBrowser.DisplayName;
            }

            if (_browsers.Count > 0)
            {
                return _browsers[0].DisplayName;
            }

            return Strings.T("browser.default_fallback");
        }

        private void SafeInvoke(Action action)
        {
            if (IsDisposed || !IsHandleCreated)
            {
                return;
            }
            try
            {
                BeginInvoke(action);
            }
            catch
            {
            }
        }

        private Label MakeLabel(string text, int x, int y, int w, int h, Color color)
        {
            Label lbl = new Label();
            lbl.UseMnemonic = false;
            lbl.AutoSize = false;
            lbl.Text = text;
            lbl.ForeColor = color;
            lbl.Bounds = new Rectangle(x, y, w, h);
            return lbl;
        }

        private Label AddHeading(Control parent, string text, int x, int y, int w)
        {
            Label lbl = MakeLabel(text, x, y, w, 32, TextPrimary);
            lbl.Font = new Font("Malgun Gothic", 13.5f, FontStyle.Bold, GraphicsUnit.Point);
            parent.Controls.Add(lbl);
            return lbl;
        }

        private Label AddBody(Control parent, string text, int x, int y, int w, int h, Color color)
        {
            Label lbl = MakeLabel(text, x, y, w, h, color);
            parent.Controls.Add(lbl);
            return lbl;
        }

        private void AddStatusRow(Control parent, int y, out Label lblKey, out Label lblVal)
        {
            lblKey = MakeLabel("", 18, y, 140, 38, TextMuted);
            lblKey.Font = new Font("Malgun Gothic", 9.2f, FontStyle.Bold, GraphicsUnit.Point);
            parent.Controls.Add(lblKey);

            lblVal = MakeLabel("", 164, y, 366, 44, TextPrimary);
            parent.Controls.Add(lblVal);
        }

        private Panel MakeCard(int x, int y, int w, int h, Color bg, Color border)
        {
            Panel card = new Panel();
            card.Bounds = new Rectangle(x, y, w, h);
            card.BackColor = bg;
            card.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen pen = new Pen(border, 1))
                {
                    e.Graphics.DrawRectangle(pen, 0, 0, card.Width - 1, card.Height - 1);
                }
            };
            return card;
        }

        private Button MakeButton(string text, int x, int y, int w, int h, bool primary)
        {
            Button btn = new Button();
            btn.UseMnemonic = false;
            btn.Text = text;
            btn.Bounds = new Rectangle(x, y, w, h);
            btn.FlatStyle = FlatStyle.Flat;
            if (primary)
            {
                btn.BackColor = AccentBlue;
                btn.ForeColor = Color.White;
                btn.FlatAppearance.BorderSize = 0;
            }
            else
            {
                btn.BackColor = Color.White;
                btn.ForeColor = TextPrimary;
                btn.FlatAppearance.BorderColor = BorderGray;
                btn.FlatAppearance.BorderSize = 1;
            }
            return btn;
        }

        private static void AppendLog(TextBox box, string line)
        {
            if (box.TextLength > 0)
            {
                box.AppendText(Environment.NewLine);
            }
            box.AppendText("• " + line);
        }

#if UI_QA
        public void QaSetLanguage(string lang)
        {
            _suppressLangEvent = true;
            Strings.CurrentLanguage = lang;
            _config.Language = lang;
            _cbLang.SelectedIndex = string.Equals(lang, "ko", StringComparison.OrdinalIgnoreCase) ? 1 : 0;
            _suppressLangEvent = false;
            ApplyLanguage();
        }

        public void QaShowScreen(string screenName)
        {
            if (screenName == "welcome")
            {
                ShowPage(WizardPage.Welcome);
            }
            else if (screenName == "browser")
            {
                _holoExpanded = true;
                _holoPanel.Visible = true;
                UpdateHoloToggleText();
                ShowPage(WizardPage.BrowserSelect);
            }
            else if (screenName == "summary")
            {
                UpdateSummaryLabels();
                ShowPage(WizardPage.Summary);
            }
            else if (screenName == "install_auto")
            {
                _installDone = true;
                _pbInstall.Value = 100;
                _txtInstallLog.Text = "• " + Strings.T("eng.saving_files") + Environment.NewLine + "• " + Strings.T("eng.done_auto");
                _pnlManualGuide.Visible = false;
                _pnlAdvancedIfeo.Visible = false;
                _diag.ProtocolPointsToUs = true;
                _diag.ProtocolRedirectActive = true;
                _lblAutoSuccessText.Text = Strings.F("w4.ok_body", GetFriendlyTargetBrowserName());
                _pnlAutoSuccess.Visible = true;
                ShowPage(WizardPage.InstallAndVerify);
            }
            else if (screenName == "install_manual")
            {
                _installDone = true;
                _pbInstall.Value = 100;
                _txtInstallLog.Text = "• " + Strings.T("eng.saving_files") + Environment.NewLine + "• " + Strings.T("eng.done_manual");
                _pnlAutoSuccess.Visible = false;
                _pnlLockoutCard.Visible = false;
                _pnlManualGuide.Visible = true;
                _pnlAdvancedIfeo.Visible = true;
                _ifeoExpanded = true;
                _pnlIfeoBody.Visible = true;
                UpdateIfeoToggleText();
                ShowPage(WizardPage.InstallAndVerify);
            }
            else if (screenName == "install_lockout")
            {
                _installDone = true;
                _pbInstall.Value = 100;
                _txtInstallLog.Text = "• " + Strings.T("eng.saving_files") + Environment.NewLine + "• " + Strings.T("eng.done_manual");
                _pnlAutoSuccess.Visible = false;
                _pnlManualGuide.Visible = false;
                _pnlAdvancedIfeo.Visible = false;
                _lblLockoutTitle.Text = Strings.T("w4.lockout_title");
                _lblLockoutBody.Text = Strings.F("w4.lockout_body", GetFriendlyTargetBrowserName());
                _pnlLockoutCard.Visible = true;
                ShowPage(WizardPage.InstallAndVerify);
            }
            else if (screenName == "finish")
            {
                _diag.ProtocolPointsToUs = true;
                _diag.ProtocolRedirectActive = true;
                ShowPage(WizardPage.Finish);
                _diag.ProtocolPointsToUs = true;
                _diag.ProtocolRedirectActive = true;
                UpdateFinishLabels();
            }
            else if (screenName == "maintenance")
            {
                ShowPage(WizardPage.Maintenance);
            }
            else if (screenName == "uninstall")
            {
                _uninstallDone = true;
                _pbUninstall.Value = 100;
                _lblUninstallTitle.Text = Strings.T("uninst.heading_done");
                _txtUninstallLog.Text = "• " + Strings.T("eng.unregistering") + Environment.NewLine + "• " + Strings.T("eng.removed_all");
                ShowPage(WizardPage.UninstallProgress);
            }
        }

        public Panel QaFooter { get { return _footer; } }
        public FlowLayoutPanel QaFooterButtons { get { return _footerButtons; } }
        public void QaSanitizeWelcomeForDocs()
        {
            _diag.EdgeInstalled = false;
            _diag.ProtocolPointsToUs = false;
            _diag.ProtocolRedirectActive = false;
            _diag.NeedsDefaultAppsConfirmation = false;
            _diag.IfeoStatus = IfeoState.None;
            _diag.IfeoConflictDetail = string.Empty;
            _diag.IfeoConflictErrorType = string.Empty;
            ApplyLanguage();
        }
        public Form QaCreateSampleDialog(string messageKey, string titleKey, bool isQuestion)
        {
            return CreateLocalizedDialog(Strings.T(messageKey), Strings.T(titleKey), isQuestion, SystemIcons.Information);
        }
#endif
    }
}
