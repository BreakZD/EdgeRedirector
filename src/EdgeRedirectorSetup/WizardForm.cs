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
        private Font _stepFontActive;
        private Font _stepFontDone;
        private Font _stepFontPending;

        // Chrome layout
        private Panel _sidebar;
        private Label[] _stepLabels;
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

        // Dynamic controls
        private RadioButton _rbAuto;
        private RadioButton _rbCustom;
        private ComboBox _cbBrowsers;
        private Button _btnBrowse;
        private CheckBox _chkHolo;
        private Panel _holoPanel;
        private Button _btnHoloToggle;
        private Label _lblBrowserHint;
        private Label _lblSummaryBrowser;
        private Label _lblSummaryHolo;

        private ProgressBar _pbInstall;
        private TextBox _txtInstallLog;
        private Panel _pnlAutoSuccess;
        private Label _lblAutoSuccessText;
        private Panel _pnlManualGuide;
        private Label _lblManualStatus;
        private Button _btnOpenDefaultApps;
        private Button _btnCopyAppName;
        private Panel _pnlAdvancedIfeo;
        private Button _btnIfeoToggle;
        private Panel _pnlIfeoBody;
        private Button _btnApplyIfeo;

        private Label _lblTestExpect;
        private Label _lblFinishStatus;
        private Button _btnRunTest;
        private TextBox _txtUninstallLog;
        private Label _lblUninstallTitle;
        private ProgressBar _pbUninstall;

        public WizardForm(bool uninstallMode)
        {
            _forceUninstallMode = uninstallMode;
            _diag = RegistryManager.Diagnose();
            _config = ConfigStore.LoadReadOnly();
            _browsers = BrowserResolver.EnumerateInstalledBrowsers();

            InitializeChrome();
            BuildAllPages();

            _pollTimer = new Timer();
            _pollTimer.Interval = 1500;
            _pollTimer.Tick += OnPollAssociation;

            _stepFontActive = new Font("Malgun Gothic", 9.5f, FontStyle.Bold, GraphicsUnit.Point);
            _stepFontDone = new Font("Malgun Gothic", 9.2f, FontStyle.Regular, GraphicsUnit.Point);
            _stepFontPending = new Font("Malgun Gothic", 9.2f, FontStyle.Regular, GraphicsUnit.Point);

            if (_forceUninstallMode)
            {
                if (_diag.IsInstalled)
                {
                    ShowPage(WizardPage.Maintenance);
                }
                else
                {
                    MessageBox.Show(
                        "현재 이 컴퓨터에 EdgeRedirector가 설치되어 있지 않아요.",
                        "EdgeRedirector 안내",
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
            Text = "EdgeRedirector 설정 마법사 (v" + RegistryManager.Version + ")";
            Font = new Font("Malgun Gothic", 9.5f, FontStyle.Regular, GraphicsUnit.Point);
            BackColor = Color.White;
            ForeColor = TextPrimary;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96F, 96F);
            ClientSize = new Size(760, 520);

            // Left sidebar
            _sidebar = new Panel();
            _sidebar.Dock = DockStyle.Left;
            _sidebar.Width = 200;
            _sidebar.BackColor = SidebarBg;
            _sidebar.Padding = new Padding(18, 22, 16, 18);

            Label brand = new Label();
            brand.Text = "EdgeRedirector";
            brand.Font = new Font("Malgun Gothic", 12.5f, FontStyle.Bold, GraphicsUnit.Point);
            brand.ForeColor = AccentBlue;
            brand.AutoSize = false;
            brand.Bounds = new Rectangle(18, 22, 166, 28);
            _sidebar.Controls.Add(brand);

            Label subBrand = new Label();
            subBrand.Text = "엣지 링크 → 평소 브라우저\n간편 설정 도우미 v" + RegistryManager.Version;
            subBrand.Font = new Font("Malgun Gothic", 8.5f, FontStyle.Regular, GraphicsUnit.Point);
            subBrand.ForeColor = TextMuted;
            subBrand.AutoSize = false;
            subBrand.Bounds = new Rectangle(18, 52, 166, 36);
            _sidebar.Controls.Add(subBrand);

            Panel sep = new Panel();
            sep.BackColor = BorderGray;
            sep.Bounds = new Rectangle(18, 98, 162, 1);
            _sidebar.Controls.Add(sep);

            string[] steps = new string[]
            {
                "1. 시작 및 상태 확인",
                "2. 브라우저 선택",
                "3. 설치 전 확인",
                "4. 설치 및 연결",
                "5. 확인 및 마무리"
            };
            _stepLabels = new Label[steps.Length];
            for (int i = 0; i < steps.Length; i++)
            {
                Label lbl = new Label();
                lbl.Text = steps[i];
                lbl.AutoSize = false;
                lbl.Bounds = new Rectangle(18, 118 + (i * 38), 166, 28);
                lbl.TextAlign = ContentAlignment.MiddleLeft;
                lbl.ForeColor = TextMuted;
                _stepLabels[i] = lbl;
                _sidebar.Controls.Add(lbl);
            }

            Label footerNote = new Label();
            footerNote.Text = "• 백그라운드 상주 없음\n• 언제든 깨끗하게 삭제 가능";
            footerNote.Font = new Font("Malgun Gothic", 8.2f, FontStyle.Regular, GraphicsUnit.Point);
            footerNote.ForeColor = TextMuted;
            footerNote.AutoSize = false;
            footerNote.Bounds = new Rectangle(18, 412, 166, 46);
            _sidebar.Controls.Add(footerNote);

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

            _btnBack = MakeButton("이전", 420, 14, 92, 33, false);
            _btnBack.Click += OnBackClick;

            _btnNext = MakeButton("다음", 522, 14, 116, 33, true);
            _btnNext.Click += OnNextClick;

            _btnCancel = MakeButton("취소", 648, 14, 90, 33, false);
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
            p.Padding = new Padding(30, 26, 30, 16);

            AddHeading(p, "EdgeRedirector 설치를 시작합니다", 28, 22);
            AddBody(p,
                "엣지 브라우저를 지우지 않고, 엣지로 억지로 열리는 링크(바탕 화면 추천, 시작 메뉴 검색, 위젯 등)만 평소 쓰는 브라우저로 넘겨줍니다.\n" +
                "윈도우 기본 앱 목록에서는 영어로 'EdgeRedirector'라고 표시돼요.",
                28, 56, 502, 64);

            Panel box = MakeCard(28, 128, 502, 232, Color.FromArgb(248, 250, 253), BorderGray);

            Label boxTitle = new Label();
            boxTitle.Text = "지금 컴퓨터 상태 미리 보기";
            boxTitle.Font = new Font("Malgun Gothic", 10f, FontStyle.Bold, GraphicsUnit.Point);
            boxTitle.Bounds = new Rectangle(18, 14, 460, 24);
            box.Controls.Add(boxTitle);

            string defBrowserText = GetFriendlyTargetBrowserName();
            string edgeText = _diag.EdgeInstalled
                ? "설치됨 (지우지 않아도 괜찮아요)"
                : "설치되어 있지 않음 (바로 연결할 수 있어요)";
            string linkText = _diag.ProtocolPointsToUs
                ? "이미 EdgeRedirector로 연결되어 있어요"
                : (_diag.EdgeInstalled ? "현재 엣지로 열림 → 바꾸면 해결돼요" : "연결된 프로그램 없음 → 이 설정으로 해결돼요");
            string conflictText = (_diag.IfeoStatus == IfeoState.Conflict)
                ? _diag.IfeoConflictDetail + " 프로그램이 이미 켜져 있어요. 둘 중 하나만 쓰는 걸 추천해요."
                : "없음 (안심하고 진행하셔도 돼요)";

            AddStatusRow(box, "평소 쓰는 브라우저", defBrowserText, 50,
                (_diag.DefaultBrowser != null && _diag.DefaultBrowser.IsEdge) ? WarnText : TextPrimary);
            AddStatusRow(box, "엣지 브라우저", edgeText, 94, TextPrimary);
            AddStatusRow(box, "엣지 전용 링크", linkText, 138,
                _diag.ProtocolPointsToUs ? SuccessBorder : AccentBlue);
            AddStatusRow(box, "비슷한 프로그램", conflictText, 182,
                (_diag.IfeoStatus == IfeoState.Conflict) ? WarnText : TextPrimary);

            p.Controls.Add(box);

            AddBody(p,
                "계속 진행하려면 아래 [다음] 버튼을 눌러주세요. 컴퓨터에 상주하는 프로그램 없이 한 번 설정하면 끝납니다.",
                28, 378, 502, 42, TextMuted);

            return p;
        }

        private Panel BuildBrowserPage()
        {
            Panel p = new Panel();
            p.Padding = new Padding(30, 26, 30, 16);

            AddHeading(p, "어떤 브라우저로 열까요?", 28, 22);
            AddBody(p, "엣지로 고정된 링크를 눌렀을 때 어느 브라우저로 넘겨줄지 선택해 주세요.", 28, 58, 502, 34);

            _rbAuto = new RadioButton();
            _rbAuto.Text = "평소 쓰는 기본 브라우저로 열기 (추천)";
            _rbAuto.Font = new Font("Malgun Gothic", 10f, FontStyle.Bold, GraphicsUnit.Point);
            _rbAuto.Bounds = new Rectangle(30, 108, 480, 28);
            _rbAuto.Checked = !string.Equals(_config.Mode, "custom", StringComparison.OrdinalIgnoreCase);
            _rbAuto.CheckedChanged += OnBrowserModeChanged;
            p.Controls.Add(_rbAuto);

            string autoDesc = "나중에 윈도우에서 기본 브라우저를 바꾸면 이 프로그램도 자동으로 따라갑니다.";
            if (_diag.DefaultBrowser != null && !_diag.DefaultBrowser.IsEdge && !string.IsNullOrEmpty(_diag.DefaultBrowser.DisplayName))
            {
                autoDesc = "현재 기본 브라우저: " + _diag.DefaultBrowser.DisplayName + "\n나중에 기본 브라우저를 바꾸면 자동으로 따라갑니다.";
            }
            AddBody(p, autoDesc, 52, 138, 470, 42, TextMuted);

            _rbCustom = new RadioButton();
            _rbCustom.Text = "다른 브라우저를 직접 고르기";
            _rbCustom.Font = new Font("Malgun Gothic", 10f, FontStyle.Bold, GraphicsUnit.Point);
            _rbCustom.Bounds = new Rectangle(30, 194, 480, 28);
            _rbCustom.Checked = string.Equals(_config.Mode, "custom", StringComparison.OrdinalIgnoreCase);
            _rbCustom.CheckedChanged += OnBrowserModeChanged;
            p.Controls.Add(_rbCustom);

            _cbBrowsers = new ComboBox();
            _cbBrowsers.DropDownStyle = ComboBoxStyle.DropDownList;
            _cbBrowsers.Bounds = new Rectangle(52, 228, 368, 28);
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

            _btnBrowse = MakeButton("찾아보기...", 430, 226, 98, 30, false);
            _btnBrowse.Click += OnBrowseBrowser;
            p.Controls.Add(_btnBrowse);

            _lblBrowserHint = new Label();
            _lblBrowserHint.Bounds = new Rectangle(52, 266, 476, 40);
            _lblBrowserHint.Font = new Font("Malgun Gothic", 8.8f, FontStyle.Regular, GraphicsUnit.Point);
            _lblBrowserHint.ForeColor = WarnText;
            if (_diag.DefaultBrowser != null && _diag.DefaultBrowser.IsEdge)
            {
                _lblBrowserHint.Text = "안내: 지금 윈도우 기본 브라우저가 엣지로 되어 있어요. 크롬 등 다른 브라우저를 직접 고르시면 바로 동작합니다.";
            }
            else if (_browsers.Count == 0)
            {
                _lblBrowserHint.Text = "안내: 다른 브라우저를 자동으로 찾지 못했어요. [찾아보기...] 버튼으로 브라우저 파일을 골라주세요.";
            }
            p.Controls.Add(_lblBrowserHint);

            // Collapsible optional settings (keep novice screen uncluttered)
            _btnHoloToggle = new Button();
            _btnHoloToggle.Text = "▶ 기타 선택 항목 보기 (보통은 바꿀 필요 없어요)";
            _btnHoloToggle.FlatStyle = FlatStyle.Flat;
            _btnHoloToggle.FlatAppearance.BorderSize = 0;
            _btnHoloToggle.ForeColor = TextMuted;
            _btnHoloToggle.TextAlign = ContentAlignment.MiddleLeft;
            _btnHoloToggle.Bounds = new Rectangle(28, 324, 420, 26);
            _btnHoloToggle.Cursor = Cursors.Hand;
            _btnHoloToggle.Click += delegate
            {
                _holoPanel.Visible = !_holoPanel.Visible;
                _btnHoloToggle.Text = (_holoPanel.Visible ? "▼ " : "▶ ") + "기타 선택 항목 보기 (보통은 바꿀 필요 없어요)";
            };
            p.Controls.Add(_btnHoloToggle);

            _holoPanel = MakeCard(30, 354, 498, 58, Color.FromArgb(248, 250, 253), BorderGray);
            _holoPanel.Visible = false;
            _chkHolo = new CheckBox();
            _chkHolo.Text = "VR·혼합 현실 기기용 링크도 함께 넘겨주기";
            _chkHolo.Checked = _config.HandleHolographic;
            _chkHolo.Bounds = new Rectangle(14, 16, 468, 26);
            _holoPanel.Controls.Add(_chkHolo);
            p.Controls.Add(_holoPanel);

            OnBrowserModeChanged(this, EventArgs.Empty);
            return p;
        }

        private Panel BuildSummaryPage()
        {
            Panel p = new Panel();
            p.Padding = new Padding(30, 26, 30, 16);

            AddHeading(p, "설치 전 내용을 확인해 주세요", 28, 22);

            Panel changeCard = MakeCard(28, 66, 502, 138, Color.FromArgb(248, 250, 253), BorderGray);
            Label cTitle = new Label();
            cTitle.Text = "내 컴퓨터에서 바뀌는 것 (딱 2가지뿐이에요)";
            cTitle.Font = new Font("Malgun Gothic", 10f, FontStyle.Bold, GraphicsUnit.Point);
            cTitle.Bounds = new Rectangle(18, 16, 460, 24);
            changeCard.Controls.Add(cTitle);

            Label item1 = new Label();
            item1.Text = "1. 이 프로그램 파일이 내 계정 폴더에 작게 저장됩니다.";
            item1.Bounds = new Rectangle(22, 48, 460, 22);
            changeCard.Controls.Add(item1);

            Label item2 = new Label();
            item2.Text = "2. 엣지로 고정된 링크를 이 프로그램이 먼저 받도록 연결합니다.";
            item2.Bounds = new Rectangle(22, 74, 460, 22);
            changeCard.Controls.Add(item2);

            _lblSummaryBrowser = new Label();
            _lblSummaryBrowser.ForeColor = AccentBlue;
            _lblSummaryBrowser.Font = new Font("Malgun Gothic", 9.2f, FontStyle.Bold, GraphicsUnit.Point);
            _lblSummaryBrowser.Bounds = new Rectangle(22, 102, 460, 24);
            changeCard.Controls.Add(_lblSummaryBrowser);

            p.Controls.Add(changeCard);

            _lblSummaryHolo = new Label();
            _lblSummaryHolo.ForeColor = TextMuted;
            _lblSummaryHolo.Font = new Font("Malgun Gothic", 8.5f, FontStyle.Regular, GraphicsUnit.Point);
            _lblSummaryHolo.Bounds = new Rectangle(30, 214, 498, 20);
            p.Controls.Add(_lblSummaryHolo);

            Panel safeCard = MakeCard(28, 246, 502, 114, SuccessBg, SuccessBorder);
            Label sTitle = new Label();
            sTitle.Text = "안심하고 진행하셔도 돼요";
            sTitle.Font = new Font("Malgun Gothic", 9.8f, FontStyle.Bold, GraphicsUnit.Point);
            sTitle.ForeColor = Color.FromArgb(24, 96, 48);
            sTitle.Bounds = new Rectangle(18, 14, 460, 24);
            safeCard.Controls.Add(sTitle);

            Label sBody = new Label();
            sBody.Text =
                "• 관리자 권한 없이 내 계정에서만 안전하게 바뀌어요.\n" +
                "• 기존 엣지 브라우저나 즐겨찾기, 윈도우 파일은 건드리지 않아요.\n" +
                "• 마음에 안 들면 언제든지 '설치된 앱'에서 깨끗하게 지울 수 있어요.";
            sBody.Bounds = new Rectangle(18, 42, 468, 62);
            sBody.ForeColor = Color.FromArgb(30, 66, 40);
            safeCard.Controls.Add(sBody);
            p.Controls.Add(safeCard);

            AddBody(p, "준비가 되셨다면 아래 [설치 시작] 버튼을 눌러주세요.", 28, 378, 502, 28, TextMuted);

            return p;
        }

        private Panel BuildInstallPage()
        {
            Panel p = new Panel();
            p.Padding = new Padding(30, 26, 30, 16);

            AddHeading(p, "설치 및 연결 확인", 28, 20);

            _pbInstall = new ProgressBar();
            _pbInstall.Bounds = new Rectangle(28, 54, 502, 16);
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
            _txtInstallLog.Bounds = new Rectangle(28, 80, 502, 74);
            p.Controls.Add(_txtInstallLog);

            // Auto-success card
            _pnlAutoSuccess = MakeCard(28, 168, 502, 132, SuccessBg, SuccessBorder);
            _pnlAutoSuccess.Visible = false;
            Label okTitle = new Label();
            okTitle.Text = "설정이 끝났어요!";
            okTitle.Font = new Font("Malgun Gothic", 11f, FontStyle.Bold, GraphicsUnit.Point);
            okTitle.ForeColor = Color.FromArgb(24, 96, 48);
            okTitle.Bounds = new Rectangle(20, 18, 460, 26);
            _pnlAutoSuccess.Controls.Add(okTitle);

            _lblAutoSuccessText = new Label();
            _lblAutoSuccessText.Font = new Font("Malgun Gothic", 9.6f, FontStyle.Regular, GraphicsUnit.Point);
            _lblAutoSuccessText.ForeColor = Color.FromArgb(30, 66, 40);
            _lblAutoSuccessText.Bounds = new Rectangle(20, 50, 462, 62);
            _pnlAutoSuccess.Controls.Add(_lblAutoSuccessText);
            p.Controls.Add(_pnlAutoSuccess);

            // Guided Default Apps fallback card (calm yellow/blue, never scary red)
            _pnlManualGuide = MakeCard(28, 164, 502, 206, InfoBg, InfoBorder);
            _pnlManualGuide.Visible = false;
            Label mTitle = new Label();
            mTitle.Text = "윈도우가 직접 한 번만 선택하도록 요청하고 있어요";
            mTitle.Font = new Font("Malgun Gothic", 10f, FontStyle.Bold, GraphicsUnit.Point);
            mTitle.ForeColor = WarnText;
            mTitle.Bounds = new Rectangle(18, 12, 466, 24);
            _pnlManualGuide.Controls.Add(mTitle);

            Label mSub = new Label();
            mSub.Text = "오류가 아니에요. 아래 버튼으로 열린 창에서 3번만 눌러주시면 끝나요.";
            mSub.Font = new Font("Malgun Gothic", 8.8f, FontStyle.Regular, GraphicsUnit.Point);
            mSub.ForeColor = TextPrimary;
            mSub.Bounds = new Rectangle(18, 36, 466, 22);
            _pnlManualGuide.Controls.Add(mSub);

            _btnOpenDefaultApps = MakeButton("윈도우 기본 앱 설정 열기", 18, 62, 232, 34, true);
            _btnOpenDefaultApps.Click += OnOpenDefaultApps;
            _pnlManualGuide.Controls.Add(_btnOpenDefaultApps);

            _lblManualStatus = new Label();
            _lblManualStatus.Text = "대기 중... 설정 후 돌아오면 자동 확인돼요.";
            _lblManualStatus.Font = new Font("Malgun Gothic", 8.5f, FontStyle.Regular, GraphicsUnit.Point);
            _lblManualStatus.ForeColor = TextMuted;
            _lblManualStatus.Bounds = new Rectangle(258, 64, 232, 34);
            _pnlManualGuide.Controls.Add(_lblManualStatus);

            Label step1 = new Label();
            step1.Text = "1. 열린 창 위쪽 검색 칸에  EdgeRedirector  를 입력하고 누르세요.";
            step1.Bounds = new Rectangle(18, 108, 398, 24);
            _pnlManualGuide.Controls.Add(step1);

            _btnCopyAppName = MakeButton("복사", 422, 104, 62, 26, false);
            _btnCopyAppName.Click += delegate
            {
                try
                {
                    Clipboard.SetText("EdgeRedirector");
                    _btnCopyAppName.Text = "복사됨";
                }
                catch { }
            };
            _pnlManualGuide.Controls.Add(_btnCopyAppName);

            Label step2 = new Label();
            step2.Text = "2. 목록에서  MICROSOFT-EDGE  를 찾아 누르세요.";
            step2.Bounds = new Rectangle(18, 134, 466, 24);
            _pnlManualGuide.Controls.Add(step2);

            Label step3 = new Label();
            step3.Text = "3. Edge 대신  EdgeRedirector  를 고른 뒤 [기본값 설정]을 누르세요.";
            step3.Bounds = new Rectangle(18, 160, 466, 24);
            _pnlManualGuide.Controls.Add(step3);

            Label hint = new Label();
            hint.Text = "설정을 끝내고 이 창으로 다시 돌아오면 자동으로 확인돼요.";
            hint.Font = new Font("Malgun Gothic", 8.4f, FontStyle.Regular, GraphicsUnit.Point);
            hint.ForeColor = TextMuted;
            hint.Bounds = new Rectangle(18, 184, 466, 20);
            _pnlManualGuide.Controls.Add(hint);
            p.Controls.Add(_pnlManualGuide);

            // Optional collapsible advanced IFEO section (shown ONLY when Edge is installed)
            _pnlAdvancedIfeo = new Panel();
            _pnlAdvancedIfeo.Bounds = new Rectangle(28, 376, 502, 74);
            _pnlAdvancedIfeo.Visible = false;

            _btnIfeoToggle = new Button();
            _btnIfeoToggle.Text = "▶ 위 방법대로 했는데도 안 열릴 때만 보기";
            _btnIfeoToggle.FlatStyle = FlatStyle.Flat;
            _btnIfeoToggle.FlatAppearance.BorderSize = 0;
            _btnIfeoToggle.ForeColor = TextMuted;
            _btnIfeoToggle.TextAlign = ContentAlignment.MiddleLeft;
            _btnIfeoToggle.Bounds = new Rectangle(0, 0, 380, 24);
            _btnIfeoToggle.Cursor = Cursors.Hand;
            _btnIfeoToggle.Click += delegate
            {
                _pnlIfeoBody.Visible = !_pnlIfeoBody.Visible;
                _btnIfeoToggle.Text = (_pnlIfeoBody.Visible ? "▼ " : "▶ ") + "위 방법대로 했는데도 안 열릴 때만 보기";
            };
            _pnlAdvancedIfeo.Controls.Add(_btnIfeoToggle);

            _pnlIfeoBody = new Panel();
            _pnlIfeoBody.Bounds = new Rectangle(0, 26, 502, 48);
            _pnlIfeoBody.Visible = false;
            Label ifeoDesc = new Label();
            ifeoDesc.Text = "보통은 누를 필요 없어요. 3단계를 먼저 따라 해보세요. (관리자 권한 필요)";
            ifeoDesc.Font = new Font("Malgun Gothic", 8.2f, FontStyle.Regular, GraphicsUnit.Point);
            ifeoDesc.ForeColor = TextMuted;
            ifeoDesc.Bounds = new Rectangle(4, 6, 336, 38);
            _pnlIfeoBody.Controls.Add(ifeoDesc);

            _btnApplyIfeo = MakeButton("강제 연결 적용", 348, 6, 150, 30, false);
            _btnApplyIfeo.Click += OnApplyIfeoClick;
            _pnlIfeoBody.Controls.Add(_btnApplyIfeo);

            _pnlAdvancedIfeo.Controls.Add(_pnlIfeoBody);
            p.Controls.Add(_pnlAdvancedIfeo);

            return p;
        }

        private Panel BuildFinishPage()
        {
            Panel p = new Panel();
            p.Padding = new Padding(30, 26, 30, 16);

            AddHeading(p, "거의 다 끝났어요! 한 번 확인해 보세요", 28, 22);

            _lblFinishStatus = new Label();
            _lblFinishStatus.Font = new Font("Malgun Gothic", 9.6f, FontStyle.Regular, GraphicsUnit.Point);
            _lblFinishStatus.Bounds = new Rectangle(28, 60, 502, 42);
            p.Controls.Add(_lblFinishStatus);

            Panel testCard = MakeCard(28, 118, 502, 164, Color.FromArgb(248, 250, 253), BorderGray);
            Label tTitle = new Label();
            tTitle.Text = "작동 확인하기";
            tTitle.Font = new Font("Malgun Gothic", 10f, FontStyle.Bold, GraphicsUnit.Point);
            tTitle.Bounds = new Rectangle(20, 16, 460, 24);
            testCard.Controls.Add(tTitle);

            _btnRunTest = MakeButton("지금 잘 열리는지 눌러서 확인하기", 20, 48, 286, 38, true);
            _btnRunTest.Click += OnRunTestClick;
            testCard.Controls.Add(_btnRunTest);

            _lblTestExpect = new Label();
            _lblTestExpect.Bounds = new Rectangle(20, 96, 462, 56);
            _lblTestExpect.ForeColor = TextPrimary;
            testCard.Controls.Add(_lblTestExpect);
            p.Controls.Add(testCard);

            Panel removeCard = MakeCard(28, 302, 502, 76, Color.FromArgb(248, 249, 251), BorderGray);
            Label rTitle = new Label();
            rTitle.Text = "나중에 지우고 싶을 때";
            rTitle.Font = new Font("Malgun Gothic", 9.4f, FontStyle.Bold, GraphicsUnit.Point);
            rTitle.Bounds = new Rectangle(18, 12, 460, 22);
            removeCard.Controls.Add(rTitle);

            Label rPath = new Label();
            rPath.Text = "시작 → 설정 → 앱 → 설치된 앱 → EdgeRedirector → 제거";
            rPath.ForeColor = TextMuted;
            rPath.Bounds = new Rectangle(18, 38, 466, 24);
            removeCard.Controls.Add(rPath);
            p.Controls.Add(removeCard);

            AddBody(p, "모든 확인이 끝났으면 아래 [끝내기] 버튼을 눌러 창을 닫아주세요.", 28, 396, 502, 26, TextMuted);
            return p;
        }

        private Panel BuildMaintenancePage()
        {
            Panel p = new Panel();
            p.Padding = new Padding(30, 26, 30, 16);

            AddHeading(p, _forceUninstallMode ? "EdgeRedirector 삭제 확인" : "EdgeRedirector가 이미 설치되어 있어요", 28, 24);
            AddBody(p, "원하는 작업을 선택해 주세요.", 28, 60, 502, 28, TextMuted);

            Panel repairCard = MakeCard(28, 108, 502, 92, Color.FromArgb(248, 250, 253), BorderGray);
            Button btnRepair = MakeButton("설정 바꾸기 / 다시 연결하기", 20, 20, 236, 40, !_forceUninstallMode);
            btnRepair.Click += delegate
            {
                _installDone = false;
                ShowPage(WizardPage.BrowserSelect);
            };
            repairCard.Controls.Add(btnRepair);

            Label repDesc = new Label();
            repDesc.Text = "브라우저를 바꾸거나\n다시 엣지로 열릴 때 사용하세요.";
            repDesc.ForeColor = TextMuted;
            repDesc.Bounds = new Rectangle(270, 20, 214, 48);
            repairCard.Controls.Add(repDesc);
            p.Controls.Add(repairCard);

            Panel removeCard = MakeCard(28, 220, 502, 102, Color.FromArgb(255, 245, 245), Color.FromArgb(214, 150, 150));
            Button btnRemove = MakeButton("완전히 지우고 원래대로 돌리기", 20, 26, 236, 40, _forceUninstallMode);
            btnRemove.Click += delegate
            {
                DialogResult ans = MessageBox.Show(
                    "EdgeRedirector와 이 프로그램이 만든 연결 설정을 모두 지울까요?\n(기존 브라우저나 즐겨찾기, 윈도우 파일은 건드리지 않습니다.)",
                    "EdgeRedirector 삭제 확인",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);
                if (ans == DialogResult.Yes)
                {
                    ShowPage(WizardPage.UninstallProgress);
                    ExecuteUninstall();
                }
            };
            removeCard.Controls.Add(btnRemove);

            Label remDesc = new Label();
            remDesc.Text = "프로그램 파일과 연결 설정을 삭제하고\n처음처럼 되돌립니다.";
            remDesc.ForeColor = Color.FromArgb(120, 48, 48);
            remDesc.Bounds = new Rectangle(270, 26, 214, 48);
            removeCard.Controls.Add(remDesc);
            p.Controls.Add(removeCard);

            return p;
        }

        private Panel BuildUninstallPage()
        {
            Panel p = new Panel();
            p.Padding = new Padding(30, 26, 30, 16);

            _lblUninstallTitle = AddHeading(p, "EdgeRedirector를 제거하는 중...", 28, 24);

            _pbUninstall = new ProgressBar();
            _pbUninstall.Bounds = new Rectangle(28, 66, 502, 18);
            _pbUninstall.Minimum = 0;
            _pbUninstall.Maximum = 100;
            p.Controls.Add(_pbUninstall);

            _txtUninstallLog = new TextBox();
            _txtUninstallLog.Multiline = true;
            _txtUninstallLog.ReadOnly = true;
            _txtUninstallLog.ScrollBars = ScrollBars.Vertical;
            _txtUninstallLog.BackColor = Color.FromArgb(248, 250, 253);
            _txtUninstallLog.Bounds = new Rectangle(28, 100, 502, 220);
            p.Controls.Add(_txtUninstallLog);

            return p;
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

            if (page == WizardPage.Welcome)
            {
                _btnBack.Visible = false;
                _btnNext.Visible = true;
                _btnNext.Enabled = true;
                _btnNext.Text = "다음";
                _btnCancel.Visible = true;
                _btnCancel.Enabled = true;
                _btnCancel.Text = "취소";
            }
            else if (page == WizardPage.BrowserSelect)
            {
                _btnBack.Visible = true;
                _btnBack.Enabled = true;
                _btnNext.Visible = true;
                _btnNext.Enabled = true;
                _btnNext.Text = "다음";
                _btnCancel.Visible = true;
                _btnCancel.Enabled = true;
                _btnCancel.Text = "취소";
            }
            else if (page == WizardPage.Summary)
            {
                UpdateSummaryLabels();
                _btnBack.Visible = true;
                _btnBack.Enabled = true;
                _btnNext.Visible = true;
                _btnNext.Enabled = true;
                _btnNext.Text = "설치 시작";
                _btnCancel.Visible = true;
                _btnCancel.Enabled = true;
                _btnCancel.Text = "취소";
            }
            else if (page == WizardPage.InstallAndVerify)
            {
                _btnBack.Visible = true;
                _btnBack.Enabled = _installDone;
                _btnNext.Visible = true;
                _btnNext.Enabled = _installDone;
                _btnNext.Text = "다음";
                _btnCancel.Visible = true;
                _btnCancel.Enabled = true;
                _btnCancel.Text = "취소";
            }
            else if (page == WizardPage.Finish)
            {
                _diag = RegistryManager.Diagnose();
                UpdateFinishLabels();
                _btnBack.Visible = true;
                _btnBack.Enabled = true;
                _btnNext.Visible = true;
                _btnNext.Enabled = true;
                _btnNext.Text = "끝내기";
                _btnCancel.Visible = false;
            }
            else if (page == WizardPage.Maintenance)
            {
                _diag = RegistryManager.Diagnose();
                _btnBack.Visible = false;
                _btnNext.Visible = false;
                _btnCancel.Visible = true;
                _btnCancel.Enabled = true;
                _btnCancel.Text = "닫기";
            }
            else if (page == WizardPage.UninstallProgress)
            {
                _btnBack.Visible = false;
                _btnNext.Visible = true;
                _btnNext.Enabled = _uninstallDone;
                _btnNext.Text = "끝내기";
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
                _btnCancel.Visible = true;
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
                ofd.Title = "사용할 브라우저 실행 파일(.exe)을 골라주세요";
                ofd.Filter = "실행 파일 (*.exe)|*.exe";
                if (ofd.ShowDialog(this) == DialogResult.OK)
                {
                    string selected = BrowserResolver.NormalizePathSafe(ofd.FileName);
                    if (BrowserResolver.IsBlockedTarget(selected, null))
                    {
                        MessageBox.Show(
                            "엣지나 EdgeRedirector 자신은 선택할 수 없어요.\n크롬, 파이어폭스, 웨일 같은 다른 브라우저를 골라주세요.",
                            "다시 선택해 주세요",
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
            added.DisplayName = Path.GetFileNameWithoutExtension(norm);
            added.ExePath = norm;
            _cbBrowsers.Items.Add(added);
            _cbBrowsers.SelectedItem = added;
        }

        private bool SaveBrowserSelectionFromUi()
        {
            _config.HandleHolographic = _chkHolo.Checked;
            if (_rbCustom.Checked)
            {
                BrowserInfo sel = _cbBrowsers.SelectedItem as BrowserInfo;
                if (sel == null || string.IsNullOrEmpty(sel.ExePath) || !File.Exists(sel.ExePath))
                {
                    MessageBox.Show(
                        "사용할 브라우저가 선택되지 않았어요.\n목록에서 고르거나 [찾아보기...] 버튼으로 선택해 주세요.",
                        "브라우저 선택 필요",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                    return false;
                }
                if (BrowserResolver.IsBlockedTarget(sel.ExePath, null))
                {
                    MessageBox.Show(
                        "엣지나 EdgeRedirector 자신은 선택할 수 없어요. 다른 브라우저를 골라주세요.",
                        "다시 선택해 주세요",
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
            string target = GetFriendlyTargetBrowserName();
            _lblSummaryBrowser.Text = "열릴 브라우저: " + target;
            _lblSummaryHolo.Text = _config.HandleHolographic
                ? "• VR·혼합 현실 기기용 링크도 함께 연결합니다."
                : "• 기본 엣지 링크만 연결합니다.";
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
                        AppendLog(_txtInstallLog, "문제가 발생했습니다: " + error.Message);
                        MessageBox.Show(
                            "설치를 진행하는 중 문제가 발생했습니다.\n다시 시도해 주세요.\n\n세부 내용: " + error.Message,
                            "EdgeRedirector 설치 안내",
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
                _lblAutoSuccessText.Text =
                    "이제 엣지로 열리던 링크가 자동으로 [" + targetName + "]에서 열립니다.\n" +
                    "아래 [다음] 버튼을 눌러 잘 열리는지 한 번만 확인해 보세요.";
                _pnlAutoSuccess.Visible = true;
            }
            else
            {
                _pnlAutoSuccess.Visible = false;
                _pnlManualGuide.Visible = true;
                _pnlAdvancedIfeo.Visible = _diag.EdgeInstalled;
                _lblManualStatus.Text = "대기 중... 설정 후 돌아오면 자동 확인돼요.";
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
                AppendLog(_txtInstallLog, "확인 완료: 윈도우 기본 앱 연결이 EdgeRedirector로 바뀌었습니다!");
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
                _lblManualStatus.Text = "설정 창을 열었어요. 위 3단계를 따라 해주세요.";
            }
            catch
            {
                MessageBox.Show(
                    "설정 창을 자동으로 열지 못했어요.\n[시작 → 설정 → 앱 → 기본 앱]을 직접 열어 EdgeRedirector를 검색해 주세요.",
                    "기본 앱 설정 안내",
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
                    "이미 비슷한 기능을 하는 프로그램(" + _diag.IfeoConflictDetail + ")이 켜져 있어요.\n서로 꼬이는 것을 막기 위해 자동으로 덮어쓰지 않았습니다.",
                    "다른 프로그램 감지됨",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }

            _operationRunning = true;
            _btnApplyIfeo.Enabled = false;
            _btnCancel.Enabled = false;

            string selfExe = Process.GetCurrentProcess().MainModule.FileName;
            System.Threading.Thread worker = new System.Threading.Thread(delegate()
            {
                int exitCode = -1;
                bool canceled = false;
                try
                {
                    ProcessStartInfo psi = new ProcessStartInfo();
                    psi.FileName = selfExe;
                    psi.Arguments = "/ifeo-apply";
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
                        AppendLog(_txtInstallLog, "관리자 권한 확인이 취소되었습니다.");
                    }
                    else if (exitCode == 0)
                    {
                        _diag = RegistryManager.Diagnose();
                        UpdateInstallResultCards();
                        AppendLog(_txtInstallLog, "강제 연결(IFEO) 설정이 적용되었습니다.");
                        MessageBox.Show("강제 연결 설정이 적용되었습니다.", "EdgeRedirector", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    else if (exitCode == 6)
                    {
                        MessageBox.Show("다른 리다이렉트 프로그램이 감지되어 적용하지 않았습니다.", "EdgeRedirector", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    else
                    {
                        MessageBox.Show("강제 연결 설정을 적용하지 못했습니다. (코드 " + exitCode + ")", "EdgeRedirector", MessageBoxButtons.OK, MessageBoxIcon.Warning);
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
                _lblFinishStatus.Text = "EdgeRedirector 설치와 연결이 모두 끝났습니다. 이제 [" + target + "]로 열립니다.";
                _lblFinishStatus.ForeColor = Color.FromArgb(24, 96, 48);
            }
            else
            {
                _lblFinishStatus.Text = "프로그램은 설치되었지만 아직 윈도우 기본 앱에서 선택되지 않았을 수 있어요. 안 열리면 이전 단계로 돌아가 3단계를 따라 해주세요.";
                _lblFinishStatus.ForeColor = WarnText;
            }

            _lblTestExpect.Text =
                "• 이 버튼을 눌렀을 때 엣지가 아니라 [" + target + "]에 안내 창이 열리면 성공이에요!\n" +
                "• 표준 안전 테스트 페이지(example.com)로 열리며 위험하지 않습니다.\n" +
                "• 만약 엣지가 열렸다면 아래 [이전] 버튼으로 돌아가 다시 확인해 주세요.";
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
                    "테스트 링크를 열지 못했어요. 이전 단계로 돌아가 설정을 한 번 더 확인해 주세요.\n\n세부 내용: " + ex.Message,
                    "확인 안내",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
        }

        private void ExecuteUninstall()
        {
            _uninstallDone = false;
            _operationRunning = true;
            _btnNext.Enabled = false;
            _txtUninstallLog.Clear();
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
                    if (code == 0)
                    {
                        _pbUninstall.Value = 100;
                        _lblUninstallTitle.Text = "제거가 완료되었습니다";
                        _uninstallDone = true;
                        _btnNext.Enabled = true;
                    }
                    else
                    {
                        _pbUninstall.Value = 0;
                        _lblUninstallTitle.Text = "제거를 마치지 못했습니다";
                        AppendLog(_txtUninstallLog, "관리자 권한이 필요하거나 다른 문제가 있습니다. (코드 " + code + ")");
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

            return "기본 브라우저 (선택 필요)";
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

        private Label AddHeading(Control parent, string text, int x, int y)
        {
            Label lbl = new Label();
            lbl.Text = text;
            lbl.Font = new Font("Malgun Gothic", 13.5f, FontStyle.Bold, GraphicsUnit.Point);
            lbl.ForeColor = TextPrimary;
            lbl.Bounds = new Rectangle(x, y, 502, 30);
            parent.Controls.Add(lbl);
            return lbl;
        }

        private Label AddBody(Control parent, string text, int x, int y, int w, int h)
        {
            return AddBody(parent, text, x, y, w, h, TextPrimary);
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

        private void AddStatusRow(Control parent, string title, string value, int y, Color valueColor)
        {
            Label lblKey = new Label();
            lblKey.Text = title;
            lblKey.Font = new Font("Malgun Gothic", 9.2f, FontStyle.Bold, GraphicsUnit.Point);
            lblKey.ForeColor = TextMuted;
            lblKey.Bounds = new Rectangle(18, y, 134, 34);
            parent.Controls.Add(lblKey);

            Label lblVal = new Label();
            lblVal.Text = value;
            lblVal.ForeColor = valueColor;
            lblVal.Bounds = new Rectangle(156, y, 330, 38);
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
