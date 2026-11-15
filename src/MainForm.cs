using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

namespace RobloxDPITurbo
{
    public sealed class MainForm : Form
    {
        // Theme Palette
        private static readonly Color ThemeBg = Color.FromArgb(15, 23, 42);             // #0F172A
        private static readonly Color ThemeSurface = Color.FromArgb(30, 41, 59);       // #1E293B
        private static readonly Color ThemeInputBg = Color.FromArgb(11, 18, 32);       // #0B1220
        private static readonly Color ThemeBorder = Color.FromArgb(51, 65, 85);        // #334155
        private static readonly Color ThemeHover = Color.FromArgb(51, 65, 85);         // #334155
        private static readonly Color ThemeEmerald = Color.FromArgb(16, 185, 129);     // #10B981
        private static readonly Color ThemeEmeraldDark = Color.FromArgb(5, 150, 105);  // #059669
        private static readonly Color ThemeEmeraldBg = Color.FromArgb(6, 78, 59);      // #064E3B
        private static readonly Color ThemeRed = Color.FromArgb(239, 68, 68);          // #EF4444
        private static readonly Color ThemeRedDark = Color.FromArgb(220, 38, 38);      // #DC2626
        private static readonly Color ThemeRedBg = Color.FromArgb(69, 10, 10);         // #450A0A
        private static readonly Color ThemeBlue = Color.FromArgb(59, 130, 246);        // #3B82F6
        private static readonly Color ThemeBlueDark = Color.FromArgb(37, 99, 235);     // #2563EB
        private static readonly Color ThemeAmber = Color.FromArgb(245, 158, 11);       // #F59E0B
        private static readonly Color ThemeText = Color.FromArgb(248, 250, 252);       // #F8FAFC
        private static readonly Color ThemeMuted = Color.FromArgb(148, 163, 184);      // #94A3B8

        private const string SettingsRegPath = @"Software\RobloxDPITurbo";
        private const string RelativeBlacklistDisplay = @"lists\roblox_discord_only.txt";
        private const int MaxLogLines = 600;
        private const int LogTrimLines = 150;

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        private float _dpiScale = 1.0f;

        private readonly bool _isAutoStart;
        private readonly DpiEngine _engine;
        private readonly ConcurrentQueue<string> _logQueue;
        private readonly ToolTip _toolTip;
        private readonly string _blacklistPath;

        private Icon _appIcon;
        private Bitmap _headerLogo;
        private System.Windows.Forms.Timer _uiTimer;
        private System.Windows.Forms.Timer _pingTimer;
        private NotifyIcon _notifyIcon;
        private ContextMenuStrip _trayMenu;
        private ToolStripMenuItem _trayToggleItem;

        private bool _isInitializing;
        private bool _forceExit;
        private bool _trayTipShown;
        private bool _benchmarkRunning;
        private bool _dnsActionRunning;
        private bool _visualRunning;
        private int _pingInFlight;
        private int _activeTabIndex;

        // Header Controls
        private Label _lblStatusBadge;
        private Panel _statusBadgePanel;
        private Button _btnStartStop;
        private ComboBox _cboProfile;
        private ComboBox _cboDns;
        private Label _lblUptime;

        // Telemetry Controls
        private Label _lblPingValue;
        private Label _lblPingSub;
        private Label _lblTlsValue;
        private Label _lblTlsSub;
        private Label _lblDnsValue;
        private Label _lblDnsSub;
        private Label _lblSniValue;
        private Label _lblSniSub;

        // Tab Header & Content Panels
        private Button _btnTabLog;
        private Button _btnTabBenchmark;
        private Button _btnTabSettings;
        private Panel _panelTabLog;
        private Panel _panelTabBenchmark;
        private Panel _panelTabSettings;

        // Tab 1: Log
        private RichTextBox _rtbLog;
        private Button _btnClearLog;
        private Button _btnFlushPrewarm;

        // Tab 2: Benchmark
        private DarkDataGridView _dgvBenchmark;
        private Button _btnRunBenchmark;
        private Label _lblBenchmarkSummary;

        // Tab 3: Domain List & Settings
        private CheckBox _chkAutoStart;
        private CheckBox _chkMinimizeToTray;
        private TextBox _txtDomainList;
        private Label _lblDomainCount;
        private Button _btnSaveList;
        private Button _btnReloadList;

        public MainForm()
            : this(false)
        {
        }

        public MainForm(bool isAutoStart)
        {
            _isAutoStart = isAutoStart;
            _isInitializing = true;
            _engine = new DpiEngine();
            _logQueue = new ConcurrentQueue<string>();
            _toolTip = new ToolTip();
            _blacklistPath = ResolveBlacklistPath();

            InitializeWindow();
            BuildLayout();
            BuildTrayIcon();
            BindEvents();
            LoadPreferences();
            LoadDomainList(false);

            _lblSniSub.Text = "Profil: " + GetSelectedModeShortLabel();
            _lblPingSub.Text = "DNS: " + GetSelectedDnsEndpointString();

            _isInitializing = false;

            if (_isAutoStart)
            {
                this.WindowState = FormWindowState.Minimized;
                this.ShowInTaskbar = false;
                this.Opacity = 0.0;
            }
        }

        private int Dpi(int px)
        {
            return (int)Math.Round(px * _dpiScale);
        }

        private int MeasureButtonWidth(string text, Font font, int minLogicalPx, int extraLogicalPx)
        {
            Size sz = TextRenderer.MeasureText(text, font);
            int measured = sz.Width + Dpi(extraLogicalPx);
            int minScaled = Dpi(minLogicalPx);
            return measured > minScaled ? measured : minScaled;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try
            {
                int useImmersiveDarkMode = 1;
                // 20 = Windows 10 20H1+ & Windows 11; 19 = Windows 10 1809-1909
                if (DwmSetWindowAttribute(this.Handle, 20, ref useImmersiveDarkMode, sizeof(int)) != 0)
                {
                    DwmSetWindowAttribute(this.Handle, 19, ref useImmersiveDarkMode, sizeof(int));
                }
            }
            catch
            {
            }
        }

        private static string ResolveBlacklistPath()
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string candidate = Path.Combine(baseDir, "lists", "roblox_discord_only.txt");
            if (File.Exists(candidate))
            {
                return candidate;
            }

            string cwdCandidate = Path.Combine(Directory.GetCurrentDirectory(), "lists", "roblox_discord_only.txt");
            if (File.Exists(cwdCandidate))
            {
                return cwdCandidate;
            }

            return candidate;
        }

        private void InitializeWindow()
        {
            try
            {
                using (Graphics g = this.CreateGraphics())
                {
                    _dpiScale = Math.Max(1.0f, g.DpiX / 96.0f);
                }
            }
            catch
            {
                _dpiScale = 1.0f;
            }

            _appIcon = AppIcon.CreateShieldIcon();
            _headerLogo = AppIcon.CreateShieldBitmap(Dpi(38));

            Rectangle workArea = Screen.PrimaryScreen != null
                ? Screen.PrimaryScreen.WorkingArea
                : new Rectangle(0, 0, 1280, 800);

            int targetW = Math.Min(Dpi(1080), Math.Max(640, workArea.Width - 20));
            int targetH = Math.Min(Dpi(740), Math.Max(480, workArea.Height - 20));
            int minW = Math.Min(Dpi(940), targetW);
            int minH = Math.Min(Dpi(620), targetH);

            this.Text = "RobloxDPI Turbo — Native Engine";
            this.Icon = _appIcon;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.MinimumSize = new Size(minW, minH);
            this.Size = new Size(targetW, targetH);
            this.BackColor = ThemeBg;
            this.ForeColor = ThemeText;
            this.Font = new Font("Segoe UI", 9.5F, FontStyle.Regular);
            this.DoubleBuffered = true;
            this.SetStyle(
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.UserPaint,
                true);

            _toolTip.BackColor = ThemeSurface;
            _toolTip.ForeColor = ThemeText;
            _toolTip.InitialDelay = 300;
        }

        private void BuildLayout()
        {
            Panel rootContainer = new Panel();
            rootContainer.Dock = DockStyle.Fill;
            rootContainer.BackColor = ThemeBg;
            rootContainer.Padding = new Padding(Dpi(16), Dpi(14), Dpi(16), Dpi(14));
            this.Controls.Add(rootContainer);

            // 1. Header Card
            CardPanel headerCard = BuildHeaderCard();
            headerCard.Dock = DockStyle.Top;
            headerCard.Height = Dpi(132);

            Panel spacer1 = new Panel();
            spacer1.Dock = DockStyle.Top;
            spacer1.Height = Dpi(12);
            spacer1.BackColor = ThemeBg;

            // 2. Telemetry Cards Strip
            TableLayoutPanel telemetryStrip = BuildTelemetryStrip();
            telemetryStrip.Dock = DockStyle.Top;
            telemetryStrip.Height = Dpi(98);

            Panel spacer2 = new Panel();
            spacer2.Dock = DockStyle.Top;
            spacer2.Height = Dpi(12);
            spacer2.BackColor = ThemeBg;

            // 3. Tabs Section
            Panel tabsRoot = BuildTabsSection();
            tabsRoot.Dock = DockStyle.Fill;

            // WinForms Dock order: Fill first, then Bottom->Top in reverse visual order
            rootContainer.Controls.Add(tabsRoot);
            rootContainer.Controls.Add(spacer2);
            rootContainer.Controls.Add(telemetryStrip);
            rootContainer.Controls.Add(spacer1);
            rootContainer.Controls.Add(headerCard);
        }

