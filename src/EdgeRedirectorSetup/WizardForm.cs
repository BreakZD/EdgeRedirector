using System;
using System.Collections.Generic;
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
        private int _uninstallExitCode;

        private Font _stepFontActive;
        private Font _stepFontDone;
        private Font _stepFontPending;

        // Chrome layout
        private Panel _sidebar;
        private Label _lblSubBrand;
        private Label _lblLangTitle;
        private ComboBox _cbLang;
        private Label[] _stepLabels;
        private Label _lblSidebarNote;
        private Panel _contentHost;
        private Panel _footer;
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

            InitializeChrome();
            BuildAllPages();

            _pollTimer = new Timer();
            _pollTimer.Interval = 1500;
            _pollTimer.Tick += OnPollAssociation;

            _stepFontActive = new Font("Malgun Gothic", 9.4f, FontStyle.Bold, GraphicsUnit.Point);
            _stepFontDone = new Font("Malgun Gothic", 9.1f, FontStyle.Regular, GraphicsUnit.Point);
            _stepFontPending = new Font("Malgun Gothic", 9.1f, FontStyle.Regular, GraphicsUnit.Point);

            ApplyLanguage();

            if (_forceUninstallMode)
            {
                if (_diag.IsInstalled)
                {
                    ShowPage(WizardPage.Maintenance);
                }
                else
                {
                    MessageBox.Show(
                        Strings.T("uninstall.not_installed"),
                        Strings.T("uninstall.info_title"),
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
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
            Font = new Font("Malgun Gothic", 9.5f, FontStyle.Regular, GraphicsUnit.Point);
            BackColor = Color.White;
            ForeColor = TextPrimary;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96F, 96F);
            ClientSize = new Size(780, 540);

            // Left sidebar
            _sidebar = new Panel();
            _sidebar.Dock = DockStyle.Left;
            _sidebar.Width = 208;
            _sidebar.BackColor = SidebarBg;

            Label brand = new Label();
            brand.Text = "EdgeRedirector";
            brand.Font = new Font("Malgun Gothic", 12.5f, FontStyle.Bold, GraphicsUnit.Point);
            brand.ForeColor = AccentBlue;
            brand.AutoSize = false;
            brand.Bounds = new Rectangle(18, 20, 174, 28);
            _sidebar.Controls.Add(brand);

            _lblSubBrand = new Label();
            _lblSubBrand.Font = new Font("Malgun Gothic", 8.5f, FontStyle.Regular, GraphicsUnit.Point);
            _lblSubBrand.ForeColor = TextMuted;
            _lblSubBrand.AutoSize = false;
            _lblSubBrand.Bounds = new Rectangle(18, 50, 174, 38);
            _sidebar.Controls.Add(_lblSubBrand);

            Panel sep = new Panel();
            sep.BackColor = BorderGray;
            sep.Bounds = new Rectangle(18, 94, 172, 1);
            _sidebar.Controls.Add(sep);

            // Language switcher (English default, Korean selectable)
            _lblLangTitle = new Label();
            _lblLangTitle.Font = new Font("Malgun Gothic", 8.2f, FontStyle.Bold, GraphicsUnit.Point);
            _lblLangTitle.ForeColor = TextMuted;
            _lblLangTitle.AutoSize = false;
            _lblLangTitle.Bounds = new Rectangle(18, 106, 172, 18);
            _sidebar.Controls.Add(_lblLangTitle);

            _cbLang = new ComboBox();
            _cbLang.DropDownStyle = ComboBoxStyle.DropDownList;
            _cbLang.Font = new Font("Malgun Gothic", 9f, FontStyle.Regular, GraphicsUnit.Point);
            _cbLang.Items.Add("English");
            _cbLang.Items.Add("한국어");
            _cbLang.Bounds = new Rectangle(18, 126, 172, 26);
            _suppressLangEvent = true;
            _cbLang.SelectedIndex = string.Equals(Strings.CurrentLanguage, "ko", StringComparison.OrdinalIgnoreCase) ? 1 : 0;
            _suppressLangEvent = false;
            _cbLang.SelectedIndexChanged += OnLanguageChanged;
            _sidebar.Controls.Add(_cbLang);

            Panel sep2 = new Panel();
            sep2.BackColor = BorderGray;
            sep2.Bounds = new Rectangle(18, 164, 172, 1);
            _sidebar.Controls.Add(sep2);

            _stepLabels = new Label[5];
            for (int i = 0; i < _stepLabels.Length; i++)
            {
                Label lbl = new Label();
                lbl.AutoSize = false;
                lbl.Bounds = new Rectangle(18, 180 + (i * 38), 174, 28);
                lbl.TextAlign = ContentAlignment.MiddleLeft;
                lbl.ForeColor = TextMuted;
                _stepLabels[i] = lbl;
                _sidebar.Controls.Add(lbl);
            }

            _lblSidebarNote = new Label();
            _lblSidebarNote.Font = new Font("Malgun Gothic", 8.2f, FontStyle.Regular, GraphicsUnit.Point);
            _lblSidebarNote.ForeColor = TextMuted;
            _lblSidebarNote.AutoSize = false;
            _lblSidebarNote.Bounds = new Rectangle(18, 422, 174, 48);
            _sidebar.Controls.Add(_lblSidebarNote);

            // Bottom footer bar
            _footer = new Panel();
            _footer.Dock = DockStyle.Bottom;
            _footer.Height = 60;
            _footer.BackColor = Color.FromArgb(248, 249, 251);

            Panel footerLine = new Panel();
            footerLine.Dock = DockStyle.Top;
            footerLine.Height = 1;
            footerLine.BackColor = BorderGray;
            _footer.Controls.Add(footerLine);

            _btnBack = MakeButton("", 434, 14, 96, 33, false);
            _btnBack.Click += OnBackClick;

            _btnNext = MakeButton("", 540, 14, 120, 33, true);
            _btnNext.Click += OnNextClick;

            _btnCancel = MakeButton("", 670, 14, 92, 33, false);
            _btnCancel.Click += delegate { Close(); };

            _footer.Controls.Add(_btnBack);
            _footer.Controls.Add(_btnNext);
            _footer.Controls.Add(_btnCancel);

            // Right content host
            _contentHost = new Panel();
            _contentHost.Dock = DockStyle.Fill;
            _contentHost.BackColor = Color.White;

            Controls.Add(_contentHost);
            Controls.Add(_footer);
            Controls.Add(_sidebar);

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
                pages[i].Dock = DockStyle.Fill;
                pages[i].Visible = false;
                _contentHost.Controls.Add(pages[i]);
            }
        }

        private Panel BuildWelcomePage()
        {
            Panel p = new Panel();
            _lblW1Heading = AddHeading(p, "", 28, 22, 516);
            _lblW1Body = AddBody(p, "", 28, 56, 516, 70, TextPrimary);

            Panel box = MakeCard(28, 134, 516, 238, Color.FromArgb(248, 250, 253), BorderGray);

            _lblW1CardTitle = new Label();
            _lblW1CardTitle.Font = new Font("Malgun Gothic", 10f, FontStyle.Bold, GraphicsUnit.Point);
            _lblW1CardTitle.Bounds = new Rectangle(18, 14, 480, 24);
            box.Controls.Add(_lblW1CardTitle);

            AddStatusRow(box, 52, out _lblW1RowBrowserKey, out _lblW1RowBrowserVal);
            AddStatusRow(box, 96, out _lblW1RowEdgeKey, out _lblW1RowEdgeVal);
            AddStatusRow(box, 140, out _lblW1RowLinkKey, out _lblW1RowLinkVal);
            AddStatusRow(box, 184, out _lblW1RowConflictKey, out _lblW1RowConflictVal);

            p.Controls.Add(box);
            _lblW1Footer = AddBody(p, "", 28, 392, 516, 46, TextMuted);
            return p;
        }

        private Panel BuildBrowserPage()
        {
            Panel p = new Panel();
            _lblW2Heading = AddHeading(p, "", 28, 22, 516);
            _lblW2Body = AddBody(p, "", 28, 58, 516, 36, TextPrimary);

            _rbAuto = new RadioButton();
            _rbAuto.Font = new Font("Malgun Gothic", 10f, FontStyle.Bold, GraphicsUnit.Point);
            _rbAuto.Bounds = new Rectangle(30, 108, 500, 28);
            _rbAuto.Checked = !string.Equals(_config.Mode, "custom", StringComparison.OrdinalIgnoreCase);
            _rbAuto.CheckedChanged += OnBrowserModeChanged;
            p.Controls.Add(_rbAuto);

            _lblW2AutoDesc = AddBody(p, "", 52, 138, 488, 44, TextMuted);

            _rbCustom = new RadioButton();
            _rbCustom.Font = new Font("Malgun Gothic", 10f, FontStyle.Bold, GraphicsUnit.Point);
            _rbCustom.Bounds = new Rectangle(30, 196, 500, 28);
            _rbCustom.Checked = string.Equals(_config.Mode, "custom", StringComparison.OrdinalIgnoreCase);
            _rbCustom.CheckedChanged += OnBrowserModeChanged;
            p.Controls.Add(_rbCustom);

            _cbBrowsers = new ComboBox();
            _cbBrowsers.DropDownStyle = ComboBoxStyle.DropDownList;
            _cbBrowsers.Bounds = new Rectangle(52, 230, 380, 28);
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

            _btnBrowse = MakeButton("", 442, 228, 100, 30, false);
            _btnBrowse.Click += OnBrowseBrowser;
            p.Controls.Add(_btnBrowse);

            _lblBrowserHint = new Label();
            _lblBrowserHint.Bounds = new Rectangle(52, 268, 490, 44);
            _lblBrowserHint.Font = new Font("Malgun Gothic", 8.8f, FontStyle.Regular, GraphicsUnit.Point);
            _lblBrowserHint.ForeColor = WarnText;
            p.Controls.Add(_lblBrowserHint);

            _btnHoloToggle = new Button();
            _btnHoloToggle.FlatStyle = FlatStyle.Flat;
            _btnHoloToggle.FlatAppearance.BorderSize = 0;
            _btnHoloToggle.ForeColor = TextMuted;
            _btnHoloToggle.TextAlign = ContentAlignment.MiddleLeft;
            _btnHoloToggle.Bounds = new Rectangle(28, 328, 460, 26);
            _btnHoloToggle.Cursor = Cursors.Hand;
            _btnHoloToggle.Click += delegate
            {
                _holoPanel.Visible = !_holoPanel.Visible;
                UpdateHoloToggleText();
            };
            p.Controls.Add(_btnHoloToggle);

            _holoPanel = MakeCard(30, 358, 512, 58, Color.FromArgb(248, 250, 253), BorderGray);
            _holoPanel.Visible = false;
            _chkHolo = new CheckBox();
            _chkHolo.Checked = _config.HandleHolographic;
            _chkHolo.Bounds = new Rectangle(14, 16, 482, 26);
            _holoPanel.Controls.Add(_chkHolo);
            p.Controls.Add(_holoPanel);

            OnBrowserModeChanged(this, EventArgs.Empty);
            return p;
        }

        private Panel BuildSummaryPage()
        {
            Panel p = new Panel();
            _lblW3Heading = AddHeading(p, "", 28, 22, 516);

            Panel changeCard = MakeCard(28, 66, 516, 142, Color.FromArgb(248, 250, 253), BorderGray);
            _lblW3ChangeTitle = new Label();
            _lblW3ChangeTitle.Font = new Font("Malgun Gothic", 10f, FontStyle.Bold, GraphicsUnit.Point);
            _lblW3ChangeTitle.Bounds = new Rectangle(18, 14, 480, 24);
            changeCard.Controls.Add(_lblW3ChangeTitle);

            _lblW3Change1 = new Label();
            _lblW3Change1.Bounds = new Rectangle(22, 46, 476, 24);
            changeCard.Controls.Add(_lblW3Change1);

            _lblW3Change2 = new Label();
            _lblW3Change2.Bounds = new Rectangle(22, 74, 476, 24);
            changeCard.Controls.Add(_lblW3Change2);

            _lblSummaryBrowser = new Label();
            _lblSummaryBrowser.ForeColor = AccentBlue;
            _lblSummaryBrowser.Font = new Font("Malgun Gothic", 9.2f, FontStyle.Bold, GraphicsUnit.Point);
            _lblSummaryBrowser.Bounds = new Rectangle(22, 104, 476, 24);
            changeCard.Controls.Add(_lblSummaryBrowser);

            p.Controls.Add(changeCard);

            _lblSummaryHolo = new Label();
            _lblSummaryHolo.ForeColor = TextMuted;
            _lblSummaryHolo.Font = new Font("Malgun Gothic", 8.6f, FontStyle.Regular, GraphicsUnit.Point);
            _lblSummaryHolo.Bounds = new Rectangle(30, 218, 512, 22);
            p.Controls.Add(_lblSummaryHolo);

            Panel safeCard = MakeCard(28, 250, 516, 126, SuccessBg, SuccessBorder);
            _lblW3SafeTitle = new Label();
            _lblW3SafeTitle.Font = new Font("Malgun Gothic", 9.8f, FontStyle.Bold, GraphicsUnit.Point);
            _lblW3SafeTitle.ForeColor = Color.FromArgb(24, 96, 48);
            _lblW3SafeTitle.Bounds = new Rectangle(18, 14, 480, 24);
            safeCard.Controls.Add(_lblW3SafeTitle);

            _lblW3SafeBody = new Label();
            _lblW3SafeBody.Bounds = new Rectangle(18, 42, 482, 74);
            _lblW3SafeBody.ForeColor = Color.FromArgb(30, 66, 40);
            safeCard.Controls.Add(_lblW3SafeBody);
            p.Controls.Add(safeCard);

            _lblW3Footer = AddBody(p, "", 28, 396, 516, 28, TextMuted);
            return p;
        }

        private Panel BuildInstallPage()
        {
            Panel p = new Panel();
            _lblW4Heading = AddHeading(p, "", 28, 20, 516);

            _pbInstall = new ProgressBar();
            _pbInstall.Bounds = new Rectangle(28, 54, 516, 16);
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
            _txtInstallLog.Bounds = new Rectangle(28, 80, 516, 76);
            p.Controls.Add(_txtInstallLog);

            // Auto-success card
            _pnlAutoSuccess = MakeCard(28, 170, 516, 134, SuccessBg, SuccessBorder);
            _pnlAutoSuccess.Visible = false;
            _lblOkTitle = new Label();
            _lblOkTitle.Font = new Font("Malgun Gothic", 11f, FontStyle.Bold, GraphicsUnit.Point);
            _lblOkTitle.ForeColor = Color.FromArgb(24, 96, 48);
            _lblOkTitle.Bounds = new Rectangle(20, 18, 476, 26);
            _pnlAutoSuccess.Controls.Add(_lblOkTitle);

            _lblAutoSuccessText = new Label();
            _lblAutoSuccessText.Font = new Font("Malgun Gothic", 9.6f, FontStyle.Regular, GraphicsUnit.Point);
            _lblAutoSuccessText.ForeColor = Color.FromArgb(30, 66, 40);
            _lblAutoSuccessText.Bounds = new Rectangle(20, 50, 476, 66);
            _pnlAutoSuccess.Controls.Add(_lblAutoSuccessText);
            p.Controls.Add(_pnlAutoSuccess);

            // Guided Default Apps fallback card
            _pnlManualGuide = MakeCard(28, 166, 516, 214, InfoBg, InfoBorder);
            _pnlManualGuide.Visible = false;
            _lblManualTitle = new Label();
            _lblManualTitle.Font = new Font("Malgun Gothic", 10f, FontStyle.Bold, GraphicsUnit.Point);
            _lblManualTitle.ForeColor = WarnText;
            _lblManualTitle.Bounds = new Rectangle(18, 12, 480, 24);
            _pnlManualGuide.Controls.Add(_lblManualTitle);

            _lblManualSub = new Label();
            _lblManualSub.Font = new Font("Malgun Gothic", 8.8f, FontStyle.Regular, GraphicsUnit.Point);
            _lblManualSub.ForeColor = TextPrimary;
            _lblManualSub.Bounds = new Rectangle(18, 36, 480, 22);
            _pnlManualGuide.Controls.Add(_lblManualSub);

            _btnOpenDefaultApps = MakeButton("", 18, 62, 236, 34, true);
            _btnOpenDefaultApps.Click += OnOpenDefaultApps;
            _pnlManualGuide.Controls.Add(_btnOpenDefaultApps);

            _lblManualStatus = new Label();
            _lblManualStatus.Font = new Font("Malgun Gothic", 8.5f, FontStyle.Regular, GraphicsUnit.Point);
            _lblManualStatus.ForeColor = TextMuted;
            _lblManualStatus.Bounds = new Rectangle(262, 62, 238, 36);
            _pnlManualGuide.Controls.Add(_lblManualStatus);

            _lblStep1 = new Label();
            _lblStep1.Bounds = new Rectangle(18, 108, 404, 24);
            _pnlManualGuide.Controls.Add(_lblStep1);

            _btnCopyAppName = MakeButton("", 428, 104, 70, 26, false);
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

            _lblStep2 = new Label();
            _lblStep2.Bounds = new Rectangle(18, 136, 480, 24);
            _pnlManualGuide.Controls.Add(_lblStep2);

            _lblStep3 = new Label();
            _lblStep3.Bounds = new Rectangle(18, 162, 480, 24);
            _pnlManualGuide.Controls.Add(_lblStep3);

            _lblManualHint = new Label();
            _lblManualHint.Font = new Font("Malgun Gothic", 8.4f, FontStyle.Regular, GraphicsUnit.Point);
            _lblManualHint.ForeColor = TextMuted;
            _lblManualHint.Bounds = new Rectangle(18, 188, 480, 20);
            _pnlManualGuide.Controls.Add(_lblManualHint);
            p.Controls.Add(_pnlManualGuide);

            // Optional collapsible advanced IFEO section (shown ONLY when Edge is installed)
            _pnlAdvancedIfeo = new Panel();
            _pnlAdvancedIfeo.Bounds = new Rectangle(28, 386, 516, 78);
            _pnlAdvancedIfeo.Visible = false;

            _btnIfeoToggle = new Button();
            _btnIfeoToggle.FlatStyle = FlatStyle.Flat;
            _btnIfeoToggle.FlatAppearance.BorderSize = 0;
            _btnIfeoToggle.ForeColor = TextMuted;
            _btnIfeoToggle.TextAlign = ContentAlignment.MiddleLeft;
            _btnIfeoToggle.Bounds = new Rectangle(0, 0, 420, 24);
            _btnIfeoToggle.Cursor = Cursors.Hand;
            _btnIfeoToggle.Click += delegate
            {
                _pnlIfeoBody.Visible = !_pnlIfeoBody.Visible;
                UpdateIfeoToggleText();
            };
            _pnlAdvancedIfeo.Controls.Add(_btnIfeoToggle);

            _pnlIfeoBody = new Panel();
            _pnlIfeoBody.Bounds = new Rectangle(0, 26, 516, 48);
            _pnlIfeoBody.Visible = false;

            _lblIfeoDesc = new Label();
            _lblIfeoDesc.Font = new Font("Malgun Gothic", 8.2f, FontStyle.Regular, GraphicsUnit.Point);
            _lblIfeoDesc.ForeColor = TextMuted;
            _lblIfeoDesc.Bounds = new Rectangle(4, 6, 344, 38);
            _pnlIfeoBody.Controls.Add(_lblIfeoDesc);

            _btnApplyIfeo = MakeButton("", 356, 6, 158, 32, false);
            _btnApplyIfeo.Click += OnApplyIfeoClick;
            _pnlIfeoBody.Controls.Add(_btnApplyIfeo);

            _pnlAdvancedIfeo.Controls.Add(_pnlIfeoBody);
            p.Controls.Add(_pnlAdvancedIfeo);

            return p;
        }

        private Panel BuildFinishPage()
        {
            Panel p = new Panel();
            _lblW5Heading = AddHeading(p, "", 28, 22, 516);

            _lblFinishStatus = new Label();
            _lblFinishStatus.Font = new Font("Malgun Gothic", 9.6f, FontStyle.Regular, GraphicsUnit.Point);
            _lblFinishStatus.Bounds = new Rectangle(28, 60, 516, 46);
            p.Controls.Add(_lblFinishStatus);

            Panel testCard = MakeCard(28, 120, 516, 174, Color.FromArgb(248, 250, 253), BorderGray);
            _lblW5TestTitle = new Label();
            _lblW5TestTitle.Font = new Font("Malgun Gothic", 10f, FontStyle.Bold, GraphicsUnit.Point);
            _lblW5TestTitle.Bounds = new Rectangle(20, 14, 476, 24);
            testCard.Controls.Add(_lblW5TestTitle);

            _btnRunTest = MakeButton("", 20, 46, 300, 38, true);
            _btnRunTest.Click += OnRunTestClick;
            testCard.Controls.Add(_btnRunTest);

            _lblTestExpect = new Label();
            _lblTestExpect.Bounds = new Rectangle(20, 96, 476, 66);
            _lblTestExpect.ForeColor = TextPrimary;
            testCard.Controls.Add(_lblTestExpect);
            p.Controls.Add(testCard);

            Panel removeCard = MakeCard(28, 314, 516, 80, Color.FromArgb(248, 249, 251), BorderGray);
            _lblW5RemoveTitle = new Label();
            _lblW5RemoveTitle.Font = new Font("Malgun Gothic", 9.4f, FontStyle.Bold, GraphicsUnit.Point);
            _lblW5RemoveTitle.Bounds = new Rectangle(18, 12, 480, 22);
            removeCard.Controls.Add(_lblW5RemoveTitle);

            _lblW5RemovePath = new Label();
            _lblW5RemovePath.ForeColor = TextMuted;
            _lblW5RemovePath.Bounds = new Rectangle(18, 38, 480, 28);
            removeCard.Controls.Add(_lblW5RemovePath);
            p.Controls.Add(removeCard);

            _lblW5Footer = AddBody(p, "", 28, 412, 516, 28, TextMuted);
            return p;
        }

        private Panel BuildMaintenancePage()
        {
            Panel p = new Panel();
            _lblMaintHeading = AddHeading(p, "", 28, 24, 516);
            _lblMaintSub = AddBody(p, "", 28, 60, 516, 28, TextMuted);

            Panel repairCard = MakeCard(28, 108, 516, 94, Color.FromArgb(248, 250, 253), BorderGray);
            _btnMaintRepair = MakeButton("", 20, 24, 244, 42, !_forceUninstallMode);
            _btnMaintRepair.Click += delegate
            {
                _installDone = false;
                ShowPage(WizardPage.BrowserSelect);
            };
            repairCard.Controls.Add(_btnMaintRepair);

            _lblMaintRepairDesc = new Label();
            _lblMaintRepairDesc.ForeColor = TextMuted;
            _lblMaintRepairDesc.Bounds = new Rectangle(276, 22, 224, 52);
            repairCard.Controls.Add(_lblMaintRepairDesc);
            p.Controls.Add(repairCard);

            Panel removeCard = MakeCard(28, 224, 516, 104, Color.FromArgb(255, 245, 245), Color.FromArgb(214, 150, 150));
            _btnMaintRemove = MakeButton("", 20, 28, 244, 42, _forceUninstallMode);
            _btnMaintRemove.Click += delegate
            {
                DialogResult ans = MessageBox.Show(
                    Strings.T("maint.confirm_msg"),
                    Strings.T("maint.confirm_title"),
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);
                if (ans == DialogResult.Yes)
                {
                    ShowPage(WizardPage.UninstallProgress);
                    ExecuteUninstall();
                }
            };
            removeCard.Controls.Add(_btnMaintRemove);

            _lblMaintRemoveDesc = new Label();
            _lblMaintRemoveDesc.ForeColor = Color.FromArgb(120, 48, 48);
            _lblMaintRemoveDesc.Bounds = new Rectangle(276, 26, 224, 52);
            removeCard.Controls.Add(_lblMaintRemoveDesc);
            p.Controls.Add(removeCard);

            return p;
        }

        private Panel BuildUninstallPage()
        {
            Panel p = new Panel();
            _lblUninstallTitle = AddHeading(p, "", 28, 24, 516);

            _pbUninstall = new ProgressBar();
            _pbUninstall.Bounds = new Rectangle(28, 66, 516, 18);
            _pbUninstall.Minimum = 0;
            _pbUninstall.Maximum = 100;
            p.Controls.Add(_pbUninstall);

            _txtUninstallLog = new TextBox();
            _txtUninstallLog.Multiline = true;
            _txtUninstallLog.ReadOnly = true;
            _txtUninstallLog.ScrollBars = ScrollBars.Vertical;
            _txtUninstallLog.BackColor = Color.FromArgb(248, 250, 253);
            _txtUninstallLog.Bounds = new Rectangle(28, 100, 516, 228);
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
            _lblW1RowLinkVal.Text = _diag.ProtocolPointsToUs
                ? Strings.T("w1.link.connected")
                : (_diag.EdgeInstalled ? Strings.T("w1.link.edge") : Strings.T("w1.link.none"));
            _lblW1RowLinkVal.ForeColor = _diag.ProtocolPointsToUs ? SuccessBorder : AccentBlue;
            _lblW1RowConflictVal.Text = (_diag.IfeoStatus == IfeoState.Conflict)
                ? Strings.F("w1.conflict.yes", _diag.IfeoConflictDetail)
                : Strings.T("w1.conflict.no");
            _lblW1RowConflictVal.ForeColor = (_diag.IfeoStatus == IfeoState.Conflict) ? WarnText : TextPrimary;
            _lblW1Footer.Text = Strings.T("w1.footer");

            // Browser select
            _lblW2Heading.Text = Strings.T("w2.heading");
            _lblW2Body.Text = Strings.T("w2.body");
            _rbAuto.Text = Strings.T("w2.auto_title");
            if (_diag.DefaultBrowser != null && !_diag.DefaultBrowser.IsEdge && !string.IsNullOrEmpty(_diag.DefaultBrowser.DisplayName))
            {
                _lblW2AutoDesc.Text = Strings.F("w2.auto_desc_with_name", _diag.DefaultBrowser.DisplayName);
            }
            else
            {
                _lblW2AutoDesc.Text = Strings.T("w2.auto_desc_plain");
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

            // Footer buttons for current page
            UpdateFooterButtons(_currentPage);
        }

        private void UpdateHoloToggleText()
        {
            _btnHoloToggle.Text = Strings.T(_holoPanel.Visible ? "w2.holo_toggle_hide" : "w2.holo_toggle_show");
        }

        private void UpdateIfeoToggleText()
        {
            _btnIfeoToggle.Text = Strings.T(_pnlIfeoBody.Visible ? "w4.ifeo_toggle_hide" : "w4.ifeo_toggle_show");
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
                        MessageBox.Show(
                            Strings.T("w2.blocked_msg"),
                            Strings.T("w2.blocked_title"),
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Information);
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
                    MessageBox.Show(
                        Strings.T("w2.need_browser_msg"),
                        Strings.T("w2.need_browser_title"),
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                    return false;
                }
                if (BrowserResolver.IsBlockedTarget(sel.ExePath, null))
                {
                    MessageBox.Show(
                        Strings.T("w2.blocked_msg"),
                        Strings.T("w2.blocked_title"),
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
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
                        _pbInstall.Value = 0;
                        AppendLog(_txtInstallLog, Strings.F("w4.install_err_log", error.Message));
                        MessageBox.Show(
                            Strings.F("w4.install_err_msg", error.Message),
                            Strings.T("w4.install_err_title"),
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Warning);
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
            if (_diag.ProtocolPointsToUs)
            {
                _pollTimer.Stop();
                _pnlManualGuide.Visible = false;
                _pnlAdvancedIfeo.Visible = false;
                _lblAutoSuccessText.Text = Strings.F("w4.ok_body", targetName);
                _pnlAutoSuccess.Visible = true;
            }
            else
            {
                _pnlAutoSuccess.Visible = false;
                _pnlManualGuide.Visible = true;
                _pnlAdvancedIfeo.Visible = _diag.EdgeInstalled;
                _lblManualStatus.Text = _settingsOpened ? Strings.T("w4.opened_settings") : Strings.T("w4.waiting");
                _pollTimer.Start();
            }
        }

        private void OnPollAssociation(object sender, EventArgs e)
        {
            DiagnosticInfo fresh = RegistryManager.Diagnose();
            if (fresh.ProtocolPointsToUs)
            {
                _diag = fresh;
                UpdateInstallResultCards();
                AppendLog(_txtInstallLog, Strings.T("w4.auto_detected"));
            }
        }

        private void OnOpenDefaultApps(object sender, EventArgs e)
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = "ms-settings:defaultapps";
                psi.UseShellExecute = true;
                Process.Start(psi);
                _settingsOpened = true;
                _lblManualStatus.Text = Strings.T("w4.opened_settings");
            }
            catch
            {
                MessageBox.Show(
                    Strings.T("w4.settings_fail"),
                    Strings.T("w4.settings_fail_title"),
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
        }

        private void OnApplyIfeoClick(object sender, EventArgs e)
        {
            _diag = RegistryManager.Diagnose();
            if (_diag.IfeoStatus == IfeoState.Conflict)
            {
                MessageBox.Show(
                    Strings.F("w4.ifeo_conflict_msg", _diag.IfeoConflictDetail),
                    Strings.T("w4.ifeo_conflict_title"),
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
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
                        MessageBox.Show(Strings.T("w4.ifeo_ok_msg"), "EdgeRedirector", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    else if (exitCode == 6)
                    {
                        MessageBox.Show(Strings.T("w4.ifeo_conflict_code6"), "EdgeRedirector", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    else
                    {
                        MessageBox.Show(Strings.F("w4.ifeo_fail_msg", exitCode), "EdgeRedirector", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                });
            });
            worker.IsBackground = true;
            worker.Start();
        }

        private void UpdateFinishLabels()
        {
            string target = GetFriendlyTargetBrowserName();
            if (_diag.ProtocolPointsToUs)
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
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = "microsoft-edge:https://example.com/";
                psi.UseShellExecute = true;
                Process.Start(psi);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    Strings.F("w5.test_fail", ex.Message),
                    Strings.T("w5.test_fail_title"),
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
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

        private Label AddHeading(Control parent, string text, int x, int y, int w)
        {
            Label lbl = new Label();
            lbl.Text = text;
            lbl.Font = new Font("Malgun Gothic", 13.5f, FontStyle.Bold, GraphicsUnit.Point);
            lbl.ForeColor = TextPrimary;
            lbl.Bounds = new Rectangle(x, y, w, 30);
            parent.Controls.Add(lbl);
            return lbl;
        }

        private Label AddBody(Control parent, string text, int x, int y, int w, int h, Color color)
        {
            Label lbl = new Label();
            lbl.Text = text;
            lbl.ForeColor = color;
            lbl.Bounds = new Rectangle(x, y, w, h);
            parent.Controls.Add(lbl);
            return lbl;
        }

        private void AddStatusRow(Control parent, int y, out Label lblKey, out Label lblVal)
        {
            lblKey = new Label();
            lblKey.Font = new Font("Malgun Gothic", 9.2f, FontStyle.Bold, GraphicsUnit.Point);
            lblKey.ForeColor = TextMuted;
            lblKey.Bounds = new Rectangle(18, y, 138, 36);
            parent.Controls.Add(lblKey);

            lblVal = new Label();
            lblVal.ForeColor = TextPrimary;
            lblVal.Bounds = new Rectangle(160, y, 340, 40);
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
    }
}