        private CardPanel BuildHeaderCard()
        {
            CardPanel card = new CardPanel();
            card.BackColor = ThemeSurface;
            card.BorderColor = ThemeBorder;
            card.Padding = new Padding(Dpi(16), Dpi(12), Dpi(16), Dpi(12));

            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.ColumnCount = 1;
            layout.RowCount = 2;
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, Dpi(58)));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            layout.BackColor = Color.Transparent;

            // Row 1: Title + Status Badge + Toggle Button
            Panel topRow = new Panel();
            topRow.Dock = DockStyle.Fill;
            topRow.BackColor = Color.Transparent;

            int logoSz = Dpi(38);
            PictureBox picLogo = new PictureBox();
            picLogo.Image = _headerLogo;
            picLogo.Size = new Size(logoSz, logoSz);
            picLogo.Location = new Point(0, Dpi(7));
            picLogo.SizeMode = PictureBoxSizeMode.Zoom;
            picLogo.BackColor = Color.Transparent;

            Label lblTitle = new Label();
            lblTitle.Text = "RobloxDPI Turbo — Native Engine";
            lblTitle.Font = new Font("Segoe UI", 14.5F, FontStyle.Bold);
            lblTitle.ForeColor = ThemeText;
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(logoSz + Dpi(10), Dpi(3));
            lblTitle.BackColor = Color.Transparent;

            Label lblSubtitle = new Label();
            lblSubtitle.Text = "WinDivert 2.2 x64 Çekirdek Motoru  •  SNI Parçalama & Düşük Gecikme";
            lblSubtitle.Font = new Font("Segoe UI", 8.75F, FontStyle.Regular);
            lblSubtitle.ForeColor = ThemeMuted;
            lblSubtitle.AutoSize = true;
            lblSubtitle.Location = new Point(logoSz + Dpi(12), Dpi(31));
            lblSubtitle.BackColor = Color.Transparent;

            Font startBtnFont = new Font("Segoe UI", 10.0F, FontStyle.Bold);
            int startBtnW = MeasureButtonWidth("MOTORU BAŞLAT", startBtnFont, 176, 32);
            int startBtnH = Dpi(42);

            _btnStartStop = new Button();
            _btnStartStop.Text = "MOTORU BAŞLAT";
            _btnStartStop.Size = new Size(startBtnW, startBtnH);
            _btnStartStop.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _btnStartStop.Location = new Point(topRow.Width - startBtnW, Dpi(5));
            _btnStartStop.FlatStyle = FlatStyle.Flat;
            _btnStartStop.FlatAppearance.BorderSize = 0;
            _btnStartStop.BackColor = ThemeEmerald;
            _btnStartStop.ForeColor = Color.White;
            _btnStartStop.Font = startBtnFont;
            _btnStartStop.Cursor = Cursors.Hand;

            Font badgeFont = new Font("Segoe UI", 9.0F, FontStyle.Bold);
            int badgeW = MeasureButtonWidth("●  AKTİF / ÇALIŞIYOR", badgeFont, 168, 28);
            int badgeH = Dpi(36);

            _statusBadgePanel = new Panel();
            _statusBadgePanel.Size = new Size(badgeW, badgeH);
            _statusBadgePanel.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _statusBadgePanel.Location = new Point(topRow.Width - startBtnW - Dpi(12) - badgeW, Dpi(8));
            _statusBadgePanel.BackColor = ThemeRedBg;
            _statusBadgePanel.Paint += StatusBadge_Paint;

            _lblStatusBadge = new Label();
            _lblStatusBadge.Dock = DockStyle.Fill;
            _lblStatusBadge.Text = "●  KAPALI";
            _lblStatusBadge.TextAlign = ContentAlignment.MiddleCenter;
            _lblStatusBadge.Font = badgeFont;
            _lblStatusBadge.ForeColor = ThemeRed;
            _lblStatusBadge.BackColor = Color.Transparent;
            _statusBadgePanel.Controls.Add(_lblStatusBadge);

            topRow.Controls.Add(picLogo);
            topRow.Controls.Add(lblTitle);
            topRow.Controls.Add(lblSubtitle);
            topRow.Controls.Add(_statusBadgePanel);
            topRow.Controls.Add(_btnStartStop);

            // Row 2: Profile ComboBox + DNS ComboBox + Uptime (DPI-safe horizontal flow)
            Panel bottomRow = new Panel();
            bottomRow.Dock = DockStyle.Fill;
            bottomRow.BackColor = Color.Transparent;
            bottomRow.Padding = new Padding(0, Dpi(6), 0, 0);

            Label lblProfile = new Label();
            lblProfile.Text = "Çalışma Profili:";
            lblProfile.ForeColor = ThemeMuted;
            lblProfile.Font = new Font("Segoe UI", 9.0F, FontStyle.Bold);
            lblProfile.AutoSize = true;
            lblProfile.Location = new Point(0, Dpi(12));
            lblProfile.BackColor = Color.Transparent;

            int profCboX = lblProfile.PreferredWidth + Dpi(10);
            _cboProfile = CreateDarkComboBox(Dpi(268));
            _cboProfile.Location = new Point(profCboX, Dpi(7));
            _cboProfile.Items.Add(new ProfileOption(DpiMode.ZeroStutterAutoTtl, "Sıfır Donma Modu [Auto-TTL]"));
            _cboProfile.Items.Add(new ProfileOption(DpiMode.PureFragmentation, "Saf Parçalama Modu [Sıfır Sahte Paket]"));
            _cboProfile.Items.Add(new ProfileOption(DpiMode.ClassicFixedTtl5, "Klasik Mod [TTL=5]"));
            _cboProfile.Items.Add(new ProfileOption(DpiMode.FilteredRobloxDiscord, "Sadece Roblox & Discord Filtreli Mod"));
            _cboProfile.SelectedIndex = 0;

            int dnsLblX = _cboProfile.Right + Dpi(14);
            Label lblDns = new Label();
            lblDns.Text = "DNS Sunucusu:";
            lblDns.ForeColor = ThemeMuted;
            lblDns.Font = new Font("Segoe UI", 9.0F, FontStyle.Bold);
            lblDns.AutoSize = true;
            lblDns.Location = new Point(dnsLblX, Dpi(12));
            lblDns.BackColor = Color.Transparent;

            int dnsCboX = dnsLblX + lblDns.PreferredWidth + Dpi(10);
            _cboDns = CreateDarkComboBox(Dpi(248));
            _cboDns.Location = new Point(dnsCboX, Dpi(7));
            _cboDns.Items.Add(new DnsOption("Cloudflare (1.1.1.1)", "1.1.1.1", 53));
            _cboDns.Items.Add(new DnsOption("Quad9 (9.9.9.9)", "9.9.9.9", 53));
            _cboDns.Items.Add(new DnsOption("AdGuard (94.140.14.140)", "94.140.14.140", 53));
            _cboDns.Items.Add(new DnsOption("AdGuard Port 5353 (94.140.14.140:5353)", "94.140.14.140", 5353));
            _cboDns.SelectedIndex = 0;

            Font uptimeFont = new Font("Segoe UI", 9.0F, FontStyle.Regular);
            int uptimeW = MeasureButtonWidth("Çalışma Süresi: 00:00:00", uptimeFont, 176, 12);
            _lblUptime = new Label();
            _lblUptime.Text = "Durum: Kapalı";
            _lblUptime.ForeColor = ThemeMuted;
            _lblUptime.Font = uptimeFont;
            _lblUptime.TextAlign = ContentAlignment.MiddleRight;
            _lblUptime.AutoSize = false;
            _lblUptime.Size = new Size(uptimeW, Dpi(26));
            _lblUptime.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _lblUptime.Location = new Point(bottomRow.Width - uptimeW, Dpi(9));
            _lblUptime.BackColor = Color.Transparent;

            bottomRow.Controls.Add(lblProfile);
            bottomRow.Controls.Add(_cboProfile);
            bottomRow.Controls.Add(lblDns);
            bottomRow.Controls.Add(_cboDns);
            bottomRow.Controls.Add(_lblUptime);

            layout.Controls.Add(topRow, 0, 0);
            layout.Controls.Add(bottomRow, 0, 1);
            card.Controls.Add(layout);

            return card;
        }

        private TableLayoutPanel BuildTelemetryStrip()
        {
            TableLayoutPanel strip = new TableLayoutPanel();
            strip.ColumnCount = 4;
            strip.RowCount = 1;
            strip.BackColor = ThemeBg;
            strip.Margin = new Padding(0);
            strip.Padding = new Padding(0);

            for (int i = 0; i < 4; i++)
            {
                strip.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25.0F));
            }
            strip.RowStyles.Add(new RowStyle(SizeType.Percent, 100.0F));

            int gap = Dpi(10);
            CardPanel card1 = CreateTelemetryCard("tr.rbxcdn.com CDN Ping", ThemeBlue, out _lblPingValue, out _lblPingSub);
            _lblPingValue.Text = "Ölçülüyor...";
            _lblPingSub.Text = "DNS: 1.1.1.1";
            card1.Margin = new Padding(0, 0, gap, 0);

            CardPanel card2 = CreateTelemetryCard("Parçalanan TLS (SNI)", ThemeEmerald, out _lblTlsValue, out _lblTlsSub);
            _lblTlsValue.Text = "0";
            _lblTlsSub.Text = "HTTP: 0  •  Sahte: 0";
            card2.Margin = new Padding(0, 0, gap, 0);

            CardPanel card3 = CreateTelemetryCard("Yönlendirilen DNS", ThemeBlue, out _lblDnsValue, out _lblDnsSub);
            _lblDnsValue.Text = "0";
            _lblDnsSub.Text = "Toplam Paket: 0";
            card3.Margin = new Padding(0, 0, gap, 0);

            CardPanel card4 = CreateTelemetryCard("Son Yakalanan Alan Adı", ThemeEmerald, out _lblSniValue, out _lblSniSub);
            _lblSniValue.Text = "Bekleniyor...";
            _lblSniValue.Font = new Font("Segoe UI", 12.0F, FontStyle.Bold);
            _lblSniValue.AutoEllipsis = true;
            _lblSniSub.Text = "Profil: Auto-TTL";
            card4.Margin = new Padding(0);

            strip.Controls.Add(card1, 0, 0);
            strip.Controls.Add(card2, 1, 0);
            strip.Controls.Add(card3, 2, 0);
            strip.Controls.Add(card4, 3, 0);

            return strip;
        }

        private CardPanel CreateTelemetryCard(string title, Color accentColor, out Label valueLabel, out Label subLabel)
        {
            CardPanel card = new CardPanel();
            card.Dock = DockStyle.Fill;
            card.BackColor = ThemeSurface;
            card.BorderColor = ThemeBorder;
            card.AccentTopColor = accentColor;
            card.Padding = new Padding(Dpi(14), Dpi(12), Dpi(14), Dpi(10));

            Label lblTitle = new Label();
            lblTitle.Text = title;
            lblTitle.ForeColor = ThemeMuted;
            lblTitle.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            lblTitle.Dock = DockStyle.Top;
            lblTitle.Height = Dpi(20);
            lblTitle.BackColor = Color.Transparent;

            valueLabel = new Label();
            valueLabel.Text = "-";
            valueLabel.ForeColor = ThemeText;
            valueLabel.Font = new Font("Segoe UI", 16.0F, FontStyle.Bold);
            valueLabel.Dock = DockStyle.Fill;
            valueLabel.TextAlign = ContentAlignment.MiddleLeft;
            valueLabel.BackColor = Color.Transparent;

            subLabel = new Label();
            subLabel.Text = "";
            subLabel.ForeColor = ThemeMuted;
            subLabel.Font = new Font("Segoe UI", 8.0F, FontStyle.Regular);
            subLabel.Dock = DockStyle.Bottom;
            subLabel.Height = Dpi(18);
            subLabel.AutoEllipsis = true;
            subLabel.BackColor = Color.Transparent;

            card.Controls.Add(valueLabel);
            card.Controls.Add(subLabel);
            card.Controls.Add(lblTitle);

            return card;
        }

        private Panel BuildTabsSection()
        {
            Panel tabsRoot = new Panel();
            tabsRoot.BackColor = ThemeBg;

            // Custom dark tab header strip
            Panel tabHeaderBar = new Panel();
            tabHeaderBar.Dock = DockStyle.Top;
            tabHeaderBar.Height = Dpi(42);
            tabHeaderBar.BackColor = ThemeBg;

            int tabGap = Dpi(6);
            _btnTabLog = CreateTabButton("Canlı Paket & Motor Günlüğü", 0, 238);
            _btnTabLog.Location = new Point(0, 0);

            _btnTabBenchmark = CreateTabButton("DNS & CDN Hız Testi", 1, 200);
            _btnTabBenchmark.Location = new Point(_btnTabLog.Right + tabGap, 0);

            _btnTabSettings = CreateTabButton("Alan Adı Listesi & Ayarlar", 2, 224);
            _btnTabSettings.Location = new Point(_btnTabBenchmark.Right + tabGap, 0);

            tabHeaderBar.Controls.Add(_btnTabLog);
            tabHeaderBar.Controls.Add(_btnTabBenchmark);
            tabHeaderBar.Controls.Add(_btnTabSettings);

            CardPanel tabContentHost = new CardPanel();
            tabContentHost.Dock = DockStyle.Fill;
            tabContentHost.BackColor = ThemeSurface;
            tabContentHost.BorderColor = ThemeBorder;
            tabContentHost.Padding = new Padding(Dpi(14));

            _panelTabLog = BuildLogTabPanel();
            _panelTabBenchmark = BuildBenchmarkTabPanel();
            _panelTabSettings = BuildSettingsTabPanel();

            _panelTabLog.Dock = DockStyle.Fill;
            _panelTabBenchmark.Dock = DockStyle.Fill;
            _panelTabSettings.Dock = DockStyle.Fill;

            tabContentHost.Controls.Add(_panelTabSettings);
            tabContentHost.Controls.Add(_panelTabBenchmark);
            tabContentHost.Controls.Add(_panelTabLog);

            tabsRoot.Controls.Add(tabContentHost);
            tabsRoot.Controls.Add(tabHeaderBar);

            SelectTab(0);
            return tabsRoot;
        }

        private Button CreateTabButton(string text, int tagIndex, int minLogicalWidth)
        {
            Button btn = new Button();
            btn.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            btn.Text = text;
            btn.Tag = tagIndex;
            btn.Size = new Size(MeasureButtonWidth(text, btn.Font, minLogicalWidth, 34), Dpi(40));
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 0;
            btn.Cursor = Cursors.Hand;
            btn.BackColor = ThemeBg;
            btn.ForeColor = ThemeMuted;
            btn.Paint += TabButton_Paint;
            return btn;
        }

        private void TabButton_Paint(object sender, PaintEventArgs e)
        {
            Button btn = sender as Button;
            if (btn == null)
            {
                return;
            }

            int idx = GetTabIndex(btn);
            bool isActive = (idx == _activeTabIndex);

            if (isActive)
            {
                using (Pen borderPen = new Pen(ThemeBorder, 1))
                {
                    e.Graphics.DrawLine(borderPen, 0, 0, btn.Width - 1, 0);
                    e.Graphics.DrawLine(borderPen, 0, 0, 0, btn.Height - 1);
                    e.Graphics.DrawLine(borderPen, btn.Width - 1, 0, btn.Width - 1, btn.Height - 1);
                }
                using (SolidBrush accent = new SolidBrush(ThemeEmerald))
                {
                    e.Graphics.FillRectangle(accent, 1, 0, btn.Width - 2, 3);
                }
            }
        }

        private int GetTabIndex(Button btn)
        {
            if (btn == _btnTabLog) return 0;
            if (btn == _btnTabBenchmark) return 1;
            return 2;
        }

        private Panel BuildLogTabPanel()
        {
            Panel panel = new Panel();
            panel.BackColor = ThemeSurface;

            Panel toolbar = new Panel();
            toolbar.Dock = DockStyle.Top;
            toolbar.Height = Dpi(44);
            toolbar.BackColor = ThemeSurface;

            Label lblHint = new Label();
            lblHint.Text = "Gerçek zamanlı WinDivert paket işleme ve motor olay akışı";
            lblHint.ForeColor = ThemeMuted;
            lblHint.Font = new Font("Segoe UI", 9.0F, FontStyle.Regular);
            lblHint.AutoSize = true;
            lblHint.Location = new Point(0, Dpi(9));
            lblHint.BackColor = Color.Transparent;

            _btnFlushPrewarm = CreateActionButton("DNS Önbelleğini Temizle & Isıt", ThemeBlue, 232, 34);
            _btnFlushPrewarm.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _btnFlushPrewarm.Location = new Point(toolbar.Width - _btnFlushPrewarm.Width, Dpi(1));

            _btnClearLog = CreateActionButton("Günlüğü Temizle", ThemeHover, 138, 34);
            _btnClearLog.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _btnClearLog.Location = new Point(toolbar.Width - _btnFlushPrewarm.Width - Dpi(10) - _btnClearLog.Width, Dpi(1));

            toolbar.Controls.Add(lblHint);
            toolbar.Controls.Add(_btnClearLog);
            toolbar.Controls.Add(_btnFlushPrewarm);

            CardPanel logBoxFrame = new CardPanel();
            logBoxFrame.Dock = DockStyle.Fill;
            logBoxFrame.BackColor = ThemeInputBg;
            logBoxFrame.BorderColor = ThemeBorder;
            logBoxFrame.Padding = new Padding(Dpi(10));

            _rtbLog = new RichTextBox();
            _rtbLog.Dock = DockStyle.Fill;
            _rtbLog.ReadOnly = true;
            _rtbLog.BorderStyle = BorderStyle.None;
            _rtbLog.BackColor = ThemeInputBg;
            _rtbLog.ForeColor = Color.FromArgb(226, 232, 240);
            _rtbLog.Font = new Font("Consolas", 9.25F, FontStyle.Regular);
            _rtbLog.WordWrap = false;
            _rtbLog.DetectUrls = false;
            _rtbLog.HideSelection = false;
            _rtbLog.ScrollBars = RichTextBoxScrollBars.Both;

            logBoxFrame.Controls.Add(_rtbLog);

            panel.Controls.Add(logBoxFrame);
            panel.Controls.Add(toolbar);

            return panel;
        }

        private Panel BuildBenchmarkTabPanel()
        {
            Panel panel = new Panel();
            panel.BackColor = ThemeSurface;

            Panel toolbar = new Panel();
            toolbar.Dock = DockStyle.Top;
            toolbar.Height = Dpi(46);
            toolbar.BackColor = ThemeSurface;

            _btnRunBenchmark = CreateActionButton("Hız Testini Başlat", ThemeBlue, 172, 34);
            _btnRunBenchmark.Location = new Point(0, Dpi(2));

            _lblBenchmarkSummary = new Label();
            _lblBenchmarkSummary.Text = "Cloudflare, Quad9, AdGuard (53 & 5353), Google ve Yandex DNS sunucularını tr.rbxcdn.com ve www.roblox.com üzerinde test eder.";
            _lblBenchmarkSummary.ForeColor = ThemeMuted;
            _lblBenchmarkSummary.Font = new Font("Segoe UI", 9.0F, FontStyle.Regular);
            _lblBenchmarkSummary.Location = new Point(_btnRunBenchmark.Right + Dpi(14), Dpi(8));
            _lblBenchmarkSummary.Size = new Size(toolbar.Width - _btnRunBenchmark.Right - Dpi(18), Dpi(24));
            _lblBenchmarkSummary.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            _lblBenchmarkSummary.AutoEllipsis = true;
            _lblBenchmarkSummary.BackColor = Color.Transparent;

            toolbar.Controls.Add(_btnRunBenchmark);
            toolbar.Controls.Add(_lblBenchmarkSummary);

            CardPanel gridFrame = new CardPanel();
            gridFrame.Dock = DockStyle.Fill;
            gridFrame.BackColor = ThemeInputBg;
            gridFrame.BorderColor = ThemeBorder;
            gridFrame.Padding = new Padding(1);

            _dgvBenchmark = new DarkDataGridView();
            _dgvBenchmark.Dock = DockStyle.Fill;
            _dgvBenchmark.BorderStyle = BorderStyle.None;
            _dgvBenchmark.BackgroundColor = ThemeInputBg;
            _dgvBenchmark.GridColor = ThemeBorder;
            _dgvBenchmark.EnableHeadersVisualStyles = false;
            _dgvBenchmark.RowHeadersVisible = false;
            _dgvBenchmark.AllowUserToAddRows = false;
            _dgvBenchmark.AllowUserToDeleteRows = false;
            _dgvBenchmark.AllowUserToResizeRows = false;
            _dgvBenchmark.ReadOnly = true;
            _dgvBenchmark.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            _dgvBenchmark.MultiSelect = false;
            _dgvBenchmark.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            _dgvBenchmark.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            _dgvBenchmark.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
            _dgvBenchmark.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            _dgvBenchmark.ColumnHeadersHeight = Dpi(34);
            _dgvBenchmark.RowTemplate.Height = Dpi(30);

            _dgvBenchmark.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(22, 32, 50);
            _dgvBenchmark.ColumnHeadersDefaultCellStyle.ForeColor = ThemeText;
            _dgvBenchmark.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9.0F, FontStyle.Bold);
            _dgvBenchmark.ColumnHeadersDefaultCellStyle.SelectionBackColor = Color.FromArgb(22, 32, 50);
            _dgvBenchmark.ColumnHeadersDefaultCellStyle.Padding = new Padding(Dpi(6), 0, Dpi(6), 0);

            _dgvBenchmark.DefaultCellStyle.BackColor = ThemeInputBg;
            _dgvBenchmark.DefaultCellStyle.ForeColor = ThemeText;
            _dgvBenchmark.DefaultCellStyle.Font = new Font("Segoe UI", 9.0F, FontStyle.Regular);
            _dgvBenchmark.DefaultCellStyle.SelectionBackColor = Color.FromArgb(30, 58, 95);
            _dgvBenchmark.DefaultCellStyle.SelectionForeColor = ThemeText;
            _dgvBenchmark.DefaultCellStyle.Padding = new Padding(Dpi(6), 0, Dpi(6), 0);

            _dgvBenchmark.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(15, 23, 42);
            _dgvBenchmark.AlternatingRowsDefaultCellStyle.ForeColor = ThemeText;
            _dgvBenchmark.AlternatingRowsDefaultCellStyle.SelectionBackColor = Color.FromArgb(30, 58, 95);
            _dgvBenchmark.AlternatingRowsDefaultCellStyle.SelectionForeColor = ThemeText;

            AddGridColumn("colProvider", "Sağlayıcı", 16);
            AddGridColumn("colDnsIp", "DNS IP", 15);
            AddGridColumn("colDomain", "Test Alan Adı", 19);
            AddGridColumn("colResolvedIp", "Çözümlenen IP", 15);
            AddGridColumn("colDnsMs", "DNS Süresi", 11);
            AddGridColumn("colPingMs", "CDN / Ping", 10);
            AddGridColumn("colStatus", "Durum", 14);

            gridFrame.Controls.Add(_dgvBenchmark);

            panel.Controls.Add(gridFrame);
            panel.Controls.Add(toolbar);

            return panel;
        }

        private void AddGridColumn(string name, string header, float weight)
        {
            DataGridViewTextBoxColumn col = new DataGridViewTextBoxColumn();
            col.Name = name;
            col.HeaderText = header;
            col.FillWeight = weight;
            col.SortMode = DataGridViewColumnSortMode.NotSortable;
            _dgvBenchmark.Columns.Add(col);
        }

        private Panel BuildSettingsTabPanel()
        {
            Panel panel = new Panel();
            panel.BackColor = ThemeSurface;

            // Top settings card
            CardPanel settingsCard = new CardPanel();
            settingsCard.Dock = DockStyle.Top;
            settingsCard.Height = Dpi(126);
            settingsCard.BackColor = Color.FromArgb(22, 32, 50);
            settingsCard.BorderColor = ThemeBorder;
            settingsCard.Padding = new Padding(Dpi(14), Dpi(10), Dpi(14), Dpi(10));

            Label lblSettingsHeader = new Label();
            lblSettingsHeader.Text = "Başlangıç ve Sistem Tepsisi Ayarları";
            lblSettingsHeader.ForeColor = ThemeText;
            lblSettingsHeader.Font = new Font("Segoe UI", 9.75F, FontStyle.Bold);
            lblSettingsHeader.AutoSize = true;
            lblSettingsHeader.Location = new Point(Dpi(14), Dpi(10));
            lblSettingsHeader.BackColor = Color.Transparent;

            _chkAutoStart = new CheckBox();
            _chkAutoStart.Text = "Windows Açılışında Otomatik Başlat (Yönetici Görevi)";
            _chkAutoStart.ForeColor = ThemeText;
            _chkAutoStart.Font = new Font("Segoe UI", 9.25F, FontStyle.Regular);
            _chkAutoStart.AutoSize = true;
            _chkAutoStart.Location = new Point(Dpi(14), Dpi(38));
            _chkAutoStart.BackColor = Color.Transparent;
            _chkAutoStart.Cursor = Cursors.Hand;

            _chkMinimizeToTray = new CheckBox();
            _chkMinimizeToTray.Text = "Kapatırken Sistem Tepsisine (Tray) Küçült";
            _chkMinimizeToTray.ForeColor = ThemeText;
            _chkMinimizeToTray.Font = new Font("Segoe UI", 9.25F, FontStyle.Regular);
            _chkMinimizeToTray.AutoSize = true;
            _chkMinimizeToTray.Checked = true;
            _chkMinimizeToTray.Location = new Point(Dpi(14), Dpi(66));
            _chkMinimizeToTray.BackColor = Color.Transparent;
            _chkMinimizeToTray.Cursor = Cursors.Hand;

            Label lblAutoNote = new Label();
            lblAutoNote.Text = "Otomatik başlatma Görev Zamanlayıcı ile yönetici yetkisinde ve sistem tepsisinde başlar.";
            lblAutoNote.ForeColor = ThemeMuted;
            lblAutoNote.Font = new Font("Segoe UI", 8.25F, FontStyle.Regular);
            lblAutoNote.AutoSize = true;
            lblAutoNote.Location = new Point(Dpi(34), Dpi(96));
            lblAutoNote.BackColor = Color.Transparent;

            settingsCard.Controls.Add(lblSettingsHeader);
            settingsCard.Controls.Add(_chkAutoStart);
            settingsCard.Controls.Add(_chkMinimizeToTray);
            settingsCard.Controls.Add(lblAutoNote);

            Panel spacer = new Panel();
            spacer.Dock = DockStyle.Top;
            spacer.Height = Dpi(12);
            spacer.BackColor = ThemeSurface;

            // Domain List Editor Section
            Panel editorSection = new Panel();
            editorSection.Dock = DockStyle.Fill;
            editorSection.BackColor = ThemeSurface;

            Panel editorToolbar = new Panel();
            editorToolbar.Dock = DockStyle.Top;
            editorToolbar.Height = Dpi(40);
            editorToolbar.BackColor = ThemeSurface;

            _lblDomainCount = new Label();
            _lblDomainCount.Text = "Filtreli Mod Alan Adı Listesi (lists\\roblox_discord_only.txt)";
            _lblDomainCount.ForeColor = ThemeMuted;
            _lblDomainCount.Font = new Font("Segoe UI", 9.0F, FontStyle.Bold);
            _lblDomainCount.AutoSize = true;
            _lblDomainCount.Location = new Point(0, Dpi(9));
            _lblDomainCount.BackColor = Color.Transparent;

            _btnSaveList = CreateActionButton("Listeyi Kaydet", ThemeEmerald, 134, 32);
            _btnSaveList.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _btnSaveList.Location = new Point(editorToolbar.Width - _btnSaveList.Width, Dpi(2));

            _btnReloadList = CreateActionButton("Yenile", ThemeHover, 102, 32);
            _btnReloadList.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _btnReloadList.Location = new Point(editorToolbar.Width - _btnSaveList.Width - Dpi(10) - _btnReloadList.Width, Dpi(2));

            editorToolbar.Controls.Add(_lblDomainCount);
            editorToolbar.Controls.Add(_btnReloadList);
            editorToolbar.Controls.Add(_btnSaveList);

            CardPanel editorFrame = new CardPanel();
            editorFrame.Dock = DockStyle.Fill;
            editorFrame.BackColor = ThemeInputBg;
            editorFrame.BorderColor = ThemeBorder;
            editorFrame.Padding = new Padding(Dpi(10));

            _txtDomainList = new TextBox();
            _txtDomainList.Dock = DockStyle.Fill;
            _txtDomainList.Multiline = true;
            _txtDomainList.AcceptsReturn = true;
            _txtDomainList.WordWrap = false;
            _txtDomainList.ScrollBars = ScrollBars.Both;
            _txtDomainList.BorderStyle = BorderStyle.None;
            _txtDomainList.BackColor = ThemeInputBg;
            _txtDomainList.ForeColor = ThemeText;
            _txtDomainList.Font = new Font("Consolas", 9.5F, FontStyle.Regular);

            editorFrame.Controls.Add(_txtDomainList);

            editorSection.Controls.Add(editorFrame);
            editorSection.Controls.Add(editorToolbar);

            panel.Controls.Add(editorSection);
            panel.Controls.Add(spacer);
            panel.Controls.Add(settingsCard);

            return panel;
        }

        private ComboBox CreateDarkComboBox(int width)
        {
            ComboBox cbo = new ComboBox();
            cbo.Width = width;
            cbo.DropDownStyle = ComboBoxStyle.DropDownList;
            cbo.DrawMode = DrawMode.OwnerDrawFixed;
            cbo.FlatStyle = FlatStyle.Flat;
            cbo.BackColor = ThemeInputBg;
            cbo.ForeColor = ThemeText;
            cbo.Font = new Font("Segoe UI", 9.25F, FontStyle.Regular);
            cbo.ItemHeight = Dpi(24);
            cbo.Cursor = Cursors.Hand;

            cbo.DrawItem += delegate(object sender, DrawItemEventArgs e)
            {
                ComboBox box = sender as ComboBox;
                if (box == null || e.Index < 0)
                {
                    return;
                }

                bool isEdit = (e.State & DrawItemState.ComboBoxEdit) == DrawItemState.ComboBoxEdit;
                bool selected = !isEdit && (e.State & DrawItemState.Selected) == DrawItemState.Selected;
                Color bg = selected ? Color.FromArgb(30, 58, 95) : ThemeInputBg;
                Color fg = ThemeText;

                using (SolidBrush bgBrush = new SolidBrush(bg))
                {
                    e.Graphics.FillRectangle(bgBrush, e.Bounds);
                }

                string itemText = box.GetItemText(box.Items[e.Index]);
                TextRenderer.DrawText(
                    e.Graphics,
                    itemText,
                    box.Font,
                    new Rectangle(e.Bounds.X + 6, e.Bounds.Y, e.Bounds.Width - 10, e.Bounds.Height),
                    fg,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
            };

            return cbo;
        }

        private Button CreateActionButton(string text, Color backColor, int minLogicalWidth, int logicalHeight)
        {
            Button btn = new Button();
            btn.Font = new Font("Segoe UI", 9.0F, FontStyle.Bold);
            btn.Text = text;
            btn.Size = new Size(MeasureButtonWidth(text, btn.Font, minLogicalWidth, 26), Dpi(logicalHeight));
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 0;
            btn.BackColor = backColor;
            btn.ForeColor = Color.White;
            btn.Cursor = Cursors.Hand;
            return btn;
        }

        private void BuildTrayIcon()
        {
            _trayMenu = new ContextMenuStrip();
            _trayMenu.Renderer = new DarkToolStripRenderer();
            _trayMenu.ShowImageMargin = false;
            _trayMenu.BackColor = ThemeSurface;
            _trayMenu.ForeColor = ThemeText;
            _trayMenu.Font = new Font("Segoe UI", 9.25F, FontStyle.Regular);

            ToolStripMenuItem itemShow = new ToolStripMenuItem("Uygulamayı Göster");
            itemShow.Font = new Font("Segoe UI", 9.25F, FontStyle.Bold);
            itemShow.Click += delegate(object sender, EventArgs e) { ShowFromTray(); };

            _trayToggleItem = new ToolStripMenuItem("Motoru Başlat / Durdur");
            _trayToggleItem.Click += delegate(object sender, EventArgs e) { ToggleEngine(false); };

            ToolStripMenuItem itemDns = new ToolStripMenuItem("DNS Önbelleğini Temizle & Isıt");
            itemDns.Click += delegate(object sender, EventArgs e) { RunDnsFlushAndPrewarm(); };

            ToolStripMenuItem itemExit = new ToolStripMenuItem("Tamamen Çıkış");
            itemExit.ForeColor = ThemeRed;
            itemExit.Click += delegate(object sender, EventArgs e) { ExitApplication(); };

            _trayMenu.Items.Add(itemShow);
            _trayMenu.Items.Add(_trayToggleItem);
            _trayMenu.Items.Add(itemDns);
            _trayMenu.Items.Add(new ToolStripSeparator());
            _trayMenu.Items.Add(itemExit);

            _notifyIcon = new NotifyIcon();
            _notifyIcon.Icon = _appIcon;
            _notifyIcon.Text = "RobloxDPI Turbo — Kapalı";
            _notifyIcon.ContextMenuStrip = _trayMenu;
            _notifyIcon.Visible = true;
            _notifyIcon.DoubleClick += delegate(object sender, EventArgs e) { ShowFromTray(); };
        }

        private void BindEvents()
        {
            _btnStartStop.Click += delegate(object sender, EventArgs e) { ToggleEngine(false); };

            _btnTabLog.Click += delegate(object sender, EventArgs e) { SelectTab(0); };
            _btnTabBenchmark.Click += delegate(object sender, EventArgs e) { SelectTab(1); };
            _btnTabSettings.Click += delegate(object sender, EventArgs e) { SelectTab(2); };

            _btnClearLog.Click += delegate(object sender, EventArgs e)
            {
                _rtbLog.Clear();
                QueueLog("[BİLGİ] Günlük temizlendi.");
            };
            _btnFlushPrewarm.Click += delegate(object sender, EventArgs e) { RunDnsFlushAndPrewarm(); };
            _btnRunBenchmark.Click += delegate(object sender, EventArgs e) { RunBenchmarkAsync(); };
            _btnSaveList.Click += delegate(object sender, EventArgs e) { SaveDomainList(); };
            _btnReloadList.Click += delegate(object sender, EventArgs e) { LoadDomainList(true); };
            _txtDomainList.TextChanged += delegate(object sender, EventArgs e) { UpdateDomainCountLabel(); };

            _cboProfile.SelectedIndexChanged += OnConfigSelectionChanged;
            _cboDns.SelectedIndexChanged += OnConfigSelectionChanged;
            _chkAutoStart.CheckedChanged += OnAutoStartCheckedChanged;
            _chkMinimizeToTray.CheckedChanged += delegate(object sender, EventArgs e)
            {
                if (!_isInitializing)
                {
                    SavePreferences();
                }
            };

            _engine.OnLog += Engine_OnLog;
            _engine.OnSniDetected += Engine_OnSniDetected;

            _uiTimer = new System.Windows.Forms.Timer();
            _uiTimer.Interval = 500;
            _uiTimer.Tick += UiTimer_Tick;

            _pingTimer = new System.Windows.Forms.Timer();
            _pingTimer.Interval = 10000;
            _pingTimer.Tick += delegate(object sender, EventArgs e)
            {
                if (this.Visible && this.WindowState != FormWindowState.Minimized)
                {
                    TriggerBackgroundCdnPing();
                }
            };

            this.Load += MainForm_Load;
            this.Shown += MainForm_Shown;
            this.FormClosing += MainForm_FormClosing;
        }

        private void MainForm_Load(object sender, EventArgs e)
        {
            _uiTimer.Start();
            _pingTimer.Start();

            QueueLog("[BİLGİ] RobloxDPI Turbo Native Engine başlatıldı.");
            QueueLog("[BİLGİ] Alan adı listesi: " + RelativeBlacklistDisplay);

            TriggerBackgroundCdnPing();

            if (_isAutoStart)
            {
                QueueLog("[OTO-BAŞLAT] --autostart parametresi algılandı; motor otomatik başlatılıyor...");
                ToggleEngine(true);
            }
        }

        private void MainForm_Shown(object sender, EventArgs e)
        {
            if (_isAutoStart)
            {
                this.Hide();
                this.Opacity = 1.0;
            }
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (!_forceExit && e.CloseReason == CloseReason.UserClosing && _chkMinimizeToTray.Checked)
            {
                e.Cancel = true;
                this.Hide();
                this.ShowInTaskbar = false;

                if (!_trayTipShown && _notifyIcon != null)
                {
                    _trayTipShown = true;
                    _notifyIcon.ShowBalloonTip(
                        2500,
                        "RobloxDPI Turbo",
                        "Uygulama sistem tepsisinde çalışmaya devam ediyor.",
                        ToolTipIcon.Info);
                }
                return;
            }

            ShutdownAndCleanup();
        }

        private void ExitApplication()
        {
            _forceExit = true;
            this.Close();
        }

        private void ShutdownAndCleanup()
        {
            try
            {
                if (_uiTimer != null)
                {
                    _uiTimer.Stop();
                }
                if (_pingTimer != null)
                {
                    _pingTimer.Stop();
                }
            }
            catch
            {
            }

            try
            {
                if (_engine.IsRunning)
                {
                    _engine.Stop();
                }
                _engine.Dispose();
            }
            catch
            {
            }

            try
            {
                if (_notifyIcon != null)
                {
                    _notifyIcon.Visible = false;
                    _notifyIcon.Dispose();
                    _notifyIcon = null;
                }
            }
            catch
            {
            }
        }

        private void ShowFromTray()
        {
            this.ShowInTaskbar = true;
            this.Opacity = 1.0;
            if (!this.Visible)
            {
                this.Show();
            }
            if (this.WindowState == FormWindowState.Minimized)
            {
                this.WindowState = FormWindowState.Normal;
            }
            this.BringToFront();
            this.Activate();
            FlushLogQueue();
            RefreshTelemetryNow();
            TriggerBackgroundCdnPing();
        }

        private void SelectTab(int index)
        {
            _activeTabIndex = index;

            _panelTabLog.Visible = (index == 0);
            _panelTabBenchmark.Visible = (index == 1);
            _panelTabSettings.Visible = (index == 2);

            StyleTabButton(_btnTabLog, index == 0);
            StyleTabButton(_btnTabBenchmark, index == 1);
            StyleTabButton(_btnTabSettings, index == 2);
        }

        private static void StyleTabButton(Button btn, bool active)
        {
            btn.BackColor = active ? ThemeSurface : ThemeBg;
            btn.ForeColor = active ? ThemeText : ThemeMuted;
            btn.Invalidate();
        }

        private DpiMode GetSelectedMode()
        {
            ProfileOption opt = _cboProfile.SelectedItem as ProfileOption;
            if (opt != null)
            {
                return opt.Mode;
            }
            return DpiMode.ZeroStutterAutoTtl;
        }

        private string GetSelectedModeShortLabel()
        {
            DpiMode mode = GetSelectedMode();
            switch (mode)
            {
                case DpiMode.ZeroStutterAutoTtl:
                    return "Auto-TTL";
                case DpiMode.PureFragmentation:
                    return "Saf Parçalama";
                case DpiMode.ClassicFixedTtl5:
                    return "Klasik TTL=5";
                case DpiMode.FilteredRobloxDiscord:
                    return "Roblox & Discord";
                default:
                    return "Auto-TTL";
            }
        }

        private string GetSelectedDnsIp()
        {
            DnsOption opt = _cboDns.SelectedItem as DnsOption;
            if (opt != null)
            {
                return opt.Ip;
            }
            return "1.1.1.1";
        }

        private ushort GetSelectedDnsPort()
        {
            DnsOption opt = _cboDns.SelectedItem as DnsOption;
            if (opt != null)
            {
                return opt.Port;
            }
            return 53;
        }

        private string GetSelectedDnsEndpointString()
        {
            DnsOption opt = _cboDns.SelectedItem as DnsOption;
            if (opt != null)
            {
                return opt.EndpointString;
            }
            return "1.1.1.1";
        }

        private void OnConfigSelectionChanged(object sender, EventArgs e)
        {
            if (_isInitializing)
            {
                return;
            }

            SavePreferences();
            _lblSniSub.Text = "Profil: " + GetSelectedModeShortLabel();

            if (_engine.IsRunning)
            {
                QueueLog("[BİLGİ] Profil/DNS değişikliği algılandı; motor yeniden başlatılıyor...");
                _engine.Stop();
                StartEngineInternal(false);
            }
            else
            {
                TriggerBackgroundCdnPing();
            }
        }

        private void ToggleEngine(bool silentOnError)
        {
            if (_engine.IsRunning)
            {
                _engine.Stop();
                QueueLog("[MOTOR] WinDivert DPI motoru durduruldu.");
                UpdateRunningVisualState(false);
                TriggerBackgroundCdnPing();
            }
            else
            {
                StartEngineInternal(silentOnError);
            }
        }

        private void StartEngineInternal(bool silentOnError)
        {
            DpiMode mode = GetSelectedMode();
            string dnsIp = GetSelectedDnsIp();
            ushort dnsPort = GetSelectedDnsPort();
            string dnsEndpoint = GetSelectedDnsEndpointString();

            if (mode == DpiMode.FilteredRobloxDiscord && !File.Exists(_blacklistPath))
            {
                string missingMsg = "Alan adı listesi bulunamadı: " + RelativeBlacklistDisplay;
                QueueLog("[HATA] " + missingMsg);
                if (!silentOnError)
                {
                    MessageBox.Show(missingMsg, "RobloxDPI Turbo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                UpdateRunningVisualState(false);
                return;
            }

            DpiEngineConfig cfg = new DpiEngineConfig();
            cfg.Mode = mode;
            cfg.DnsIpv4 = dnsIp;
            cfg.DnsPort = dnsPort;
            cfg.BlacklistFilePath = _blacklistPath;
            cfg.PrewarmDnsOnStart = true;

            string errorMessage;
            bool ok = _engine.Start(cfg, out errorMessage);
            if (!ok)
            {
                string errText = string.IsNullOrEmpty(errorMessage) ? "Bilinmeyen başlatma hatası." : errorMessage;
                QueueLog("[HATA] Motor başlatılamadı: " + errText);
                UpdateRunningVisualState(false);

                if (silentOnError)
                {
                    if (_notifyIcon != null)
                    {
                        _notifyIcon.ShowBalloonTip(4000, "RobloxDPI Turbo — Başlatma Hatası", errText, ToolTipIcon.Error);
                    }
                }
                else
                {
                    MessageBox.Show(
                        "DPI motoru başlatılamadı:\n\n" + errText,
                        "RobloxDPI Turbo — Hata",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                }
                return;
            }

            QueueLog(string.Format("[AKTİF] Motor başlatıldı. Profil: {0} | DNS: {1}", _cboProfile.Text, dnsEndpoint));
            UpdateRunningVisualState(true);
            RefreshTelemetryNow();
            TriggerBackgroundCdnPing();
        }

        private void UpdateRunningVisualState(bool isRunning)
        {
            _visualRunning = isRunning;
            if (isRunning)
            {
                _lblStatusBadge.Text = "●  AKTİF / ÇALIŞIYOR";
                _lblStatusBadge.ForeColor = ThemeEmerald;
                _statusBadgePanel.BackColor = ThemeEmeraldBg;
                _statusBadgePanel.Invalidate();

                _btnStartStop.Text = "DURDUR";
                _btnStartStop.BackColor = ThemeRed;

                if (_trayToggleItem != null)
                {
                    _trayToggleItem.Text = "Motoru Durdur";
                }
                if (_notifyIcon != null)
                {
                    _notifyIcon.Text = "RobloxDPI Turbo — Aktif";
                }
            }
            else
            {
                _lblStatusBadge.Text = "●  KAPALI";
                _lblStatusBadge.ForeColor = ThemeRed;
                _statusBadgePanel.BackColor = ThemeRedBg;
                _statusBadgePanel.Invalidate();

                _btnStartStop.Text = "MOTORU BAŞLAT";
                _btnStartStop.BackColor = ThemeEmerald;
                _lblUptime.Text = "Durum: Kapalı";

                if (_trayToggleItem != null)
                {
                    _trayToggleItem.Text = "Motoru Başlat";
                }
                if (_notifyIcon != null)
                {
                    _notifyIcon.Text = "RobloxDPI Turbo — Kapalı";
                }
            }
        }

        private void StatusBadge_Paint(object sender, PaintEventArgs e)
        {
            Color borderColor = _visualRunning ? ThemeEmerald : ThemeRed;
            using (Pen p = new Pen(borderColor, 1))
            {
                e.Graphics.DrawRectangle(p, 0, 0, _statusBadgePanel.Width - 1, _statusBadgePanel.Height - 1);
            }
        }

        private void Engine_OnLog(string message)
        {
            QueueLog(message);
        }

        private void Engine_OnSniDetected(string sniDomain)
        {
            // Snapshot polling updates the SNI card at 500ms without flooding UI thread
        }

        private void QueueLog(string message)
        {
            if (string.IsNullOrEmpty(message))
            {
                return;
            }

            string formatted;
            if (message.Length >= 10 && message[0] == '[' && char.IsDigit(message[1]))
            {
                formatted = message;
            }
            else
            {
                formatted = string.Format("[{0:HH:mm:ss}] {1}", DateTime.Now, message);
            }

            if (_logQueue.Count < 800)
            {
                _logQueue.Enqueue(formatted);
            }
        }

        private void UiTimer_Tick(object sender, EventArgs e)
        {
            if (!this.Visible || this.WindowState == FormWindowState.Minimized)
            {
                string discard;
                while (_logQueue.Count > 500 && _logQueue.TryDequeue(out discard))
                {
                }
                return;
            }

            FlushLogQueue();
            RefreshTelemetryNow();
        }

        private void RefreshTelemetryNow()
        {
            DpiStatsSnapshot snap = _engine.GetSnapshot();
            if (snap == null)
            {
                return;
            }

            bool engineRunning = snap.IsRunning;
            if (engineRunning && _btnStartStop.Text == "MOTORU BAŞLAT")
            {
                UpdateRunningVisualState(true);
            }
            else if (!engineRunning && _btnStartStop.Text == "DURDUR")
            {
                UpdateRunningVisualState(false);
            }

            _lblTlsValue.Text = snap.TlsHandshakesFragmented.ToString("N0");
            _lblTlsSub.Text = string.Format(
                "HTTP: {0:N0}  •  Sahte: {1:N0}",
                snap.HttpRequestsFragmented,
                snap.FakePacketsSent);

            _lblDnsValue.Text = snap.DnsQueriesRedirected.ToString("N0");
            _lblDnsSub.Text = string.Format("Toplam Paket: {0:N0}", snap.TotalPacketsProcessed);

            string sni = string.IsNullOrEmpty(snap.LastSniDomain) ? "Bekleniyor..." : snap.LastSniDomain;
            if (_lblSniValue.Text != sni)
            {
                _lblSniValue.Text = sni;
                _toolTip.SetToolTip(_lblSniValue, sni);
            }
            _lblSniSub.Text = "Profil: " + GetSelectedModeShortLabel();

            if (snap.IsRunning && snap.StartTimeUtc != DateTime.MinValue)
            {
                TimeSpan elapsed = DateTime.UtcNow - snap.StartTimeUtc;
                if (elapsed < TimeSpan.Zero)
                {
                    elapsed = TimeSpan.Zero;
                }
                _lblUptime.Text = string.Format(
                    "Çalışma Süresi: {0:00}:{1:00}:{2:00}",
                    (int)elapsed.TotalHours,
                    elapsed.Minutes,
                    elapsed.Seconds);
            }
            else
            {
                _lblUptime.Text = "Durum: Kapalı";
            }
        }

        private void FlushLogQueue()
        {
            if (_rtbLog == null || _rtbLog.IsDisposed || _logQueue.IsEmpty)
            {
                return;
            }

            List<string> batch = new List<string>(64);
            string line;
            while (batch.Count < 80 && _logQueue.TryDequeue(out line))
            {
                batch.Add(line);
            }

            if (batch.Count == 0)
            {
                return;
            }

            _rtbLog.SuspendLayout();
            try
            {
                // Trim older lines if log buffer grows too large
                if (_rtbLog.Lines.Length > MaxLogLines)
                {
                    int charCut = 0;
                    string[] lines = _rtbLog.Lines;
                    int removeCount = Math.Min(LogTrimLines, lines.Length - 100);
                    if (removeCount > 0)
                    {
                        for (int i = 0; i < removeCount; i++)
                        {
                            charCut += lines[i].Length + 1;
                        }
                        if (charCut > 0 && charCut < _rtbLog.TextLength)
                        {
                            _rtbLog.ReadOnly = false;
                            _rtbLog.Select(0, charCut);
                            _rtbLog.SelectedText = string.Empty;
                            _rtbLog.ReadOnly = true;
                        }
                    }
                }

                for (int i = 0; i < batch.Count; i++)
                {
                    string item = batch[i];
                    Color color = ResolveLogColor(item);
                    _rtbLog.SelectionStart = _rtbLog.TextLength;
                    _rtbLog.SelectionLength = 0;
                    _rtbLog.SelectionColor = color;
                    _rtbLog.AppendText(item + Environment.NewLine);
                }

                _rtbLog.SelectionStart = _rtbLog.TextLength;
                _rtbLog.ScrollToCaret();
            }
            finally
            {
                _rtbLog.ResumeLayout();
            }
        }

        private static Color ResolveLogColor(string line)
        {
            string lower = line.ToLowerInvariant();
            if (lower.Contains("[hata]") || lower.Contains("başarısız") || lower.Contains("error") || lower.Contains("hata:"))
            {
                return ThemeRed;
            }
            if (lower.Contains("[aktif]") || lower.Contains("[ok]") || lower.Contains("başlatıldı") || lower.Contains("başarılı") || lower.Contains("tamamlandı"))
            {
                return ThemeEmerald;
            }
            if (lower.Contains("[uyarı]") || lower.Contains("durduruldu") || lower.Contains("warning"))
            {
                return ThemeAmber;
            }
            if (lower.Contains("[dns") || lower.Contains("[sni") || lower.Contains("[test]") || lower.Contains("[oto-başlat]"))
            {
                return Color.FromArgb(96, 165, 250);
            }
            return Color.FromArgb(226, 232, 240);
        }

        private void TriggerBackgroundCdnPing()
        {
            if (Interlocked.CompareExchange(ref _pingInFlight, 1, 0) != 0)
            {
                return;
            }

            string dnsEndpoint = GetSelectedDnsEndpointString();

            Task.Run(delegate
            {
                DnsBenchmarkRow row = null;
                try
                {
                    row = NetworkTools.MeasureHostViaDns("CDN", dnsEndpoint, "tr.rbxcdn.com", 1000, 800);
                }
                catch
                {
                    row = null;
                }
                finally
                {
                    Interlocked.Exchange(ref _pingInFlight, 0);
                }

                if (this.IsDisposed || !this.IsHandleCreated)
                {
                    return;
                }

                try
                {
                    this.BeginInvoke(new Action(delegate
                    {
                        if (this.IsDisposed)
                        {
                            return;
                        }

                        if (row != null && row.Success)
                        {
                            if (row.PingMs.HasValue)
                            {
                                int ms = row.PingMs.Value;
                                _lblPingValue.Text = string.Format("{0} ms", ms);
                                _lblPingValue.ForeColor = ms < 65 ? ThemeEmerald : (ms < 120 ? ThemeAmber : ThemeRed);
                            }
                            else if (row.DnsMs.HasValue)
                            {
                                _lblPingValue.Text = string.Format("DNS {0} ms", row.DnsMs.Value);
                                _lblPingValue.ForeColor = ThemeBlue;
                            }
                            else
                            {
                                _lblPingValue.Text = "Çözümlendi";
                                _lblPingValue.ForeColor = ThemeEmerald;
                            }

                            string ipText = string.IsNullOrEmpty(row.ResolvedIp) ? "-" : row.ResolvedIp;
                            _lblPingSub.Text = string.Format("IP: {0}  •  DNS: {1}", ipText, dnsEndpoint);
                        }
                        else
                        {
                            _lblPingValue.Text = "Erişim Yok";
                            _lblPingValue.ForeColor = ThemeRed;
                            _lblPingSub.Text = string.Format("DNS: {0}  •  {1}", dnsEndpoint, row != null ? row.StatusText : "Zaman aşımı");
                        }
                    }));
                }
                catch
                {
                }
            });
        }

        private void RunDnsFlushAndPrewarm()
        {
            if (_dnsActionRunning)
            {
                return;
            }

            _dnsActionRunning = true;
            _btnFlushPrewarm.Enabled = false;
            _btnFlushPrewarm.Text = "DNS Temizleniyor & Isıtılıyor...";

            string dnsEndpoint = GetSelectedDnsEndpointString();
            QueueLog(string.Format("[DNS] Önbellek temizleniyor ve Roblox CDN/API alan adları ısıtılıyor (DNS: {0})...", dnsEndpoint));

            Task.Run(delegate
            {
                try
                {
                    NetworkTools.FlushDnsCache(delegate(string msg) { QueueLog(msg); });
                    Task prewarmTask = NetworkTools.PrewarmRobloxDnsAsync(dnsEndpoint, delegate(string msg) { QueueLog(msg); });
                    if (prewarmTask != null)
                    {
                        prewarmTask.Wait();
                    }
                    QueueLog("[OK] DNS önbelleği temizlendi ve Roblox alan adları ısıtıldı.");
                }
                catch (Exception ex)
                {
                    QueueLog("[HATA] DNS temizleme/ısıtma hatası: " + ex.Message);
                }

                if (this.IsDisposed || !this.IsHandleCreated)
                {
                    return;
                }

                try
                {
                    this.BeginInvoke(new Action(delegate
                    {
                        _dnsActionRunning = false;
                        _btnFlushPrewarm.Enabled = true;
                        _btnFlushPrewarm.Text = "DNS Önbelleğini Temizle & Isıt";
                        FlushLogQueue();
                        TriggerBackgroundCdnPing();
                    }));
                }
                catch
                {
                }
            });
        }

        private void RunBenchmarkAsync()
        {
            if (_benchmarkRunning)
            {
                return;
            }

            _benchmarkRunning = true;
            _btnRunBenchmark.Enabled = false;
            _btnRunBenchmark.Text = "Test Ediliyor...";
            _lblBenchmarkSummary.Text = "Tüm DNS sağlayıcıları paralel olarak test ediliyor, lütfen bekleyin...";
            _lblBenchmarkSummary.ForeColor = ThemeBlue;
            _dgvBenchmark.Rows.Clear();

            QueueLog("[TEST] DNS & CDN Hız Testi başlatıldı...");

            Task.Run(delegate
            {
                List<DnsBenchmarkRow> results = null;
                string errorText = null;
                try
                {
                    results = NetworkTools.RunFullBenchmark(delegate(string msg) { QueueLog(msg); });
                }
                catch (Exception ex)
                {
                    errorText = ex.Message;
                }

                if (this.IsDisposed || !this.IsHandleCreated)
                {
                    return;
                }

                try
                {
                    this.BeginInvoke(new Action(delegate
                    {
                        if (this.IsDisposed)
                        {
                            return;
                        }

                        _benchmarkRunning = false;
                        _btnRunBenchmark.Enabled = true;
                        _btnRunBenchmark.Text = "Hız Testini Başlat";

                        if (!string.IsNullOrEmpty(errorText))
                        {
                            _lblBenchmarkSummary.Text = "Test hatası: " + errorText;
                            _lblBenchmarkSummary.ForeColor = ThemeRed;
                            QueueLog("[HATA] Hız testi başarısız: " + errorText);
                            return;
                        }

                        PopulateBenchmarkGrid(results);
                    }));
                }
                catch
                {
                }
            });
        }

        private void PopulateBenchmarkGrid(List<DnsBenchmarkRow> results)
        {
            _dgvBenchmark.Rows.Clear();
            if (results == null || results.Count == 0)
            {
                _lblBenchmarkSummary.Text = "Test sonucu alınamadı.";
                _lblBenchmarkSummary.ForeColor = ThemeAmber;
                return;
            }

            DnsBenchmarkRow bestCdn = null;

            for (int i = 0; i < results.Count; i++)
            {
                DnsBenchmarkRow row = results[i];
                string dnsMsText = row.DnsMs.HasValue ? string.Format("{0} ms", row.DnsMs.Value) : "-";
                string pingMsText = row.PingMs.HasValue ? string.Format("{0} ms", row.PingMs.Value) : "-";
                string resolvedIp = string.IsNullOrEmpty(row.ResolvedIp) ? "-" : row.ResolvedIp;
                string statusText = string.IsNullOrEmpty(row.StatusText) ? (row.Success ? "Başarılı" : "Başarısız") : row.StatusText;

                int rowIdx = _dgvBenchmark.Rows.Add(
                    row.ProviderName,
                    row.DnsIp,
                    row.Domain,
                    resolvedIp,
                    dnsMsText,
                    pingMsText,
                    statusText);

                DataGridViewRow gridRow = _dgvBenchmark.Rows[rowIdx];
                gridRow.Cells[6].Style.ForeColor = row.Success ? ThemeEmerald : ThemeRed;

                if (row.PingMs.HasValue)
                {
                    int p = row.PingMs.Value;
                    gridRow.Cells[5].Style.ForeColor = p < 65 ? ThemeEmerald : (p < 120 ? ThemeAmber : ThemeRed);
                }

                if (row.Success && string.Equals(row.Domain, "tr.rbxcdn.com", StringComparison.OrdinalIgnoreCase))
                {
                    int score = (row.PingMs.HasValue ? row.PingMs.Value : 9999) + (row.DnsMs.HasValue ? row.DnsMs.Value : 999);
                    int bestScore = bestCdn == null
                        ? int.MaxValue
                        : (bestCdn.PingMs.HasValue ? bestCdn.PingMs.Value : 9999) + (bestCdn.DnsMs.HasValue ? bestCdn.DnsMs.Value : 999);

                    if (score < bestScore)
                    {
                        bestCdn = row;
                    }
                }
            }

            if (bestCdn != null)
            {
                string bestPing = bestCdn.PingMs.HasValue ? string.Format("{0} ms ping", bestCdn.PingMs.Value) : "erişim var";
                string bestDns = bestCdn.DnsMs.HasValue ? string.Format("{0} ms DNS", bestCdn.DnsMs.Value) : "";
                _lblBenchmarkSummary.Text = string.Format(
                    "En hızlı CDN sonucu: {0} ({1}) — {2}, {3}",
                    bestCdn.ProviderName,
                    bestCdn.DnsIp,
                    bestPing,
                    bestDns);
                _lblBenchmarkSummary.ForeColor = ThemeEmerald;
                QueueLog(string.Format("[OK] Hız testi tamamlandı. Önerilen: {0} ({1})", bestCdn.ProviderName, bestCdn.DnsIp));
            }
            else
            {
                _lblBenchmarkSummary.Text = "Test tamamlandı; ayrıntılar tabloda listelendi.";
                _lblBenchmarkSummary.ForeColor = ThemeMuted;
            }
        }

        private void LoadDomainList(bool logAction)
        {
            try
            {
                if (!File.Exists(_blacklistPath))
                {
                    _txtDomainList.Text = string.Empty;
                    _lblDomainCount.Text = "Liste dosyası bulunamadı: " + RelativeBlacklistDisplay;
                    if (logAction)
                    {
                        QueueLog("[UYARI] Alan adı listesi dosyası bulunamadı: " + RelativeBlacklistDisplay);
                    }
                    return;
                }

                string content = File.ReadAllText(_blacklistPath, Encoding.UTF8);
                _txtDomainList.Text = content;
                UpdateDomainCountLabel();

                if (logAction)
                {
                    QueueLog("[OK] Alan adı listesi diskten yenilendi.");
                }
            }
            catch (Exception ex)
            {
                if (logAction)
                {
                    QueueLog("[HATA] Alan adı listesi okunamadı: " + ex.Message);
                }
                MessageBox.Show("Alan adı listesi okunamadı:\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void SaveDomainList()
        {
            try
            {
                string dir = Path.GetDirectoryName(_blacklistPath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                string[] rawLines = _txtDomainList.Text.Split(new string[] { "\r\n", "\n" }, StringSplitOptions.None);
                List<string> cleanLines = new List<string>(rawLines.Length);
                for (int i = 0; i < rawLines.Length; i++)
                {
                    string trimmed = rawLines[i].Trim();
                    if (!string.IsNullOrEmpty(trimmed))
                    {
                        cleanLines.Add(trimmed);
                    }
                }

                string normalized = string.Join(Environment.NewLine, cleanLines.ToArray());
                if (cleanLines.Count > 0)
                {
                    normalized += Environment.NewLine;
                }

                File.WriteAllText(_blacklistPath, normalized, new UTF8Encoding(false));
                _txtDomainList.Text = normalized;
                UpdateDomainCountLabel();

                QueueLog(string.Format("[OK] Alan adı listesi kaydedildi ({0} satır).", cleanLines.Count));

                if (_engine.IsRunning && GetSelectedMode() == DpiMode.FilteredRobloxDiscord)
                {
                    QueueLog("[BİLGİ] Filtreli mod aktif olduğu için yeni liste ile motor yeniden başlatılıyor...");
                    _engine.Stop();
                    StartEngineInternal(false);
                }
                else
                {
                    MessageBox.Show(
                        string.Format("Alan adı listesi başarıyla kaydedildi ({0} kayıt).", cleanLines.Count),
                        "RobloxDPI Turbo",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                QueueLog("[HATA] Alan adı listesi kaydedilemedi: " + ex.Message);
                MessageBox.Show("Liste kaydedilemedi:\n" + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void UpdateDomainCountLabel()
        {
            string[] lines = _txtDomainList.Text.Split(new string[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
            int count = 0;
            for (int i = 0; i < lines.Length; i++)
            {
                string t = lines[i].Trim();
                if (!string.IsNullOrEmpty(t) && !t.StartsWith("#"))
                {
                    count++;
                }
            }
            _lblDomainCount.Text = string.Format("Filtreli Mod Alan Adı Listesi (lists\\roblox_discord_only.txt) — {0} alan adı", count);
        }

        private void OnAutoStartCheckedChanged(object sender, EventArgs e)
        {
            if (_isInitializing)
            {
                return;
            }

            bool wantEnable = _chkAutoStart.Checked;
            string error;
            bool ok = NetworkTools.SetAutoStart(wantEnable, Application.ExecutablePath, out error);
            if (!ok)
            {
                _isInitializing = true;
                _chkAutoStart.Checked = !wantEnable;
                _isInitializing = false;

                string errMsg = string.IsNullOrEmpty(error) ? "Görev Zamanlayıcı güncellenemedi." : error;
                QueueLog("[HATA] Otomatik başlatma ayarı değiştirilemedi: " + errMsg);
                MessageBox.Show(
                    "Otomatik başlatma ayarı uygulanamadı:\n\n" + errMsg,
                    "RobloxDPI Turbo — Hata",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                return;
            }

            QueueLog(wantEnable
                ? "[OK] Windows açılışında otomatik başlatma (Yönetici Görevi) etkinleştirildi."
                : "[BİLGİ] Windows açılışında otomatik başlatma devre dışı bırakıldı.");
        }

        private void LoadPreferences()
        {
            try
            {
                _chkAutoStart.Checked = NetworkTools.IsAutoStartEnabled();
            }
            catch
            {
                _chkAutoStart.Checked = false;
            }

            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(SettingsRegPath, false))
                {
                    if (key != null)
                    {
                        object modeVal = key.GetValue("ProfileIndex");
                        if (modeVal is int)
                        {
                            int idx = (int)modeVal;
                            if (idx >= 0 && idx < _cboProfile.Items.Count)
                            {
                                _cboProfile.SelectedIndex = idx;
                            }
                        }

                        object dnsVal = key.GetValue("DnsIndex");
                        if (dnsVal is int)
                        {
                            int idx = (int)dnsVal;
                            if (idx >= 0 && idx < _cboDns.Items.Count)
                            {
                                _cboDns.SelectedIndex = idx;
                            }
                        }

                        object trayVal = key.GetValue("MinimizeToTray");
                        if (trayVal is int)
                        {
                            _chkMinimizeToTray.Checked = ((int)trayVal) != 0;
                        }
                    }
                }
            }
            catch
            {
                // Ignore registry preference read errors
            }
        }

        private void SavePreferences()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(SettingsRegPath))
                {
                    if (key != null)
                    {
                        key.SetValue("ProfileIndex", _cboProfile.SelectedIndex, RegistryValueKind.DWord);
                        key.SetValue("DnsIndex", _cboDns.SelectedIndex, RegistryValueKind.DWord);
                        key.SetValue("MinimizeToTray", _chkMinimizeToTray.Checked ? 1 : 0, RegistryValueKind.DWord);
                    }
                }
            }
            catch
            {
                // Non-critical
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                ShutdownAndCleanup();
                if (_toolTip != null)
                {
                    _toolTip.Dispose();
                }
                if (_trayMenu != null)
                {
                    _trayMenu.Dispose();
                }
                if (_uiTimer != null)
                {
                    _uiTimer.Dispose();
                }
                if (_pingTimer != null)
                {
                    _pingTimer.Dispose();
                }
                if (_headerLogo != null)
                {
                    _headerLogo.Dispose();
                }
                if (_appIcon != null)
                {
                    _appIcon.Dispose();
                }
            }
            base.Dispose(disposing);
        }

        private sealed class ProfileOption
        {
            public readonly DpiMode Mode;
            public readonly string DisplayName;

            public ProfileOption(DpiMode mode, string displayName)
            {
                Mode = mode;
                DisplayName = displayName;
            }

            public override string ToString()
            {
                return DisplayName;
            }
        }

        private sealed class DnsOption
        {
            public readonly string DisplayName;
            public readonly string Ip;
            public readonly ushort Port;

            public DnsOption(string displayName, string ip, ushort port)
            {
                DisplayName = displayName;
                Ip = ip;
                Port = port;
            }

            public string EndpointString
            {
                get { return Port == 53 ? Ip : string.Format("{0}:{1}", Ip, Port); }
            }

            public override string ToString()
            {
                return DisplayName;
            }
        }

        private sealed class CardPanel : Panel
        {
            public Color BorderColor { get; set; }
            public Color AccentTopColor { get; set; }

            public CardPanel()
            {
                BorderColor = ThemeBorder;
                AccentTopColor = Color.Empty;
                this.DoubleBuffered = true;
                this.SetStyle(
                    ControlStyles.OptimizedDoubleBuffer |
                    ControlStyles.AllPaintingInWmPaint |
                    ControlStyles.UserPaint |
                    ControlStyles.ResizeRedraw,
                    true);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                using (Pen borderPen = new Pen(BorderColor, 1))
                {
                    e.Graphics.DrawRectangle(borderPen, 0, 0, this.Width - 1, this.Height - 1);
                }

                if (AccentTopColor != Color.Empty)
                {
                    using (SolidBrush accentBrush = new SolidBrush(AccentTopColor))
                    {
                        e.Graphics.FillRectangle(accentBrush, 1, 1, this.Width - 2, 3);
                    }
                }
            }
        }

        private sealed class DarkDataGridView : DataGridView
        {
            public DarkDataGridView()
            {
                this.DoubleBuffered = true;
            }
        }

        private sealed class DarkToolStripRenderer : ToolStripProfessionalRenderer
        {
            public DarkToolStripRenderer()
                : base(new DarkColorTable())
            {
            }

            protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
            {
                if (e.Item is ToolStripMenuItem && e.Item.ForeColor == ThemeRed)
                {
                    e.TextColor = ThemeRed;
                }
                else
                {
                    e.TextColor = ThemeText;
                }
                base.OnRenderItemText(e);
            }

            protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
            {
                int y = e.Item.Height / 2;
                using (Pen pen = new Pen(ThemeBorder))
                {
                    e.Graphics.DrawLine(pen, 8, y, e.Item.Width - 8, y);
                }
            }

            protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
            {
                using (Pen pen = new Pen(ThemeBorder))
                {
                    e.Graphics.DrawRectangle(pen, 0, 0, e.AffectedBounds.Width - 1, e.AffectedBounds.Height - 1);
                }
            }
        }

        private sealed class DarkColorTable : ProfessionalColorTable
        {
            public override Color MenuItemSelected
            {
                get { return Color.FromArgb(51, 65, 85); }
            }

            public override Color MenuItemSelectedGradientBegin
            {
                get { return Color.FromArgb(51, 65, 85); }
            }

            public override Color MenuItemSelectedGradientEnd
            {
                get { return Color.FromArgb(51, 65, 85); }
            }

            public override Color MenuItemBorder
            {
                get { return ThemeBorder; }
            }

            public override Color MenuBorder
            {
                get { return ThemeBorder; }
            }

            public override Color ToolStripDropDownBackground
            {
                get { return ThemeSurface; }
            }
        }
    }
}
