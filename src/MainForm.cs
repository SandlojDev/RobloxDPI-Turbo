using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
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

        private const string AppVersion = NetworkTools.CurrentVersion;
        private const string SettingsRegPath = @"Software\RobloxDPITurbo";
        private const string SettingsFileName = "settings.json";
        private const string RelativeBlacklistDisplay = @"lists\roblox_discord_only.txt";
        private const string RelativeTurkeyListDisplay = @"lists\turkiye_genel_blacklist.txt";
        private const int MaxLogLines = 600;
        private const int LogTrimLines = 150;

        // Global Hotkey: Ctrl + Shift + D
        private const int HotkeyId = 0x5244;
        private const uint ModControl = 0x0002;
        private const uint ModShift = 0x0004;
        private const uint VkD = 0x44;
        private const int WmHotkey = 0x0312;

        private static readonly string[] DefaultRobloxDomains = new string[]
        {
            "roblox.com",
            "rbxcdn.com",
            "robloxlabs.com",
            "rbx.com",
            "rblx.co",
            "apis.roblox.com",
            "assetdelivery.roblox.com",
            "auth.roblox.com",
            "avatar.roblox.com",
            "catalog.roblox.com",
            "chat.roblox.com",
            "clientsettings.roblox.com",
            "clientsettingscdn.roblox.com",
            "contentstore.roblox.com",
            "develop.roblox.com",
            "economy.roblox.com",
            "ecsv2.roblox.com",
            "ephemeralcounters.api.roblox.com",
            "friends.roblox.com",
            "gameinternationalization.roblox.com",
            "gamejoin.roblox.com",
            "gamepersistence.roblox.com",
            "games.roblox.com",
            "groups.roblox.com",
            "inventory.roblox.com",
            "itemconfiguration.roblox.com",
            "locale.roblox.com",
            "localizationtables.roblox.com",
            "lms.roblox.com",
            "metrics.roblox.com",
            "notifications.roblox.com",
            "presence.roblox.com",
            "privatemessages.roblox.com",
            "publish.roblox.com",
            "realtime.roblox.com",
            "search.roblox.com",
            "setup.roblox.com",
            "thumbnails.roblox.com",
            "trades.roblox.com",
            "translations.roblox.com",
            "users.roblox.com",
            "voice.roblox.com",
            "tr.rbxcdn.com",
            "setup.rbxcdn.com",
            "js.rbxcdn.com",
            "css.rbxcdn.com",
            "images.rbxcdn.com",
            "c0.rbxcdn.com",
            "c1.rbxcdn.com",
            "c2.rbxcdn.com",
            "c3.rbxcdn.com",
            "c4.rbxcdn.com",
            "c5.rbxcdn.com",
            "c6.rbxcdn.com",
            "c7.rbxcdn.com",
            "t0.rbxcdn.com",
            "t1.rbxcdn.com",
            "t2.rbxcdn.com",
            "t3.rbxcdn.com",
            "t4.rbxcdn.com",
            "t5.rbxcdn.com",
            "t6.rbxcdn.com",
            "t7.rbxcdn.com"
        };

        private static readonly string[] DefaultDiscordDomains = new string[]
        {
            "discord.com",
            "discordapp.com",
            "discordapp.net",
            "discord.gg",
            "discord.media",
            "discordcdn.com",
            "discordstatus.com",
            "dis.gd"
        };

        private static readonly string[] DefaultTurkeyExtraDomains = new string[]
        {
            "wattpad.com",
            "wattpad.net",
            "pastebin.com",
            "imgur.com",
            "prnt.sc",
            "prntscr.com",
            "app.prntscr.com"
        };

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        private float _dpiScale = 1.0f;

        private readonly bool _isAutoStart;
        private readonly DpiEngine _engine;
        private readonly ConcurrentQueue<string> _logQueue;
        private readonly ToolTip _toolTip;
        private readonly string _blacklistPath;
        private readonly string _turkeyBlacklistPath;
        private readonly string _settingsJsonPath;

        private Icon _appIcon;
        private Icon _trayStatusIcon;
        private int _lastTrayIconState = -1;
        private Bitmap _headerLogo;
        private System.Windows.Forms.Timer _uiTimer;
        private System.Windows.Forms.Timer _pingTimer;
        private System.Windows.Forms.Timer _gameDetectTimer;
        private NotifyIcon _notifyIcon;
        private ContextMenuStrip _trayMenu;
        private ToolStripMenuItem _trayPingInfoItem;
        private ToolStripMenuItem _trayServerInfoItem;
        private ToolStripMenuItem _trayToggleItem;
        private ToolStripMenuItem _trayRestartItem;
        private ToolStripMenuItem _trayWizardItem;
        private ToolStripMenuItem _trayProfileMenu;
        private ToolStripMenuItem _trayDnsMenu;
        private ToolStripMenuItem _trayUpdateItem;

        private bool _isInitializing;
        private bool _forceExit;
        private bool _trayTipShown;
        private bool _benchmarkRunning;
        private bool _autoTuneRunning;
        private bool _dnsActionRunning;
        private bool _diagRunning;
        private bool _strategyRunning;
        private volatile bool _strategyCancelRequested;
        private bool _updateCheckRunning;
        private bool _visualRunning;
        private bool _hotkeyRegistered;
        private bool _networkEventsSubscribed;
        private bool _startedByGameMode;
        private int _gameAbsentTicks;
        private int _lastHotkeyTick;
        private DateTime _gameAutoStartCooldownUtc = DateTime.MinValue;
        private DateTime _lastAutoHealUtc = DateTime.MinValue;
        private int _pingInFlight;
        private int _serverProbeInFlight;
        private int _activeTabIndex;

        // Throughput & Live Roblox Server State
        private DateTime _prevSnapshotUtc = DateTime.MinValue;
        private long _prevTotalBytes;
        private long _prevTotalPackets;
        private string _lastThroughputText = "0.0 KB/s • 0 pkt/s";
        private string _lastPingDisplayText = "Ölçülüyor...";
        private string _lastWarnedRobloxServerIp;
        private string _customDnsSpec = string.Empty;
        private RobloxServerInfo _lastRobloxServerInfo;
        private List<DiagnosticCheckRow> _lastDiagRows;
        private List<RegionPingRow> _lastRegionRows;
        private List<StrategyTestRow> _lastStrategyRows;

        // Header Controls
        private Label _lblStatusBadge;
        private Panel _statusBadgePanel;
        private Button _btnQuickWizard;
        private Button _btnStartStop;
        private ComboBox _cboProfile;
        private ComboBox _cboDns;
        private Button _btnCustomDns;
        private Label _lblUptime;

        // Telemetry Cards & Controls
        private CardPanel _cardPing;
        private CardPanel _cardTls;
        private CardPanel _cardDns;
        private CardPanel _cardSni;
        private Label _lblPingValue;
        private Label _lblPingSub;
        private Label _lblTlsValue;
        private Label _lblTlsSub;
        private Label _lblDnsValue;
        private Label _lblDnsSub;
        private Label _lblSniValue;
        private Label _lblSniSub;
        private MiniSparklineControl _sparkPing;
        private MiniSparklineControl _sparkFlow;

        // Tab Header & Content Panels
        private Button _btnTabLog;
        private Button _btnTabBenchmark;
        private Button _btnTabSettings;
        private Button _btnTabDiagnostics;
        private Panel _panelTabLog;
        private Panel _panelTabBenchmark;
        private Panel _panelTabSettings;
        private Panel _panelTabDiagnostics;

        // Tab 1: Log
        private RichTextBox _rtbLog;
        private Button _btnClearLog;
        private Button _btnFlushPrewarm;

        // Tab 2: Benchmark & Auto-Tune
        private DarkDataGridView _dgvBenchmark;
        private Button _btnRunBenchmark;
        private Button _btnAutoTune;
        private Label _lblBenchmarkSummary;

        // Tab 3: Domain List & Settings
        private CheckBox _chkAutoStart;
        private CheckBox _chkMinimizeToTray;
        private CheckBox _chkBlockIpv6Dns;
        private CheckBox _chkDiscordRtcFix;
        private CheckBox _chkBlockQuic;
        private CheckBox _chkRandomizeSni;
        private CheckBox _chkAutoHeal;
        private CheckBox _chkGameMode;
        private CheckBox _chkGameModeAutoStop;
        private Button _btnLatencyTweaks;
        private Button _btnDefenderGuide;
        private Button _btnExportProfile;
        private Button _btnImportProfile;
        private TextBox _txtQuickAddDomain;
        private Button _btnQuickAddDomain;
        private TextBox _txtSearchDomain;
        private Label _lblSearchMatch;
        private TextBox _txtDomainList;
        private Label _lblDomainCount;
        private Button _btnSaveList;
        private Button _btnReloadList;
        private Button _btnPresetRobloxDiscord;
        private Button _btnPresetRobloxOnly;
        private Button _btnPresetDiscordOnly;
        private Button _btnPresetTurkiyeGenel;

        // Tab 4: Diagnostics, Strategy Finder & Region Ping
        private DarkDataGridView _dgvDiagnostics;
        private Button _btnRunDiagnostics;
        private Button _btnRunRegionPing;
        private Button _btnStrategyFinder;
        private Button _btnExportReport;
        private Button _btnCheckUpdate;
        private CheckBox _chkStopOnFirstPass;
        private Label _lblDiagnosticsSummary;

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
            _blacklistPath = ResolveListPath("roblox_discord_only.txt");
            _turkeyBlacklistPath = ResolveListPath("turkiye_genel_blacklist.txt");
            _settingsJsonPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, SettingsFileName);

            InitializeWindow();
            BuildLayout();
            BuildTrayIcon();
            BindEvents();
            LoadPreferences();
            RebuildTrayDnsSubmenu();
            SyncTraySelectionMenus();
            RefreshLatencyTweaksButton();
            LoadDomainList(false);

            _lblSniSub.Text = "Profil: " + GetSelectedModeShortLabel();
            _lblPingSub.Text = "DNS: " + GetSelectedDnsDisplayShort();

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
            ApplyDarkTitleBar(this.Handle);
            RegisterGlobalHotkey();
        }

        private static void ApplyDarkTitleBar(IntPtr handle)
        {
            try
            {
                int useImmersiveDarkMode = 1;
                // 20 = Windows 10 20H1+ & Windows 11; 19 = Windows 10 1809-1909
                if (DwmSetWindowAttribute(handle, 20, ref useImmersiveDarkMode, sizeof(int)) != 0)
                {
                    DwmSetWindowAttribute(handle, 19, ref useImmersiveDarkMode, sizeof(int));
                }
            }
            catch
            {
            }
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            UnregisterGlobalHotkey();
            base.OnHandleDestroyed(e);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WmHotkey && m.WParam.ToInt32() == HotkeyId)
            {
                int nowTick = Environment.TickCount;
                if (unchecked((uint)(nowTick - _lastHotkeyTick)) >= 400U)
                {
                    _lastHotkeyTick = nowTick;
                    HandleGlobalHotkeyToggle();
                }
                return;
            }

            base.WndProc(ref m);
        }

        private void RegisterGlobalHotkey()
        {
            if (_hotkeyRegistered || !this.IsHandleCreated)
            {
                return;
            }

            try
            {
                _hotkeyRegistered = RegisterHotKey(this.Handle, HotkeyId, ModControl | ModShift, VkD);
                if (!_hotkeyRegistered)
                {
                    QueueLog("[UYARI] Global kısayol (Ctrl+Shift+D) kaydedilemedi (başka uygulama kullanıyor olabilir).");
                }
            }
            catch
            {
                _hotkeyRegistered = false;
            }
        }

        private void UnregisterGlobalHotkey()
        {
            if (!_hotkeyRegistered)
            {
                return;
            }

            try
            {
                if (this.IsHandleCreated)
                {
                    UnregisterHotKey(this.Handle, HotkeyId);
                }
            }
            catch
            {
            }
            finally
            {
                _hotkeyRegistered = false;
            }
        }

        private void HandleGlobalHotkeyToggle()
        {
            bool isMinimizedOrHidden = !this.Visible || this.WindowState == FormWindowState.Minimized;
            QueueLog("[KISAYOL] Ctrl+Shift+D ile motor durumu değiştiriliyor...");
            ToggleEngine(isMinimizedOrHidden);

            if (isMinimizedOrHidden && _notifyIcon != null)
            {
                string tipText = _engine.IsRunning
                    ? "DPI Motoru Başlatıldı (Ctrl+Shift+D)"
                    : "DPI Motoru Durduruldu (Ctrl+Shift+D)";
                _notifyIcon.ShowBalloonTip(2000, "VeloDPI", tipText, ToolTipIcon.Info);
            }
        }

        private static string ResolveListPath(string fileName)
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string candidate = Path.Combine(baseDir, "lists", fileName);
            if (File.Exists(candidate))
            {
                return candidate;
            }

            string cwdCandidate = Path.Combine(Directory.GetCurrentDirectory(), "lists", fileName);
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

            this.Text = "VeloDPI v" + AppVersion + " — Akıllı Engel Aşma & Oyun Ağı Hızlandırıcı";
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
            _toolTip.ReshowDelay = 200;
            _toolTip.AutoPopDelay = 12000;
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
            telemetryStrip.Height = Dpi(114);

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

            ApplyTooltips();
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

            // Row 1: Title + Quick Wizard Button + Status Badge + Toggle Button
            Panel topRow = new Panel();
            topRow.Dock = DockStyle.Fill;
            topRow.Margin = new Padding(0);
            topRow.Width = Dpi(860);
            topRow.BackColor = Color.Transparent;

            int logoSz = Dpi(38);
            PictureBox picLogo = new PictureBox();
            picLogo.Image = _headerLogo;
            picLogo.Size = new Size(logoSz, logoSz);
            picLogo.Location = new Point(0, Dpi(7));
            picLogo.SizeMode = PictureBoxSizeMode.Zoom;
            picLogo.BackColor = Color.Transparent;

            Label lblTitle = new Label();
            lblTitle.Text = "VeloDPI v" + AppVersion;
            lblTitle.Font = new Font("Segoe UI", 14.0F, FontStyle.Bold);
            lblTitle.ForeColor = ThemeText;
            lblTitle.AutoSize = true;
            lblTitle.Location = new Point(logoSz + Dpi(10), Dpi(1));
            lblTitle.BackColor = Color.Transparent;

            Label lblSubtitle = new Label();
            lblSubtitle.Text = "Akıllı Kademeli DPI Bypass  •  Şifreli DoH & Sıfır Donma  •  Ctrl+Shift+D";
            lblSubtitle.Font = new Font("Segoe UI", 8.25F, FontStyle.Regular);
            lblSubtitle.ForeColor = ThemeMuted;
            lblSubtitle.AutoSize = true;
            lblSubtitle.MaximumSize = new Size(Dpi(365), 0);
            lblSubtitle.AutoEllipsis = true;
            lblSubtitle.Location = new Point(logoSz + Dpi(10), Dpi(33));
            lblSubtitle.BackColor = Color.Transparent;

            Font startBtnFont = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            int startBtnW = MeasureButtonWidth("MOTORU BAŞLAT", startBtnFont, 140, 22);
            int startBtnH = Dpi(40);

            _btnStartStop = new Button();
            _btnStartStop.Text = "MOTORU BAŞLAT";
            _btnStartStop.Size = new Size(startBtnW, startBtnH);
            _btnStartStop.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _btnStartStop.Location = new Point(topRow.Width - startBtnW, Dpi(6));
            _btnStartStop.FlatStyle = FlatStyle.Flat;
            _btnStartStop.FlatAppearance.BorderSize = 0;
            _btnStartStop.BackColor = ThemeEmerald;
            _btnStartStop.ForeColor = Color.White;
            _btnStartStop.Font = startBtnFont;
            _btnStartStop.Cursor = Cursors.Hand;

            Font badgeFont = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            int badgeW = MeasureButtonWidth("●  AKTİF / ÇALIŞIYOR", badgeFont, 140, 16);
            int badgeH = Dpi(36);

            _statusBadgePanel = new Panel();
            _statusBadgePanel.Size = new Size(badgeW, badgeH);
            _statusBadgePanel.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _statusBadgePanel.Location = new Point(topRow.Width - startBtnW - Dpi(8) - badgeW, Dpi(8));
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

            Font wizardBtnFont = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            int wizardBtnW = MeasureButtonWidth("✨ En Hafif Ayarı Bul", wizardBtnFont, 138, 18);
            int wizardBtnH = Dpi(38);

            _btnQuickWizard = new Button();
            _btnQuickWizard.Text = "✨ En Hafif Ayarı Bul";
            _btnQuickWizard.Size = new Size(wizardBtnW, wizardBtnH);
            _btnQuickWizard.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _btnQuickWizard.Location = new Point(_statusBadgePanel.Left - Dpi(8) - wizardBtnW, Dpi(7));
            _btnQuickWizard.FlatStyle = FlatStyle.Flat;
            _btnQuickWizard.FlatAppearance.BorderSize = 0;
            _btnQuickWizard.BackColor = ThemeBlue;
            _btnQuickWizard.ForeColor = Color.White;
            _btnQuickWizard.Font = wizardBtnFont;
            _btnQuickWizard.Cursor = Cursors.Hand;

            topRow.Controls.Add(picLogo);
            topRow.Controls.Add(lblTitle);
            topRow.Controls.Add(lblSubtitle);
            topRow.Controls.Add(_btnQuickWizard);
            topRow.Controls.Add(_statusBadgePanel);
            topRow.Controls.Add(_btnStartStop);

            // Row 2: Profile ComboBox + DNS ComboBox + Custom DNS button + Uptime (DPI-safe at 940px min width)
            Panel bottomRow = new Panel();
            bottomRow.Dock = DockStyle.Fill;
            bottomRow.Margin = new Padding(0);
            bottomRow.Width = Dpi(860);
            bottomRow.BackColor = Color.Transparent;
            bottomRow.Padding = new Padding(0, Dpi(6), 0, 0);

            Label lblProfile = new Label();
            lblProfile.Text = "Çalışma Profili:";
            lblProfile.ForeColor = ThemeMuted;
            lblProfile.Font = new Font("Segoe UI", 8.75F, FontStyle.Bold);
            lblProfile.AutoSize = true;
            lblProfile.Location = new Point(0, Dpi(12));
            lblProfile.BackColor = Color.Transparent;

            int profCboX = lblProfile.PreferredWidth + Dpi(6);
            _cboProfile = CreateDarkComboBox(Dpi(224));
            _cboProfile.DropDownWidth = Dpi(340);
            _cboProfile.Location = new Point(profCboX, Dpi(7));
            _cboProfile.Items.Add(new ProfileOption(DpiMode.ZeroStutterAutoTtl, "🛡️ Akıllı Otomatik Mod [Önerilen • Auto-TTL]"));
            _cboProfile.Items.Add(new ProfileOption(DpiMode.PureFragmentation, "⚡ Saf Parçalama [En Hızlı • %0 Ek Yük]"));
            _cboProfile.Items.Add(new ProfileOption(DpiMode.ClassicFixedTtl5, "🔧 Klasik Uyumluluk Modu [TTL=5]"));
            _cboProfile.Items.Add(new ProfileOption(DpiMode.FilteredRobloxDiscord, "🎯 Sadece Oyun & Ses [En Hafif • Seçili Siteler]"));
            _cboProfile.Items.Add(new ProfileOption(DpiMode.SuperonlineBadSeq, "🔥 Superonline / Katı ISS [Tam Güç • BadSeq]"));
            _cboProfile.SelectedIndex = 0;

            int dnsLblX = _cboProfile.Right + Dpi(10);
            Label lblDns = new Label();
            lblDns.Text = "DNS:";
            lblDns.ForeColor = ThemeMuted;
            lblDns.Font = new Font("Segoe UI", 8.75F, FontStyle.Bold);
            lblDns.AutoSize = true;
            lblDns.Location = new Point(dnsLblX, Dpi(12));
            lblDns.BackColor = Color.Transparent;

            int dnsCboX = dnsLblX + lblDns.PreferredWidth + Dpi(6);
            _cboDns = CreateDarkComboBox(Dpi(230));
            _cboDns.DropDownWidth = Dpi(336);
            _cboDns.Location = new Point(dnsCboX, Dpi(7));
            _cboDns.Items.Add(new DnsOption("Cloudflare (1.1.1.1)", "1.1.1.1", 53, false, null, false));
            _cboDns.Items.Add(new DnsOption("Quad9 (9.9.9.9)", "9.9.9.9", 53, false, null, false));
            _cboDns.Items.Add(new DnsOption("AdGuard (94.140.14.140)", "94.140.14.140", 53, false, null, false));
            _cboDns.Items.Add(new DnsOption("AdGuard Port 5353 (94.140.14.140:5353)", "94.140.14.140", 5353, false, null, false));
            _cboDns.Items.Add(new DnsOption("OpenDNS Port 5353 (208.67.222.222:5353)", "208.67.222.222", 5353, false, null, false));
            _cboDns.Items.Add(new DnsOption("Şifreli DoH Proxy — Cloudflare (1.1.1.1 HTTPS)", "1.1.1.1", 53, true, "https://1.1.1.1/dns-query", false));
            _cboDns.Items.Add(new DnsOption("Şifreli DoH Proxy — Quad9 (9.9.9.9 HTTPS)", "9.9.9.9", 53, true, "https://dns.quad9.net/dns-query", false));
            _cboDns.Items.Add(new DnsOption("Şifreli DoH Proxy — AdGuard (HTTPS)", "94.140.14.140", 53, true, "https://dns.adguard-dns.com/dns-query", false));
            _cboDns.Items.Add(new DnsOption("Şifreli DoH Proxy — Google (8.8.8.8 HTTPS)", "8.8.8.8", 53, true, "https://dns.google/dns-query", false));
            _cboDns.SelectedIndex = 0;

            _btnCustomDns = CreateActionButton("Özel...", ThemeHover, 56, 26);
            _btnCustomDns.Font = new Font("Segoe UI", 8.25F, FontStyle.Bold);
            _btnCustomDns.Location = new Point(_cboDns.Right + Dpi(6), Dpi(7));
            _toolTip.SetToolTip(_btnCustomDns, "Özel DNS (IP:Port) adresi tanımla (ör. 1.0.0.1 veya 94.140.15.15:5353)");

            Font uptimeFont = new Font("Segoe UI", 8.75F, FontStyle.Regular);
            int uptimeW = MeasureButtonWidth("Çalışma Süresi: 00:00:00", uptimeFont, 154, 6);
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
            bottomRow.Controls.Add(_btnCustomDns);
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
            MiniSparklineControl unusedSpark;
            _cardPing = CreateTelemetryCard("tr.rbxcdn.com CDN Ping", ThemeBlue, true, out _lblPingValue, out _lblPingSub, out _sparkPing);
            _lblPingValue.Text = "Ölçülüyor...";
            _lblPingSub.Text = "DNS: 1.1.1.1";
            _cardPing.Margin = new Padding(0, 0, gap, 0);

            _cardTls = CreateTelemetryCard("Parçalanan TLS (SNI)", ThemeEmerald, false, out _lblTlsValue, out _lblTlsSub, out unusedSpark);
            _lblTlsValue.Text = "0";
            _lblTlsSub.Text = "HTTP: 0  •  Sahte: 0";
            _cardTls.Margin = new Padding(0, 0, gap, 0);

            _cardDns = CreateTelemetryCard("Yönlendirilen DNS & Akış", ThemeBlue, true, out _lblDnsValue, out _lblDnsSub, out _sparkFlow);
            _lblDnsValue.Text = "0";
            _lblDnsSub.Text = "0.0 KB/s • 0 pkt/s | IPv6:0 RTC:0 QUIC:0";
            _cardDns.Margin = new Padding(0, 0, gap, 0);

            _cardSni = CreateTelemetryCard("Son Yakalanan Alan Adı", ThemeEmerald, false, out _lblSniValue, out _lblSniSub, out unusedSpark);
            _lblSniValue.Text = "Bekleniyor...";
            _lblSniValue.Font = new Font("Segoe UI", 12.0F, FontStyle.Bold);
            _lblSniValue.AutoEllipsis = true;
            _lblSniSub.Text = "Profil: Auto-TTL";
            _cardSni.Margin = new Padding(0);

            strip.Controls.Add(_cardPing, 0, 0);
            strip.Controls.Add(_cardTls, 1, 0);
            strip.Controls.Add(_cardDns, 2, 0);
            strip.Controls.Add(_cardSni, 3, 0);

            return strip;
        }

        private CardPanel CreateTelemetryCard(string title, Color accentColor, bool includeSparkline, out Label valueLabel, out Label subLabel, out MiniSparklineControl sparkline)
        {
            CardPanel card = new CardPanel();
            card.Dock = DockStyle.Fill;
            card.BackColor = ThemeSurface;
            card.BorderColor = ThemeBorder;
            card.AccentTopColor = accentColor;
            card.Padding = new Padding(Dpi(14), Dpi(10), Dpi(14), Dpi(8));

            Label lblTitle = new Label();
            lblTitle.Text = title;
            lblTitle.ForeColor = ThemeMuted;
            lblTitle.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            lblTitle.Dock = DockStyle.Top;
            lblTitle.Height = Dpi(18);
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
            subLabel.Font = new Font("Segoe UI", 7.8F, FontStyle.Regular);
            subLabel.Dock = DockStyle.Bottom;
            subLabel.Height = Dpi(18);
            subLabel.AutoEllipsis = true;
            subLabel.BackColor = Color.Transparent;

            sparkline = null;
            if (includeSparkline)
            {
                sparkline = new MiniSparklineControl();
                sparkline.Dock = DockStyle.Bottom;
                sparkline.Height = Dpi(18);
                sparkline.LineColor = accentColor;
            }

            // WinForms docks from last added to first added
            card.Controls.Add(valueLabel);
            if (sparkline != null)
            {
                card.Controls.Add(sparkline);
            }
            card.Controls.Add(subLabel);
            card.Controls.Add(lblTitle);

            return card;
        }

        private Panel BuildTabsSection()
        {
            Panel tabsRoot = new Panel();
            tabsRoot.Width = Dpi(892);
            tabsRoot.BackColor = ThemeBg;

            // Custom dark tab header strip (fits all 4 tabs inside 940px * _dpiScale min width)
            Panel tabHeaderBar = new Panel();
            tabHeaderBar.Dock = DockStyle.Top;
            tabHeaderBar.Height = Dpi(42);
            tabHeaderBar.BackColor = ThemeBg;

            int tabGap = Dpi(6);
            _btnTabLog = CreateTabButton("1. Canlı Paket & Motor Günlüğü", 0, 198);
            _btnTabLog.Location = new Point(0, 0);

            _btnTabBenchmark = CreateTabButton("2. DNS & CDN Hız Testi", 1, 164);
            _btnTabBenchmark.Location = new Point(_btnTabLog.Right + tabGap, 0);

            _btnTabSettings = CreateTabButton("3. Alan Adı Listesi & Ayarlar", 2, 186);
            _btnTabSettings.Location = new Point(_btnTabBenchmark.Right + tabGap, 0);

            _btnTabDiagnostics = CreateTabButton("4. Akıllı Kurulum & Tanı", 3, 150);
            _btnTabDiagnostics.Location = new Point(_btnTabSettings.Right + tabGap, 0);

            tabHeaderBar.Controls.Add(_btnTabLog);
            tabHeaderBar.Controls.Add(_btnTabBenchmark);
            tabHeaderBar.Controls.Add(_btnTabSettings);
            tabHeaderBar.Controls.Add(_btnTabDiagnostics);

            CardPanel tabContentHost = new CardPanel();
            tabContentHost.Width = Dpi(892);
            tabContentHost.Dock = DockStyle.Fill;
            tabContentHost.BackColor = ThemeSurface;
            tabContentHost.BorderColor = ThemeBorder;
            tabContentHost.Padding = new Padding(Dpi(14));

            _panelTabLog = BuildLogTabPanel();
            _panelTabBenchmark = BuildBenchmarkTabPanel();
            _panelTabSettings = BuildSettingsTabPanel();
            _panelTabDiagnostics = BuildDiagnosticsTabPanel();

            _panelTabLog.Dock = DockStyle.Fill;
            _panelTabBenchmark.Dock = DockStyle.Fill;
            _panelTabSettings.Dock = DockStyle.Fill;
            _panelTabDiagnostics.Dock = DockStyle.Fill;

            tabContentHost.Controls.Add(_panelTabDiagnostics);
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
            btn.Font = new Font("Segoe UI", 9.0F, FontStyle.Bold);
            btn.Text = text;
            btn.Tag = tagIndex;
            btn.Size = new Size(MeasureButtonWidth(text, btn.Font, minLogicalWidth, 24), Dpi(40));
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
            if (btn == _btnTabSettings) return 2;
            return 3;
        }

        private Panel BuildLogTabPanel()
        {
            Panel panel = new Panel();
            panel.Width = Dpi(860);
            panel.BackColor = ThemeSurface;

            Panel toolbar = new Panel();
            toolbar.Dock = DockStyle.Top;
            toolbar.Width = Dpi(860);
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
            panel.Width = Dpi(860);
            panel.BackColor = ThemeSurface;

            Panel toolbar = new Panel();
            toolbar.Dock = DockStyle.Top;
            toolbar.Width = Dpi(860);
            toolbar.Height = Dpi(46);
            toolbar.BackColor = ThemeSurface;

            _btnRunBenchmark = CreateActionButton("Hız Testini Başlat", ThemeBlue, 160, 34);
            _btnRunBenchmark.Location = new Point(0, Dpi(2));

            _btnAutoTune = CreateActionButton("⚡ Oto-Optimize", ThemeEmeraldDark, 142, 34);
            _btnAutoTune.Location = new Point(_btnRunBenchmark.Right + Dpi(8), Dpi(2));

            _lblBenchmarkSummary = new Label();
            _lblBenchmarkSummary.Text = "Cloudflare, Quad9, AdGuard (53 & 5353), OpenDNS (5353), Google ve Yandex DNS üzerinde Ping + Jitter ölçer.";
            _lblBenchmarkSummary.ForeColor = ThemeMuted;
            _lblBenchmarkSummary.Font = new Font("Segoe UI", 8.75F, FontStyle.Regular);
            _lblBenchmarkSummary.Location = new Point(_btnAutoTune.Right + Dpi(12), Dpi(9));
            _lblBenchmarkSummary.Size = new Size(toolbar.Width - _btnAutoTune.Right - Dpi(16), Dpi(24));
            _lblBenchmarkSummary.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            _lblBenchmarkSummary.AutoEllipsis = true;
            _lblBenchmarkSummary.BackColor = Color.Transparent;

            toolbar.Controls.Add(_btnRunBenchmark);
            toolbar.Controls.Add(_btnAutoTune);
            toolbar.Controls.Add(_lblBenchmarkSummary);

            CardPanel gridFrame = new CardPanel();
            gridFrame.Dock = DockStyle.Fill;
            gridFrame.BackColor = ThemeInputBg;
            gridFrame.BorderColor = ThemeBorder;
            gridFrame.Padding = new Padding(1);

            _dgvBenchmark = new DarkDataGridView();
            ConfigureDarkGridView(_dgvBenchmark);

            AddGridColumn(_dgvBenchmark, "colProvider", "Sağlayıcı", 15);
            AddGridColumn(_dgvBenchmark, "colDnsIp", "DNS IP", 14);
            AddGridColumn(_dgvBenchmark, "colDomain", "Test Alan Adı", 18);
            AddGridColumn(_dgvBenchmark, "colResolvedIp", "Çözümlenen IP", 14);
            AddGridColumn(_dgvBenchmark, "colDnsMs", "DNS Süresi", 10);
            AddGridColumn(_dgvBenchmark, "colPingMs", "CDN / Ping", 9);
            AddGridColumn(_dgvBenchmark, "colJitterMs", "Jitter", 8);
            AddGridColumn(_dgvBenchmark, "colStatus", "Durum", 12);

            gridFrame.Controls.Add(_dgvBenchmark);

            panel.Controls.Add(gridFrame);
            panel.Controls.Add(toolbar);

            return panel;
        }

        private Panel BuildDiagnosticsTabPanel()
        {
            Panel panel = new Panel();
            panel.Width = Dpi(860);
            panel.BackColor = ThemeSurface;

            // FlowLayoutPanel wraps cleanly at 940px or 150% DPI with zero clipping
            FlowLayoutPanel toolbar = new FlowLayoutPanel();
            toolbar.Dock = DockStyle.Top;
            toolbar.AutoSize = true;
            toolbar.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            toolbar.WrapContents = true;
            toolbar.FlowDirection = FlowDirection.LeftToRight;
            toolbar.BackColor = ThemeSurface;
            toolbar.Margin = new Padding(0);
            toolbar.Padding = new Padding(0, 0, 0, Dpi(2));

            _btnRunDiagnostics = CreateToolbarFlowButton("🔍 Bağlantı Tanısı Çalıştır", ThemeBlue, 172, 32);
            _btnRunRegionPing = CreateToolbarFlowButton("🌍 Bölge Ping Ölç", ThemeEmeraldDark, 132, 32);
            _btnStrategyFinder = CreateToolbarFlowButton("✨ En Hafif Ayarı Bul (Kademeli)", ThemeBlueDark, 202, 32);
            _btnExportReport = CreateToolbarFlowButton("📤 Rapor Dışa Aktar", ThemeHover, 144, 32);
            _btnCheckUpdate = CreateToolbarFlowButton("🔄 Güncelleme Kontrol", ThemeHover, 158, 32);

            toolbar.Controls.Add(_btnRunDiagnostics);
            toolbar.Controls.Add(_btnRunRegionPing);
            toolbar.Controls.Add(_btnStrategyFinder);
            toolbar.Controls.Add(_btnExportReport);
            toolbar.Controls.Add(_btnCheckUpdate);

            Panel filterBar = new Panel();
            filterBar.Dock = DockStyle.Top;
            filterBar.Height = Dpi(26);
            filterBar.BackColor = ThemeSurface;

            _chkStopOnFirstPass = CreateSettingsCheckBox("İlk geçen en hafif ayarda dur (Hız için önerilen)", true);
            _chkStopOnFirstPass.Location = new Point(0, Dpi(3));
            filterBar.Controls.Add(_chkStopOnFirstPass);

            Panel summaryBar = new Panel();
            summaryBar.Dock = DockStyle.Top;
            summaryBar.Height = Dpi(28);
            summaryBar.BackColor = ThemeSurface;

            _lblDiagnosticsSummary = new Label();
            _lblDiagnosticsSummary.Text = "En hafif ayarı tek tıkla bulmak için '✨ En Hafif Ayarı Bul (Kademeli)' butonunu kullanın veya bağlantı tanısı çalıştırın.";
            _lblDiagnosticsSummary.ForeColor = ThemeMuted;
            _lblDiagnosticsSummary.Font = new Font("Segoe UI", 8.75F, FontStyle.Regular);
            _lblDiagnosticsSummary.Dock = DockStyle.Fill;
            _lblDiagnosticsSummary.TextAlign = ContentAlignment.MiddleLeft;
            _lblDiagnosticsSummary.AutoEllipsis = true;
            _lblDiagnosticsSummary.BackColor = Color.Transparent;
            summaryBar.Controls.Add(_lblDiagnosticsSummary);

            CardPanel gridFrame = new CardPanel();
            gridFrame.Dock = DockStyle.Fill;
            gridFrame.BackColor = ThemeInputBg;
            gridFrame.BorderColor = ThemeBorder;
            gridFrame.Padding = new Padding(1);

            _dgvDiagnostics = new DarkDataGridView();
            ConfigureDarkGridView(_dgvDiagnostics);
            SetupDiagnosticsGridColumns();

            gridFrame.Controls.Add(_dgvDiagnostics);

            panel.Controls.Add(gridFrame);
            panel.Controls.Add(summaryBar);
            panel.Controls.Add(filterBar);
            panel.Controls.Add(toolbar);

            return panel;
        }

        private void ApplyTooltips()
        {
            // Header controls
            _toolTip.SetToolTip(
                _btnQuickWizard,
                "1. kademeden (en hafif, %0 ek yük) başlayarak bağlantınızı açan en hızlı ayarı tek tıkla bulur ve uygular.");
            _toolTip.SetToolTip(
                _btnStartStop,
                "DPI engel aşma motorunu başlatır veya durdurur. Genel kısayol: Ctrl+Shift+D");
            _toolTip.SetToolTip(
                _statusBadgePanel,
                "VeloDPI koruma motorunun o an aktif olup olmadığını gösterir.");
            _toolTip.SetToolTip(
                _lblStatusBadge,
                "VeloDPI koruma motorunun o an aktif olup olmadığını gösterir.");
            _toolTip.SetToolTip(
                _cboProfile,
                "Engel aşma yöntemini seçin. Hangisini seçeceğinizden emin değilseniz '✨ En Hafif Ayarı Bul' sihirbazını kullanın.");
            _toolTip.SetToolTip(
                _cboDns,
                "DNS sunucusunu seçin. ISS DNS engeli varsa Port 5353 veya Şifreli DoH Proxy seçeneklerini kullanın.");
            _toolTip.SetToolTip(
                _btnCustomDns,
                "Özel DNS (IP:Port) adresi tanımlayın (ör. 1.0.0.1 veya 94.140.15.15:5353).");
            _toolTip.SetToolTip(
                _lblUptime,
                "Motorun kesintisiz aktif çalışma süresi.");

            // Telemetry cards
            SetTelemetryCardTooltip(
                _cardPing,
                _lblPingValue,
                "Roblox içerik sunucusuna (tr.rbxcdn.com) olan anlık gecikme süresi (düşük olması daha iyidir).");
            SetTelemetryCardTooltip(
                _cardTls,
                _lblTlsValue,
                "DPI engelini aşmak için güvenli şekilde parçalanan HTTPS/TLS bağlantı sayısı.");
            SetTelemetryCardTooltip(
                _cardDns,
                _lblDnsValue,
                "Seçtiğiniz güvenli DNS sunucusuna yönlendirilen sorgu sayısı ve anlık ağ akışı.");
            SetTelemetryCardTooltip(
                _cardSni,
                _lblSniValue,
                "Motor tarafından son yakalanan alan adı ve aktif Roblox oyun sunucusu bölgesi.");

            // Tabs
            _toolTip.SetToolTip(_btnTabLog, "Canlı motor olaylarını izleyin ve Windows DNS önbelleğini temizleyin.");
            _toolTip.SetToolTip(_btnTabBenchmark, "Farklı DNS sağlayıcılarının yanıt hızını ve ping kararlılığını (jitter) test edin.");
            _toolTip.SetToolTip(_btnTabSettings, "Başlangıç, ağ koruması, oyun modu ve alan adı listesini yönetin.");
            _toolTip.SetToolTip(_btnTabDiagnostics, "Kademeli En Hafif Ayar Sihirbazı, bağlantı tanısı ve Avrupa bölge ping araçları.");

            // Tab 1 buttons
            _toolTip.SetToolTip(_btnClearLog, "Günlük penceresindeki eski kayıt satırlarını temizler.");
            _toolTip.SetToolTip(_btnFlushPrewarm, "Windows DNS önbelleğini sıfırlar ve Roblox alan adlarını önceden ısıtır.");

            // Tab 2 buttons
            _toolTip.SetToolTip(_btnRunBenchmark, "Tüm DNS sağlayıcılarının Roblox CDN hızını ve ping/jitter değerini paralel ölçer.");
            _toolTip.SetToolTip(_btnAutoTune, "En düşük ping + jitter sunan en hızlı DNS sunucusunu otomatik seçer.");

            // Tab 3 checkboxes & buttons
            _toolTip.SetToolTip(_chkAutoStart, "Bilgisayar açıldığında VeloDPI'yi yönetici yetkisiyle arka planda otomatik başlatır.");
            _toolTip.SetToolTip(_chkMinimizeToTray, "Pencere kapatıldığında programı sonlandırmak yerine saat yanındaki sistem tepsisine küçültür.");
            _toolTip.SetToolTip(_chkGameMode, "Roblox (Player/Studio) veya Discord açıldığında DPI motorunu otomatik olarak başlatır.");
            _toolTip.SetToolTip(_chkGameModeAutoStop, "Oyun Modu tarafından başlatılan motoru, Roblox ve Discord tamamen kapandıktan 15 saniye sonra otomatik durdurur.");
            _toolTip.SetToolTip(_chkAutoHeal, "Ağ değişimi veya kopma algılandığında OS DNS ve DoH önbelleğini otomatik yenileyerek bağlantıyı onarır.");
            _toolTip.SetToolTip(_chkBlockIpv6Dns, "IPv6 üzerinden DNS sızıntısını engelleyerek tüm sorguların güvenli IPv4/DoH üzerinden gitmesini sağlar.");
            _toolTip.SetToolTip(_chkDiscordRtcFix, "Discord sesli sohbette 'RTC Connecting' takılmasını önlemek için UDP ses el sıkışmasını destekler.");
            _toolTip.SetToolTip(_chkBlockQuic, "Tarayıcı ve uygulamaların yavaş QUIC/UDP 443 yerine hızlı HTTPS/TCP 443 bağlantısına düşmesini sağlar (Önerilen).");
            _toolTip.SetToolTip(_chkRandomizeSni, "ISS parmak izi engellemesini önlemek için Mid-SNI TLS bölme noktasını her bağlantıda güvenli aralıkta hafifçe kaydırır.");
            _toolTip.SetToolTip(
                _btnLatencyTweaks,
                "TCP web, Roblox varlık indirme ve Discord API gecikmesini azaltır (NetworkThrottlingIndex=-1, TcpAckFrequency=1, TCPNoDelay=1); oyun içi UDP trafiğine dokunmaz.");
            _toolTip.SetToolTip(_btnDefenderGuide, "WinDivert sürücüsü için güvenli Windows Güvenliği (Defender) istisna adımlarını gösterir.");
            _toolTip.SetToolTip(_btnExportProfile, "Mevcut profil, DNS, koruma ayarları ve alan adı listenizi .json dosyası olarak dışa aktarır.");
            _toolTip.SetToolTip(_btnImportProfile, "Daha önce dışa aktardığınız .json profil dosyasını içe aktarır.");
            _toolTip.SetToolTip(_txtQuickAddDomain, "Tam URL veya alan adı girin (ör. https://discord.com/app) ve Enter'a veya '+ Site Ekle'ye basın.");
            _toolTip.SetToolTip(_btnQuickAddDomain, "Girilen URL'den temiz alan adını çıkarıp yinelenen yoksa editöre ekler.");
            _toolTip.SetToolTip(_txtSearchDomain, "Alan adı listesinde anlık arama yapar ve ilk eşleşen satıra odaklanır.");
            _toolTip.SetToolTip(_btnSaveList, "Editördeki alan adı listesini diske kaydeder (Filtreli mod aktifse motoru günceller).");
            _toolTip.SetToolTip(_btnReloadList, "Diskteki kayıtlı alan adı listesini editöre yeniden yükler.");
            _toolTip.SetToolTip(_btnPresetRobloxDiscord, "Sadece Roblox ve Discord alan adlarını editöre yükler (en hafif liste).");
            _toolTip.SetToolTip(_btnPresetRobloxOnly, "Yalnızca Roblox alan adlarını editöre yükler.");
            _toolTip.SetToolTip(_btnPresetDiscordOnly, "Yalnızca Discord alan adlarını editöre yükler.");
            _toolTip.SetToolTip(_btnPresetTurkiyeGenel, "Roblox, Discord ve Türkiye'de sık engellenen ek siteleri editöre yükler.");

            // Tab 4 controls
            _toolTip.SetToolTip(_btnRunDiagnostics, "WinDivert sürücüsü, çakışan araçlar, canlı HTTPS/TLS ve DoH erişimini kontrol eder.");
            _toolTip.SetToolTip(_btnRunRegionPing, "İstanbul CDN, Frankfurt, Amsterdam, Londra ve Discord sunucularına olan ping/jitter değerlerini ölçer.");
            _toolTip.SetToolTip(
                _btnStrategyFinder,
                "6 kademeli testle en hafif (%0 hız etkili) yöntemden başlayıp ISS'nizde sorunsuz çalışan en uygun ayarı bulur.");
            _toolTip.SetToolTip(
                _chkStopOnFirstPass,
                "Açıkken ilk çalışan en hafif kademede taramayı durdurur (hızlı kurulum); kapalıyken 6 kademenin tamamını karşılaştırır.");
            _toolTip.SetToolTip(_btnExportReport, "Tanı, bölge ping ve temizlenmiş günlükleri yerel yol/kullanıcı adı olmadan .txt dosyasına aktarır.");
            _toolTip.SetToolTip(_btnCheckUpdate, "GitHub üzerinde yeni bir VeloDPI sürümü yayınlanıp yayınlanmadığını kontrol eder.");
        }

        private void SetTelemetryCardTooltip(CardPanel card, Label valueLabel, string text)
        {
            if (card != null)
            {
                _toolTip.SetToolTip(card, text);
                for (int i = 0; i < card.Controls.Count; i++)
                {
                    Control child = card.Controls[i];
                    if (child != null && child != _lblPingSub && child != _lblDnsSub && child != _lblSniSub)
                    {
                        _toolTip.SetToolTip(child, text);
                    }
                }
            }
            if (valueLabel != null)
            {
                _toolTip.SetToolTip(valueLabel, text);
            }
        }

        private Button CreateToolbarFlowButton(string text, Color backColor, int minLogicalWidth, int logicalHeight)
        {
            Button btn = new Button();
            btn.Font = new Font("Segoe UI", 8.75F, FontStyle.Bold);
            btn.Text = text;
            btn.Size = new Size(MeasureButtonWidth(text, btn.Font, minLogicalWidth, 20), Dpi(logicalHeight));
            btn.Margin = new Padding(0, 0, Dpi(6), Dpi(6));
            btn.FlatStyle = FlatStyle.Flat;
            btn.FlatAppearance.BorderSize = 0;
            btn.BackColor = backColor;
            btn.ForeColor = Color.White;
            btn.Cursor = Cursors.Hand;
            return btn;
        }

        private void SetupDiagnosticsGridColumns()
        {
            _dgvDiagnostics.Columns.Clear();
            AddGridColumn(_dgvDiagnostics, "colCheckName", "Kontrol", 24);
            AddGridColumn(_dgvDiagnostics, "colCheckPassed", "Durum", 14);
            AddGridColumn(_dgvDiagnostics, "colCheckDetails", "Detaylar", 34);
            AddGridColumn(_dgvDiagnostics, "colCheckRec", "Öneri", 28);
        }

        private void SetupRegionPingGridColumns()
        {
            _dgvDiagnostics.Columns.Clear();
            AddGridColumn(_dgvDiagnostics, "colRegionName", "Bölge / Hedef", 24);
            AddGridColumn(_dgvDiagnostics, "colTargetHost", "Sunucu", 18);
            AddGridColumn(_dgvDiagnostics, "colResolvedIp", "IP Adresi", 16);
            AddGridColumn(_dgvDiagnostics, "colRegionPing", "Ping", 10);
            AddGridColumn(_dgvDiagnostics, "colRegionJitter", "Jitter", 10);
            AddGridColumn(_dgvDiagnostics, "colRegionStatus", "Durum", 22);
        }

        private void SetupStrategyFinderGridColumns()
        {
            _dgvDiagnostics.Columns.Clear();
            AddGridColumn(_dgvDiagnostics, "colStrategyProfile", "Kademe & Yöntem", 24);
            AddGridColumn(_dgvDiagnostics, "colStrategyImpact", "Hız Etkisi", 18);
            AddGridColumn(_dgvDiagnostics, "colStrategyDns", "DNS / DoH", 15);
            AddGridColumn(_dgvDiagnostics, "colStrategyPassed", "Başarı", 9);
            AddGridColumn(_dgvDiagnostics, "colStrategyRtt", "Ort. Süre", 9);
            AddGridColumn(_dgvDiagnostics, "colStrategyStatus", "Durum / Detay", 25);
        }

        private void ConfigureDarkGridView(DarkDataGridView grid)
        {
            grid.Dock = DockStyle.Fill;
            grid.BorderStyle = BorderStyle.None;
            grid.BackgroundColor = ThemeInputBg;
            grid.GridColor = ThemeBorder;
            grid.EnableHeadersVisualStyles = false;
            grid.RowHeadersVisible = false;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.AllowUserToResizeRows = false;
            grid.ReadOnly = true;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.MultiSelect = false;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
            grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            grid.ColumnHeadersHeight = Dpi(34);
            grid.RowTemplate.Height = Dpi(30);

            grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(22, 32, 50);
            grid.ColumnHeadersDefaultCellStyle.ForeColor = ThemeText;
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9.0F, FontStyle.Bold);
            grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Color.FromArgb(22, 32, 50);
            grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(Dpi(6), 0, Dpi(6), 0);

            grid.DefaultCellStyle.BackColor = ThemeInputBg;
            grid.DefaultCellStyle.ForeColor = ThemeText;
            grid.DefaultCellStyle.Font = new Font("Segoe UI", 9.0F, FontStyle.Regular);
            grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(30, 58, 95);
            grid.DefaultCellStyle.SelectionForeColor = ThemeText;
            grid.DefaultCellStyle.Padding = new Padding(Dpi(6), 0, Dpi(6), 0);

            grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(15, 23, 42);
            grid.AlternatingRowsDefaultCellStyle.ForeColor = ThemeText;
            grid.AlternatingRowsDefaultCellStyle.SelectionBackColor = Color.FromArgb(30, 58, 95);
            grid.AlternatingRowsDefaultCellStyle.SelectionForeColor = ThemeText;
        }

        private void AddGridColumn(DataGridView grid, string name, string header, float weight)
        {
            DataGridViewTextBoxColumn col = new DataGridViewTextBoxColumn();
            col.Name = name;
            col.HeaderText = header;
            col.FillWeight = weight;
            col.SortMode = DataGridViewColumnSortMode.NotSortable;
            grid.Columns.Add(col);
        }

        private Panel BuildSettingsTabPanel()
        {
            Panel panel = new Panel();
            panel.Width = Dpi(860);
            panel.BackColor = ThemeSurface;
            panel.AutoScroll = true;

            // Top settings card with internal AutoScroll so nothing clips at 100%-150% DPI
            CardPanel settingsCard = new CardPanel();
            settingsCard.Dock = DockStyle.Top;
            settingsCard.Width = Dpi(860);
            settingsCard.Height = Dpi(228);
            settingsCard.BackColor = Color.FromArgb(22, 32, 50);
            settingsCard.BorderColor = ThemeBorder;
            settingsCard.Padding = new Padding(Dpi(14), Dpi(10), Dpi(14), Dpi(10));

            Panel settingsScroll = new Panel();
            settingsScroll.Width = Dpi(832);
            settingsScroll.Height = Dpi(208);
            settingsScroll.Dock = DockStyle.Fill;
            settingsScroll.AutoScroll = true;
            settingsScroll.BackColor = Color.Transparent;

            Label lblSettingsHeader = new Label();
            lblSettingsHeader.Text = "Başlangıç, Ağ Koruması, Oyun Modu ve Sistem İnce Ayarları";
            lblSettingsHeader.ForeColor = ThemeText;
            lblSettingsHeader.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            lblSettingsHeader.AutoSize = true;
            lblSettingsHeader.Location = new Point(0, 0);
            lblSettingsHeader.BackColor = Color.Transparent;

            _chkAutoStart = CreateSettingsCheckBox("Windows Açılışında Otomatik Başlat (Yönetici Görevi)", false);
            _chkAutoStart.Location = new Point(0, Dpi(24));

            _chkMinimizeToTray = CreateSettingsCheckBox("Kapatırken Sistem Tepsisine (Tray) Küçült", true);
            _chkMinimizeToTray.Location = new Point(0, Dpi(48));

            _chkGameMode = CreateSettingsCheckBox("Oyun Modu: Roblox / Discord Açılınca Başlat", false);
            _chkGameMode.Location = new Point(0, Dpi(72));

            _chkGameModeAutoStop = CreateSettingsCheckBox("Oyun/Discord Kapanınca Motoru Otomatik Durdur", false);
            _chkGameModeAutoStop.Location = new Point(0, Dpi(96));

            _chkAutoHeal = CreateSettingsCheckBox("Otomatik Bağlantı Bekçisi (Kopma Onarımı)", true);
            _chkAutoHeal.Location = new Point(0, Dpi(120));

            int leftMaxRight = Math.Max(
                Math.Max(_chkAutoStart.PreferredSize.Width, _chkMinimizeToTray.PreferredSize.Width),
                Math.Max(_chkGameMode.PreferredSize.Width, Math.Max(_chkGameModeAutoStop.PreferredSize.Width, _chkAutoHeal.PreferredSize.Width)));
            int rightColX = Math.Max(Dpi(385), leftMaxRight + Dpi(20));

            _chkBlockIpv6Dns = CreateSettingsCheckBox("IPv6 DNS Sızıntı Koruması (Önerilen)", true);
            _chkBlockIpv6Dns.Location = new Point(rightColX, Dpi(24));

            _chkDiscordRtcFix = CreateSettingsCheckBox("Discord Ses (RTC Connecting) UDP Desteği", true);
            _chkDiscordRtcFix.Location = new Point(rightColX, Dpi(48));

            _chkBlockQuic = CreateSettingsCheckBox("QUIC (UDP 443) Engelle -> Hızlı TCP Geçişi (Önerilen)", true);
            _chkBlockQuic.Location = new Point(rightColX, Dpi(72));

            _chkRandomizeSni = CreateSettingsCheckBox("Dinamik SNI Bölme (Anti-Parmak İzi)", true);
            _chkRandomizeSni.Location = new Point(rightColX, Dpi(96));

            Label lblAutoNote = new Label();
            lblAutoNote.Text = "Kısayol: Ctrl+Shift+D  •  Ayarlar Kayıt Defteri ve settings.json ile senkronize edilir.";
            lblAutoNote.ForeColor = ThemeMuted;
            lblAutoNote.Font = new Font("Segoe UI", 8.0F, FontStyle.Regular);
            lblAutoNote.AutoSize = true;
            lblAutoNote.Location = new Point(0, Dpi(146));
            lblAutoNote.BackColor = Color.Transparent;

            FlowLayoutPanel toolsFlow = new FlowLayoutPanel();
            toolsFlow.Location = new Point(0, Dpi(168));
            toolsFlow.Size = new Size(settingsScroll.Width, Dpi(34));
            toolsFlow.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            toolsFlow.AutoSize = false;
            toolsFlow.WrapContents = true;
            toolsFlow.BackColor = Color.Transparent;

            _btnLatencyTweaks = CreateToolbarFlowButton("⚡ Windows Ağ İnce Ayarı: Kontrol Ediliyor", ThemeBlueDark, 236, 28);
            _btnLatencyTweaks.Font = new Font("Segoe UI", 8.25F, FontStyle.Bold);
            _toolTip.SetToolTip(
                _btnLatencyTweaks,
                "TCP web, Roblox varlık indirme ve Discord API gecikmesini azaltır (NetworkThrottlingIndex=-1, TcpAckFrequency=1, TCPNoDelay=1); oyun içi UDP trafiğine dokunmaz.");

            _btnDefenderGuide = CreateToolbarFlowButton("🛡️ Defender İstisna Rehberi", ThemeHover, 174, 28);
            _btnDefenderGuide.Font = new Font("Segoe UI", 8.25F, FontStyle.Bold);
            _toolTip.SetToolTip(_btnDefenderGuide, "WinDivert sürücüsü için güvenli Windows Güvenliği dışlama adımlarını gösterir.");

            _btnExportProfile = CreateToolbarFlowButton("💾 Profil Dışa Aktar", ThemeHover, 134, 28);
            _btnExportProfile.Font = new Font("Segoe UI", 8.25F, FontStyle.Bold);

            _btnImportProfile = CreateToolbarFlowButton("📂 Profil İçe Aktar", ThemeHover, 134, 28);
            _btnImportProfile.Font = new Font("Segoe UI", 8.25F, FontStyle.Bold);

            toolsFlow.Controls.Add(_btnLatencyTweaks);
            toolsFlow.Controls.Add(_btnDefenderGuide);
            toolsFlow.Controls.Add(_btnExportProfile);
            toolsFlow.Controls.Add(_btnImportProfile);

            settingsScroll.Controls.Add(lblSettingsHeader);
            settingsScroll.Controls.Add(_chkAutoStart);
            settingsScroll.Controls.Add(_chkMinimizeToTray);
            settingsScroll.Controls.Add(_chkGameMode);
            settingsScroll.Controls.Add(_chkGameModeAutoStop);
            settingsScroll.Controls.Add(_chkAutoHeal);
            settingsScroll.Controls.Add(_chkBlockIpv6Dns);
            settingsScroll.Controls.Add(_chkDiscordRtcFix);
            settingsScroll.Controls.Add(_chkBlockQuic);
            settingsScroll.Controls.Add(_chkRandomizeSni);
            settingsScroll.Controls.Add(lblAutoNote);
            settingsScroll.Controls.Add(toolsFlow);

            settingsCard.Controls.Add(settingsScroll);

            Panel spacer = new Panel();
            spacer.Dock = DockStyle.Top;
            spacer.Height = Dpi(10);
            spacer.BackColor = ThemeSurface;

            // Domain List Editor Section
            Panel editorSection = new Panel();
            editorSection.Width = Dpi(860);
            editorSection.Dock = DockStyle.Top;
            editorSection.Height = Dpi(250);
            editorSection.BackColor = ThemeSurface;

            Panel editorToolbar = new Panel();
            editorToolbar.Dock = DockStyle.Top;
            editorToolbar.Width = Dpi(860);
            editorToolbar.Height = Dpi(68);
            editorToolbar.BackColor = ThemeSurface;

            _lblDomainCount = new Label();
            _lblDomainCount.Text = "Filtreli Mod Alan Adı Listesi (" + RelativeBlacklistDisplay + ")";
            _lblDomainCount.ForeColor = ThemeMuted;
            _lblDomainCount.Font = new Font("Segoe UI", 9.0F, FontStyle.Bold);
            _lblDomainCount.AutoSize = true;
            _lblDomainCount.Location = new Point(0, Dpi(6));
            _lblDomainCount.BackColor = Color.Transparent;

            _btnSaveList = CreateActionButton("Listeyi Kaydet", ThemeEmerald, 132, 30);
            _btnSaveList.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _btnSaveList.Location = new Point(editorToolbar.Width - _btnSaveList.Width, Dpi(1));

            _btnReloadList = CreateActionButton("Yenile", ThemeHover, 96, 30);
            _btnReloadList.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _btnReloadList.Location = new Point(editorToolbar.Width - _btnSaveList.Width - Dpi(8) - _btnReloadList.Width, Dpi(1));

            Label lblPresets = new Label();
            lblPresets.Text = "Hazır Paketler:";
            lblPresets.ForeColor = ThemeMuted;
            lblPresets.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            lblPresets.AutoSize = true;
            lblPresets.Location = new Point(0, Dpi(40));
            lblPresets.BackColor = Color.Transparent;

            int presetX = lblPresets.PreferredWidth + Dpi(8);
            _btnPresetRobloxDiscord = CreateActionButton("Roblox+Discord", ThemeHover, 118, 28);
            _btnPresetRobloxDiscord.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            _btnPresetRobloxDiscord.Location = new Point(presetX, Dpi(35));

            _btnPresetRobloxOnly = CreateActionButton("Sadece Roblox", ThemeHover, 110, 28);
            _btnPresetRobloxOnly.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            _btnPresetRobloxOnly.Location = new Point(_btnPresetRobloxDiscord.Right + Dpi(6), Dpi(35));

            _btnPresetDiscordOnly = CreateActionButton("Sadece Discord", ThemeHover, 112, 28);
            _btnPresetDiscordOnly.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            _btnPresetDiscordOnly.Location = new Point(_btnPresetRobloxOnly.Right + Dpi(6), Dpi(35));

            _btnPresetTurkiyeGenel = CreateActionButton("Türkiye Genel", ThemeHover, 110, 28);
            _btnPresetTurkiyeGenel.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            _btnPresetTurkiyeGenel.Location = new Point(_btnPresetDiscordOnly.Right + Dpi(6), Dpi(35));

            Label lblPresetHint = new Label();
            lblPresetHint.Text = "Editöre önizleme yükler; kaydetmek için Listeyi Kaydet'e basın.";
            lblPresetHint.ForeColor = ThemeMuted;
            lblPresetHint.Font = new Font("Segoe UI", 8.0F, FontStyle.Regular);
            lblPresetHint.Location = new Point(_btnPresetTurkiyeGenel.Right + Dpi(10), Dpi(41));
            lblPresetHint.Size = new Size(Math.Max(Dpi(120), editorToolbar.Width - _btnPresetTurkiyeGenel.Right - Dpi(12)), Dpi(18));
            lblPresetHint.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            lblPresetHint.AutoEllipsis = true;
            lblPresetHint.BackColor = Color.Transparent;

            editorToolbar.Controls.Add(_lblDomainCount);
            editorToolbar.Controls.Add(_btnReloadList);
            editorToolbar.Controls.Add(_btnSaveList);
            editorToolbar.Controls.Add(lblPresets);
            editorToolbar.Controls.Add(_btnPresetRobloxDiscord);
            editorToolbar.Controls.Add(_btnPresetRobloxOnly);
            editorToolbar.Controls.Add(_btnPresetDiscordOnly);
            editorToolbar.Controls.Add(_btnPresetTurkiyeGenel);
            editorToolbar.Controls.Add(lblPresetHint);

            Panel quickAddBar = new Panel();
            quickAddBar.Dock = DockStyle.Top;
            quickAddBar.Width = Dpi(860);
            quickAddBar.Height = Dpi(34);
            quickAddBar.BackColor = ThemeSurface;

            _txtQuickAddDomain = new TextBox();
            _txtQuickAddDomain.Location = new Point(0, Dpi(4));
            _txtQuickAddDomain.Width = Dpi(250);
            _txtQuickAddDomain.BorderStyle = BorderStyle.FixedSingle;
            _txtQuickAddDomain.BackColor = ThemeInputBg;
            _txtQuickAddDomain.ForeColor = ThemeText;
            _txtQuickAddDomain.Font = new Font("Consolas", 9.0F, FontStyle.Regular);
            _txtQuickAddDomain.Anchor = AnchorStyles.Top | AnchorStyles.Left;

            _btnQuickAddDomain = CreateActionButton("+ Site Ekle", ThemeBlue, 96, 26);
            _btnQuickAddDomain.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            _btnQuickAddDomain.Location = new Point(_txtQuickAddDomain.Right + Dpi(6), Dpi(3));
            _btnQuickAddDomain.Anchor = AnchorStyles.Top | AnchorStyles.Left;

            _lblSearchMatch = new Label();
            _lblSearchMatch.Text = "0 satır";
            _lblSearchMatch.ForeColor = ThemeMuted;
            _lblSearchMatch.Font = new Font("Segoe UI", 8.25F, FontStyle.Regular);
            _lblSearchMatch.AutoSize = false;
            _lblSearchMatch.Size = new Size(Dpi(72), Dpi(22));
            _lblSearchMatch.TextAlign = ContentAlignment.MiddleRight;
            _lblSearchMatch.Location = new Point(quickAddBar.Width - _lblSearchMatch.Width, Dpi(5));
            _lblSearchMatch.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _lblSearchMatch.BackColor = Color.Transparent;

            _txtSearchDomain = new TextBox();
            _txtSearchDomain.Width = Dpi(180);
            _txtSearchDomain.Location = new Point(_lblSearchMatch.Left - Dpi(6) - _txtSearchDomain.Width, Dpi(4));
            _txtSearchDomain.BorderStyle = BorderStyle.FixedSingle;
            _txtSearchDomain.BackColor = ThemeInputBg;
            _txtSearchDomain.ForeColor = ThemeText;
            _txtSearchDomain.Font = new Font("Consolas", 9.0F, FontStyle.Regular);
            _txtSearchDomain.Anchor = AnchorStyles.Top | AnchorStyles.Right;

            Label lblSearch = new Label();
            lblSearch.Text = "Ara:";
            lblSearch.ForeColor = ThemeMuted;
            lblSearch.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            lblSearch.AutoSize = true;
            lblSearch.Location = new Point(_txtSearchDomain.Left - Dpi(6) - lblSearch.PreferredWidth, Dpi(7));
            lblSearch.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            lblSearch.BackColor = Color.Transparent;

            quickAddBar.Controls.Add(_txtQuickAddDomain);
            quickAddBar.Controls.Add(_btnQuickAddDomain);
            quickAddBar.Controls.Add(lblSearch);
            quickAddBar.Controls.Add(_txtSearchDomain);
            quickAddBar.Controls.Add(_lblSearchMatch);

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
            _txtDomainList.HideSelection = false;
            _txtDomainList.ScrollBars = ScrollBars.Both;
            _txtDomainList.BorderStyle = BorderStyle.None;
            _txtDomainList.BackColor = ThemeInputBg;
            _txtDomainList.ForeColor = ThemeText;
            _txtDomainList.Font = new Font("Consolas", 9.5F, FontStyle.Regular);

            editorFrame.Controls.Add(_txtDomainList);

            editorSection.Controls.Add(editorFrame);
            editorSection.Controls.Add(quickAddBar);
            editorSection.Controls.Add(editorToolbar);

            panel.Controls.Add(editorSection);
            panel.Controls.Add(spacer);
            panel.Controls.Add(settingsCard);

            bool adjustingEditorHeight = false;
            panel.SizeChanged += delegate(object sender, EventArgs e)
            {
                if (adjustingEditorHeight || panel.ClientSize.Height <= 0)
                {
                    return;
                }

                int targetEditorH = Math.Max(Dpi(250), panel.ClientSize.Height - settingsCard.Height - spacer.Height);
                if (editorSection.Height != targetEditorH)
                {
                    adjustingEditorHeight = true;
                    try
                    {
                        editorSection.Height = targetEditorH;
                    }
                    finally
                    {
                        adjustingEditorHeight = false;
                    }
                }
            };

            return panel;
        }

        private static CheckBox CreateSettingsCheckBox(string text, bool defaultChecked)
        {
            CheckBox chk = new CheckBox();
            chk.Text = text;
            chk.ForeColor = ThemeText;
            chk.Font = new Font("Segoe UI", 8.75F, FontStyle.Regular);
            chk.AutoSize = true;
            chk.Checked = defaultChecked;
            chk.BackColor = Color.Transparent;
            chk.Cursor = Cursors.Hand;
            return chk;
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
            cbo.Font = new Font("Segoe UI", 9.0F, FontStyle.Regular);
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
            btn.Size = new Size(MeasureButtonWidth(text, btn.Font, minLogicalWidth, 24), Dpi(logicalHeight));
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

            _trayPingInfoItem = new ToolStripMenuItem("CDN Ping: Ölçülüyor...");
            _trayPingInfoItem.Enabled = false;

            _trayServerInfoItem = new ToolStripMenuItem("Oyun Sunucusu: Bekleniyor...");
            _trayServerInfoItem.Enabled = false;

            _trayToggleItem = new ToolStripMenuItem("Motoru Başlat");
            _trayToggleItem.Click += delegate(object sender, EventArgs e) { ToggleEngine(true); };

            _trayRestartItem = new ToolStripMenuItem("🔄 Motoru Hızlı Yeniden Başlat");
            _trayRestartItem.Click += delegate(object sender, EventArgs e) { RestartEngineQuick(); };

            _trayWizardItem = new ToolStripMenuItem("✨ En Hafif Ayarı Otomatik Bul");
            _trayWizardItem.Click += delegate(object sender, EventArgs e)
            {
                ShowFromTray();
                SelectTab(3);
                RunStrategyFinderAsync();
            };

            _trayProfileMenu = new ToolStripMenuItem("Çalışma Profili");
            ConfigureDarkSubmenuDropDown(_trayProfileMenu);
            for (int i = 0; i < _cboProfile.Items.Count; i++)
            {
                int capturedIndex = i;
                ToolStripMenuItem sub = new ToolStripMenuItem(_cboProfile.Items[i].ToString());
                sub.Click += delegate(object sender, EventArgs e)
                {
                    if (capturedIndex >= 0 && capturedIndex < _cboProfile.Items.Count)
                    {
                        _cboProfile.SelectedIndex = capturedIndex;
                    }
                };
                _trayProfileMenu.DropDownItems.Add(sub);
            }

            _trayDnsMenu = new ToolStripMenuItem("DNS Sunucusu");
            ConfigureDarkSubmenuDropDown(_trayDnsMenu);
            RebuildTrayDnsSubmenu();

            ToolStripMenuItem itemDns = new ToolStripMenuItem("DNS Önbelleğini Temizle & Isıt");
            itemDns.Click += delegate(object sender, EventArgs e) { RunDnsFlushAndPrewarm(); };

            _trayUpdateItem = new ToolStripMenuItem("Güncellemeleri Kontrol Et");
            _trayUpdateItem.Click += delegate(object sender, EventArgs e) { RunUpdateCheckAsync(true); };

            ToolStripMenuItem itemExit = new ToolStripMenuItem("Tamamen Çıkış");
            itemExit.ForeColor = ThemeRed;
            itemExit.Click += delegate(object sender, EventArgs e) { ExitApplication(); };

            _trayMenu.Items.Add(itemShow);
            _trayMenu.Items.Add(new ToolStripSeparator());
            _trayMenu.Items.Add(_trayPingInfoItem);
            _trayMenu.Items.Add(_trayServerInfoItem);
            _trayMenu.Items.Add(new ToolStripSeparator());
            _trayMenu.Items.Add(_trayToggleItem);
            _trayMenu.Items.Add(_trayRestartItem);
            _trayMenu.Items.Add(_trayWizardItem);
            _trayMenu.Items.Add(new ToolStripSeparator());
            _trayMenu.Items.Add(_trayProfileMenu);
            _trayMenu.Items.Add(_trayDnsMenu);
            _trayMenu.Items.Add(itemDns);
            _trayMenu.Items.Add(_trayUpdateItem);
            _trayMenu.Items.Add(new ToolStripSeparator());
            _trayMenu.Items.Add(itemExit);

            _trayMenu.Opening += delegate(object sender, System.ComponentModel.CancelEventArgs e)
            {
                SyncTraySelectionMenus();
                TriggerBackgroundCdnPing();
                TriggerBackgroundRobloxServerCheck();
            };

            _trayStatusIcon = AppIcon.CreateStatusShieldIcon(false);
            _lastTrayIconState = 0;

            _notifyIcon = new NotifyIcon();
            _notifyIcon.Icon = _trayStatusIcon != null ? _trayStatusIcon : _appIcon;
            _notifyIcon.Text = "VeloDPI — Kapalı";
            _notifyIcon.ContextMenuStrip = _trayMenu;
            _notifyIcon.Visible = true;
            _notifyIcon.DoubleClick += delegate(object sender, EventArgs e) { ShowFromTray(); };
        }

        private void RebuildTrayDnsSubmenu()
        {
            if (_trayDnsMenu == null)
            {
                return;
            }

            _trayDnsMenu.DropDownItems.Clear();
            for (int i = 0; i < _cboDns.Items.Count; i++)
            {
                int capturedIndex = i;
                ToolStripMenuItem sub = new ToolStripMenuItem(_cboDns.Items[i].ToString());
                sub.Click += delegate(object sender, EventArgs e)
                {
                    if (capturedIndex >= 0 && capturedIndex < _cboDns.Items.Count)
                    {
                        _cboDns.SelectedIndex = capturedIndex;
                    }
                };
                _trayDnsMenu.DropDownItems.Add(sub);
            }

            _trayDnsMenu.DropDownItems.Add(new ToolStripSeparator());
            ToolStripMenuItem customItem = new ToolStripMenuItem("Özel DNS (IP:Port)...");
            customItem.Click += delegate(object sender, EventArgs e) { PromptCustomDnsDialog(); };
            _trayDnsMenu.DropDownItems.Add(customItem);
        }

        private static void ConfigureDarkSubmenuDropDown(ToolStripMenuItem parentItem)
        {
            ToolStripDropDownMenu drop = parentItem.DropDown as ToolStripDropDownMenu;
            if (drop != null)
            {
                drop.ShowImageMargin = false;
                drop.ShowCheckMargin = true;
                drop.BackColor = ThemeSurface;
                drop.ForeColor = ThemeText;
            }
        }

        private void SyncTraySelectionMenus()
        {
            if (_trayProfileMenu != null)
            {
                for (int i = 0; i < _trayProfileMenu.DropDownItems.Count; i++)
                {
                    ToolStripMenuItem item = _trayProfileMenu.DropDownItems[i] as ToolStripMenuItem;
                    if (item != null)
                    {
                        item.Checked = (i == _cboProfile.SelectedIndex);
                    }
                }
            }

            if (_trayDnsMenu != null)
            {
                for (int i = 0; i < _cboDns.Items.Count && i < _trayDnsMenu.DropDownItems.Count; i++)
                {
                    ToolStripMenuItem item = _trayDnsMenu.DropDownItems[i] as ToolStripMenuItem;
                    if (item != null)
                    {
                        item.Checked = (i == _cboDns.SelectedIndex);
                    }
                }
            }

            if (_trayRestartItem != null)
            {
                _trayRestartItem.Enabled = !_strategyRunning;
            }

            UpdateTrayInfoItems();
        }

        private void UpdateTrayInfoItems()
        {
            if (_trayPingInfoItem != null)
            {
                _trayPingInfoItem.Text = string.Format("CDN Ping: {0} ({1})", _lastPingDisplayText, GetSelectedDnsDisplayShort());
            }

            if (_trayServerInfoItem != null)
            {
                if (_lastRobloxServerInfo != null && _lastRobloxServerInfo.Found)
                {
                    string prefix = _lastRobloxServerInfo.IsHighPingWarning ? "Oyun Sunucusu: ⚠ " : "Oyun Sunucusu: ";
                    _trayServerInfoItem.Text = _lastRobloxServerInfo.PingMs.HasValue
                        ? string.Format("{0}{1} ({2} ms)", prefix, _lastRobloxServerInfo.RegionName, _lastRobloxServerInfo.PingMs.Value)
                        : string.Format("{0}{1}", prefix, _lastRobloxServerInfo.RegionName);
                }
                else
                {
                    _trayServerInfoItem.Text = "Oyun Sunucusu: Bekleniyor...";
                }
            }
        }

        private void UpdateTrayStatusIcon(bool isRunning)
        {
            int nextState = isRunning ? 1 : 0;
            if (_lastTrayIconState == nextState && _trayStatusIcon != null)
            {
                return;
            }

            Icon nextIcon = null;
            try
            {
                nextIcon = AppIcon.CreateStatusShieldIcon(isRunning);
            }
            catch
            {
                nextIcon = null;
            }

            if (nextIcon == null)
            {
                return;
            }

            Icon oldIcon = _trayStatusIcon;
            _trayStatusIcon = nextIcon;
            _lastTrayIconState = nextState;

            if (_notifyIcon != null)
            {
                _notifyIcon.Icon = nextIcon;
            }

            if (oldIcon != null && oldIcon != _appIcon)
            {
                try
                {
                    oldIcon.Dispose();
                }
                catch
                {
                }
            }
        }

        private void BindEvents()
        {
            _btnQuickWizard.Click += delegate(object sender, EventArgs e)
            {
                SelectTab(3);
                RunStrategyFinderAsync();
            };
            _btnStartStop.Click += delegate(object sender, EventArgs e) { ToggleEngine(false); };
            _btnCustomDns.Click += delegate(object sender, EventArgs e) { PromptCustomDnsDialog(); };

            _btnTabLog.Click += delegate(object sender, EventArgs e) { SelectTab(0); };
            _btnTabBenchmark.Click += delegate(object sender, EventArgs e) { SelectTab(1); };
            _btnTabSettings.Click += delegate(object sender, EventArgs e) { SelectTab(2); };
            _btnTabDiagnostics.Click += delegate(object sender, EventArgs e) { SelectTab(3); };

            _btnClearLog.Click += delegate(object sender, EventArgs e)
            {
                _rtbLog.Clear();
                QueueLog("[BİLGİ] Günlük temizlendi.");
            };
            _btnFlushPrewarm.Click += delegate(object sender, EventArgs e) { RunDnsFlushAndPrewarm(); };
            _btnRunBenchmark.Click += delegate(object sender, EventArgs e) { RunBenchmarkAsync(); };
            _btnAutoTune.Click += delegate(object sender, EventArgs e) { RunAutoTuneAsync(); };

            _btnRunDiagnostics.Click += delegate(object sender, EventArgs e) { RunDiagnosticsAsync(); };
            _btnRunRegionPing.Click += delegate(object sender, EventArgs e) { RunRegionPingAsync(); };
            _btnStrategyFinder.Click += delegate(object sender, EventArgs e) { RunStrategyFinderAsync(); };
            _chkStopOnFirstPass.CheckedChanged += delegate(object sender, EventArgs e)
            {
                if (!_isInitializing)
                {
                    SavePreferences();
                }
            };
            _btnExportReport.Click += delegate(object sender, EventArgs e) { ExportSupportReport(); };
            _btnCheckUpdate.Click += delegate(object sender, EventArgs e) { RunUpdateCheckAsync(true); };

            _btnLatencyTweaks.Click += delegate(object sender, EventArgs e) { ToggleWindowsLatencyTweaks(); };
            _btnDefenderGuide.Click += delegate(object sender, EventArgs e) { ShowDefenderGuideDialog(); };
            _btnExportProfile.Click += delegate(object sender, EventArgs e) { ExportProfileToFile(); };
            _btnImportProfile.Click += delegate(object sender, EventArgs e) { ImportProfileFromFile(); };

            _btnSaveList.Click += delegate(object sender, EventArgs e) { SaveDomainList(); };
            _btnReloadList.Click += delegate(object sender, EventArgs e) { LoadDomainList(true); };
            _txtDomainList.TextChanged += delegate(object sender, EventArgs e)
            {
                UpdateDomainCountLabel();
                UpdateDomainSearchMatches(false);
            };
            _btnQuickAddDomain.Click += delegate(object sender, EventArgs e) { PerformQuickAddDomain(); };
            _txtQuickAddDomain.KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    e.Handled = true;
                    PerformQuickAddDomain();
                }
            };
            _txtSearchDomain.TextChanged += delegate(object sender, EventArgs e) { UpdateDomainSearchMatches(true); };

            _btnPresetRobloxDiscord.Click += delegate(object sender, EventArgs e) { ApplyDomainPreset(0); };
            _btnPresetRobloxOnly.Click += delegate(object sender, EventArgs e) { ApplyDomainPreset(1); };
            _btnPresetDiscordOnly.Click += delegate(object sender, EventArgs e) { ApplyDomainPreset(3); };
            _btnPresetTurkiyeGenel.Click += delegate(object sender, EventArgs e) { ApplyDomainPreset(2); };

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
            _chkBlockIpv6Dns.CheckedChanged += OnEngineProtectionOptionChanged;
            _chkDiscordRtcFix.CheckedChanged += OnEngineProtectionOptionChanged;
            _chkBlockQuic.CheckedChanged += OnEngineProtectionOptionChanged;
            _chkRandomizeSni.CheckedChanged += OnEngineProtectionOptionChanged;
            _chkAutoHeal.CheckedChanged += delegate(object sender, EventArgs e)
            {
                if (!_isInitializing)
                {
                    SavePreferences();
                }
            };
            _chkGameMode.CheckedChanged += OnGameModeCheckedChanged;
            _chkGameModeAutoStop.CheckedChanged += delegate(object sender, EventArgs e)
            {
                _gameAbsentTicks = 0;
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
                TriggerBackgroundRobloxServerCheck();
            };

            _gameDetectTimer = new System.Windows.Forms.Timer();
            _gameDetectTimer.Interval = 5000;
            _gameDetectTimer.Tick += GameDetectTimer_Tick;

            this.Load += MainForm_Load;
            this.Shown += MainForm_Shown;
            this.FormClosing += MainForm_FormClosing;
        }

        private void MainForm_Load(object sender, EventArgs e)
        {
            _uiTimer.Start();
            _pingTimer.Start();
            SubscribeNetworkWatchdog();

            if (_chkGameMode.Checked)
            {
                _gameDetectTimer.Start();
            }

            QueueLog("[BİLGİ] VeloDPI v" + AppVersion + " Akıllı Kademeli Motor başlatıldı.");
            QueueLog("[BİLGİ] Alan adı listesi: " + RelativeBlacklistDisplay + " | Global Kısayol: Ctrl+Shift+D");

            TriggerBackgroundCdnPing();
            TriggerBackgroundRobloxServerCheck();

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
                        "VeloDPI",
                        "Uygulama sistem tepsisinde çalışmaya devam ediyor (Kısayol: Ctrl+Shift+D).",
                        ToolTipIcon.Info);
                }
                return;
            }

            ShutdownAndCleanup();
        }

        private void SubscribeNetworkWatchdog()
        {
            if (_networkEventsSubscribed)
            {
                return;
            }

            try
            {
                NetworkChange.NetworkAddressChanged += OnSystemNetworkAddressChanged;
                NetworkChange.NetworkAvailabilityChanged += OnSystemNetworkAvailabilityChanged;
                _networkEventsSubscribed = true;
            }
            catch
            {
                _networkEventsSubscribed = false;
            }
        }

        private void UnsubscribeNetworkWatchdog()
        {
            if (!_networkEventsSubscribed)
            {
                return;
            }

            try
            {
                NetworkChange.NetworkAddressChanged -= OnSystemNetworkAddressChanged;
                NetworkChange.NetworkAvailabilityChanged -= OnSystemNetworkAvailabilityChanged;
            }
            catch
            {
            }
            finally
            {
                _networkEventsSubscribed = false;
            }
        }

        private void OnSystemNetworkAddressChanged(object sender, EventArgs e)
        {
            bool isAvailable = false;
            try
            {
                isAvailable = NetworkInterface.GetIsNetworkAvailable();
            }
            catch
            {
                isAvailable = false;
            }
            TriggerAutoHealOnNetworkChange(isAvailable);
        }

        private void OnSystemNetworkAvailabilityChanged(object sender, NetworkAvailabilityEventArgs e)
        {
            bool isAvailable = e != null && e.IsAvailable;
            TriggerAutoHealOnNetworkChange(isAvailable);
        }

        private void TriggerAutoHealOnNetworkChange(bool isNetworkAvailable)
        {
            if (!_engine.IsRunning || this.IsDisposed || !this.IsHandleCreated)
            {
                return;
            }

            try
            {
                this.BeginInvoke(new Action(delegate
                {
                    if (this.IsDisposed || _chkAutoHeal == null || !_chkAutoHeal.Checked || !_engine.IsRunning)
                    {
                        return;
                    }

                    DateTime nowUtc = DateTime.UtcNow;
                    if (_lastAutoHealUtc != DateTime.MinValue && (nowUtc - _lastAutoHealUtc).TotalSeconds < 5.0)
                    {
                        return;
                    }
                    _lastAutoHealUtc = nowUtc;

                    NetworkTools.FlushDnsCacheFast();
                    _engine.ClearDohCache();
                    QueueLog("[OTO-ONARIM] Ağ değişikliği algılandı; DNS/DoH önbelleği yenilendi.");

                    if (isNetworkAvailable)
                    {
                        string dnsEndpoint = GetSelectedDnsEndpointString();
                        NetworkTools.PrewarmRobloxDnsAsync(dnsEndpoint, null);
                        TriggerBackgroundCdnPing();
                    }
                }));
            }
            catch
            {
            }
        }

        private void ExitApplication()
        {
            _forceExit = true;
            this.Close();
        }

        private void ShutdownAndCleanup()
        {
            UnsubscribeNetworkWatchdog();
            UnregisterGlobalHotkey();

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
                if (_gameDetectTimer != null)
                {
                    _gameDetectTimer.Stop();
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

            if (_trayStatusIcon != null && _trayStatusIcon != _appIcon)
            {
                try
                {
                    _trayStatusIcon.Dispose();
                }
                catch
                {
                }
                _trayStatusIcon = null;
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
            TriggerBackgroundRobloxServerCheck();
        }

        private void SelectTab(int index)
        {
            _activeTabIndex = index;

            _panelTabLog.Visible = (index == 0);
            _panelTabBenchmark.Visible = (index == 1);
            _panelTabSettings.Visible = (index == 2);
            _panelTabDiagnostics.Visible = (index == 3);

            StyleTabButton(_btnTabLog, index == 0);
            StyleTabButton(_btnTabBenchmark, index == 1);
            StyleTabButton(_btnTabSettings, index == 2);
            StyleTabButton(_btnTabDiagnostics, index == 3);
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
                case DpiMode.SuperonlineBadSeq:
                    return "Superonline";
                default:
                    return "Auto-TTL";
            }
        }

        private DnsOption GetSelectedDnsOption()
        {
            DnsOption opt = _cboDns.SelectedItem as DnsOption;
            if (opt != null)
            {
                return opt;
            }
            return _cboDns.Items.Count > 0 ? (_cboDns.Items[0] as DnsOption) : null;
        }

        private string GetSelectedDnsIp()
        {
            DnsOption opt = GetSelectedDnsOption();
            return opt != null ? opt.Ip : "1.1.1.1";
        }

        private ushort GetSelectedDnsPort()
        {
            DnsOption opt = GetSelectedDnsOption();
            return opt != null ? opt.Port : (ushort)53;
        }

        private string GetSelectedDnsEndpointString()
        {
            DnsOption opt = GetSelectedDnsOption();
            return opt != null ? opt.EndpointString : "1.1.1.1";
        }

        private string GetSelectedDnsDisplayShort()
        {
            DnsOption opt = GetSelectedDnsOption();
            if (opt == null)
            {
                return "1.1.1.1";
            }
            if (opt.UseDohProxy)
            {
                return "DoH " + opt.Ip;
            }
            return opt.EndpointString;
        }

        private void PromptCustomDnsDialog()
        {
            using (Form dlg = new Form())
            {
                dlg.Text = "Özel DNS (IPv4:Port)";
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.ClientSize = new Size(Dpi(380), Dpi(168));
                dlg.BackColor = ThemeSurface;
                dlg.ForeColor = ThemeText;
                dlg.Font = new Font("Segoe UI", 9.0F, FontStyle.Regular);
                dlg.HandleCreated += delegate(object sender, EventArgs e)
                {
                    ApplyDarkTitleBar(dlg.Handle);
                };

                Label lblPrompt = new Label();
                lblPrompt.Text = "Özel DNS IPv4 veya IPv4:Port girin (ör. 1.0.0.1 veya 94.140.15.15:5353):";
                lblPrompt.ForeColor = ThemeText;
                lblPrompt.Location = new Point(Dpi(16), Dpi(14));
                lblPrompt.Size = new Size(Dpi(348), Dpi(36));
                lblPrompt.BackColor = Color.Transparent;

                TextBox txtInput = new TextBox();
                txtInput.Location = new Point(Dpi(16), Dpi(54));
                txtInput.Size = new Size(Dpi(348), Dpi(26));
                txtInput.BackColor = ThemeInputBg;
                txtInput.ForeColor = ThemeText;
                txtInput.BorderStyle = BorderStyle.FixedSingle;
                txtInput.Font = new Font("Consolas", 10.0F, FontStyle.Regular);
                txtInput.Text = !string.IsNullOrEmpty(_customDnsSpec) ? _customDnsSpec : "1.0.0.1";
                txtInput.SelectAll();

                Label lblErr = new Label();
                lblErr.Text = string.Empty;
                lblErr.ForeColor = ThemeRed;
                lblErr.Location = new Point(Dpi(16), Dpi(86));
                lblErr.Size = new Size(Dpi(348), Dpi(20));
                lblErr.BackColor = Color.Transparent;

                Button btnCancel = CreateActionButton("İptal", ThemeHover, 92, 32);
                btnCancel.Location = new Point(Dpi(364) - btnCancel.Width, Dpi(120));
                btnCancel.DialogResult = DialogResult.Cancel;

                Button btnOk = CreateActionButton("Uygula", ThemeEmerald, 102, 32);
                btnOk.Location = new Point(btnCancel.Left - Dpi(8) - btnOk.Width, Dpi(120));

                string validatedSpec = null;
                IPAddress validatedAddr = null;
                int validatedPort = 53;

                btnOk.Click += delegate(object sender, EventArgs e)
                {
                    IPAddress addr;
                    int port;
                    if (!NetworkTools.ParseDnsEndpoint(txtInput.Text, out addr, out port))
                    {
                        lblErr.Text = "Geçersiz format! Örnek: 1.0.0.1 veya 94.140.15.15:5353";
                        return;
                    }

                    validatedAddr = addr;
                    validatedPort = port;
                    validatedSpec = port == 53 ? addr.ToString() : string.Format("{0}:{1}", addr, port);
                    dlg.DialogResult = DialogResult.OK;
                    dlg.Close();
                };

                dlg.AcceptButton = btnOk;
                dlg.CancelButton = btnCancel;
                dlg.Controls.Add(lblPrompt);
                dlg.Controls.Add(txtInput);
                dlg.Controls.Add(lblErr);
                dlg.Controls.Add(btnOk);
                dlg.Controls.Add(btnCancel);

                if (dlg.ShowDialog(this) == DialogResult.OK && !string.IsNullOrEmpty(validatedSpec))
                {
                    _customDnsSpec = validatedSpec;
                    int customIdx = UpsertCustomDnsOption(validatedAddr.ToString(), (ushort)validatedPort, validatedSpec);
                    RebuildTrayDnsSubmenu();
                    _cboDns.SelectedIndex = customIdx;
                    SavePreferences();
                    SyncTraySelectionMenus();
                    QueueLog(string.Format("[DNS] Özel DNS sunucusu ayarlandı: {0}", validatedSpec));
                }
            }
        }

        private int UpsertCustomDnsOption(string ip, ushort port, string spec)
        {
            DnsOption customOpt = new DnsOption(
                string.Format("Özel DNS ({0})", spec),
                ip,
                port,
                false,
                null,
                true);

            for (int i = 0; i < _cboDns.Items.Count; i++)
            {
                DnsOption existing = _cboDns.Items[i] as DnsOption;
                if (existing != null && existing.IsCustomSlot)
                {
                    _cboDns.Items[i] = customOpt;
                    return i;
                }
            }

            return _cboDns.Items.Add(customOpt);
        }

        private void OnConfigSelectionChanged(object sender, EventArgs e)
        {
            if (_isInitializing)
            {
                return;
            }

            if (sender == _cboDns && _sparkPing != null)
            {
                _sparkPing.Reset();
            }

            SavePreferences();
            SyncTraySelectionMenus();
            UpdateSniSubtitleLabel();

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

        private void OnEngineProtectionOptionChanged(object sender, EventArgs e)
        {
            if (_isInitializing)
            {
                return;
            }

            SavePreferences();
            if (_engine.IsRunning)
            {
                QueueLog("[BİLGİ] Ağ koruma seçeneği değiştirildi; motor yeniden başlatılıyor...");
                _engine.Stop();
                StartEngineInternal(false);
            }
        }

        private void OnGameModeCheckedChanged(object sender, EventArgs e)
        {
            if (_isInitializing)
            {
                return;
            }

            SavePreferences();
            _gameAutoStartCooldownUtc = DateTime.MinValue;
            _gameAbsentTicks = 0;

            if (_chkGameMode.Checked)
            {
                _gameDetectTimer.Start();
                QueueLog("[OYUN MODU] Roblox / Discord otomatik algılama etkinleştirildi (5 sn aralık).");
                CheckGameModeProcessAndStart();
            }
            else
            {
                _startedByGameMode = false;
                _gameDetectTimer.Stop();
                QueueLog("[OYUN MODU] Roblox / Discord otomatik algılama devre dışı bırakıldı.");
            }
        }

        private void GameDetectTimer_Tick(object sender, EventArgs e)
        {
            if (!_chkGameMode.Checked)
            {
                _gameAbsentTicks = 0;
                return;
            }

            if (!_engine.IsRunning)
            {
                _gameAbsentTicks = 0;
                CheckGameModeProcessAndStart();
                return;
            }

            if (IsGameOrDiscordProcessRunning())
            {
                _gameAbsentTicks = 0;
                return;
            }

            if (_startedByGameMode && _chkGameModeAutoStop.Checked)
            {
                _gameAbsentTicks++;
                if (_gameAbsentTicks >= 3)
                {
                    _gameAbsentTicks = 0;
                    _startedByGameMode = false;
                    _engine.Stop();
                    QueueLog("[OYUN MODU] Roblox ve Discord kapandı; motor otomatik durduruluyor.");
                    UpdateRunningVisualState(false);
                    TriggerBackgroundCdnPing();
                }
            }
            else
            {
                _gameAbsentTicks = 0;
            }
        }

        private void CheckGameModeProcessAndStart()
        {
            if (_engine.IsRunning)
            {
                return;
            }

            if (DateTime.UtcNow < _gameAutoStartCooldownUtc)
            {
                return;
            }

            if (!IsGameOrDiscordProcessRunning())
            {
                return;
            }

            QueueLog("[OYUN MODU] Roblox/Discord işlemi algılandı; DPI motoru otomatik başlatılıyor...");
            StartEngineInternal(true);
            if (_engine.IsRunning)
            {
                _startedByGameMode = true;
                _gameAbsentTicks = 0;
                if (_notifyIcon != null && (!this.Visible || this.WindowState == FormWindowState.Minimized))
                {
                    _notifyIcon.ShowBalloonTip(
                        2500,
                        "VeloDPI — Oyun Modu",
                        "Roblox/Discord algılandı; DPI motoru otomatik başlatıldı.",
                        ToolTipIcon.Info);
                }
            }
            else
            {
                _startedByGameMode = false;
                _gameAutoStartCooldownUtc = DateTime.UtcNow.AddSeconds(60);
            }
        }

        private static bool IsAnyProcessRunning(string[] names)
        {
            if (names == null)
            {
                return false;
            }
            for (int n = 0; n < names.Length; n++)
            {
                try
                {
                    Process[] procs = Process.GetProcessesByName(names[n]);
                    if (procs != null)
                    {
                        bool found = procs.Length > 0;
                        for (int i = 0; i < procs.Length; i++)
                        {
                            procs[i].Dispose();
                        }
                        if (found)
                        {
                            return true;
                        }
                    }
                }
                catch
                {
                }
            }
            return false;
        }

        private static bool IsRobloxProcessRunning()
        {
            return IsAnyProcessRunning(new string[] { "RobloxPlayerBeta", "RobloxStudioBeta" });
        }

        private static bool IsGameOrDiscordProcessRunning()
        {
            return IsAnyProcessRunning(new string[]
            {
                "RobloxPlayerBeta",
                "RobloxStudioBeta",
                "Discord",
                "DiscordPTB",
                "DiscordCanary"
            });
        }

        private void ToggleEngine(bool silentOnError)
        {
            _startedByGameMode = false;
            _gameAbsentTicks = 0;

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

        private void RestartEngineQuick()
        {
            if (_strategyRunning)
            {
                return;
            }

            if (_engine.IsRunning)
            {
                QueueLog("[MOTOR] Sistem tepsisinden hızlı yeniden başlatılıyor...");
                _engine.Stop();
                NetworkTools.FlushDnsCacheFast();
                _engine.ClearDohCache();
                StartEngineInternal(true);
            }
            else
            {
                _startedByGameMode = false;
                _gameAbsentTicks = 0;
                QueueLog("[MOTOR] Sistem tepsisinden motor başlatılıyor...");
                StartEngineInternal(true);
            }
        }

        private void StartEngineInternal(bool silentOnError)
        {
            DpiMode mode = GetSelectedMode();
            DnsOption dnsOpt = GetSelectedDnsOption();
            string dnsIp = dnsOpt != null ? dnsOpt.Ip : "1.1.1.1";
            ushort dnsPort = dnsOpt != null ? dnsOpt.Port : (ushort)53;
            bool useDoh = dnsOpt != null && dnsOpt.UseDohProxy;
            string dohUrl = dnsOpt != null && !string.IsNullOrEmpty(dnsOpt.DohEndpointUrl)
                ? dnsOpt.DohEndpointUrl
                : "https://1.1.1.1/dns-query";
            string dnsDisplay = GetSelectedDnsDisplayShort();

            if (mode == DpiMode.FilteredRobloxDiscord && !File.Exists(_blacklistPath))
            {
                string missingMsg = "Alan adı listesi bulunamadı: " + RelativeBlacklistDisplay;
                QueueLog("[HATA] " + missingMsg);
                if (!silentOnError)
                {
                    MessageBox.Show(missingMsg, "VeloDPI", MessageBoxButtons.OK, MessageBoxIcon.Warning);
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
            cfg.BlockIpv6Dns = _chkBlockIpv6Dns.Checked;
            cfg.EnableDiscordRtcFix = _chkDiscordRtcFix.Checked;
            cfg.SplitAtMidSni = true;
            cfg.RandomizeSniSplit = _chkRandomizeSni.Checked;
            cfg.BlockQuicInitial = _chkBlockQuic.Checked;
            cfg.UseDohProxy = useDoh;
            cfg.DohEndpointUrl = dohUrl;
            cfg.EnableDohFailover = true;

            string errorMessage;
            bool ok = _engine.Start(cfg, out errorMessage);
            if (!ok)
            {
                string errText = SanitizeText(string.IsNullOrEmpty(errorMessage) ? "Bilinmeyen başlatma hatası." : errorMessage);
                QueueLog("[HATA] Motor başlatılamadı: " + errText);
                UpdateRunningVisualState(false);

                if (silentOnError)
                {
                    if (_notifyIcon != null)
                    {
                        _notifyIcon.ShowBalloonTip(4000, "VeloDPI — Başlatma Hatası", errText, ToolTipIcon.Error);
                    }
                }
                else
                {
                    MessageBox.Show(
                        "DPI motoru başlatılamadı:\n\n" + errText,
                        "VeloDPI — Hata",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                }
                return;
            }

            _prevSnapshotUtc = DateTime.UtcNow;
            _prevTotalBytes = 0;
            _prevTotalPackets = 0;
            _lastThroughputText = "0.0 KB/s • 0 pkt/s";
            if (_sparkFlow != null)
            {
                _sparkFlow.Reset();
            }

            QueueLog(string.Format(
                "[AKTİF] Motor başlatıldı. Profil: {0} | DNS: {1} | Mid-SNI: Açık (Dinamik: {2}) | IPv6: {3} | RTC: {4} | QUIC Drop: {5} | DoH: {6}",
                _cboProfile.Text,
                dnsDisplay,
                cfg.RandomizeSniSplit ? "Açık" : "Kapalı",
                cfg.BlockIpv6Dns ? "Açık" : "Kapalı",
                cfg.EnableDiscordRtcFix ? "Açık" : "Kapalı",
                cfg.BlockQuicInitial ? "Açık" : "Kapalı",
                cfg.UseDohProxy ? "Açık" : "Kapalı"));
            UpdateRunningVisualState(true);
            RefreshTelemetryNow();
            TriggerBackgroundCdnPing();
        }

        private void UpdateRunningVisualState(bool isRunning)
        {
            _visualRunning = isRunning;
            UpdateTrayStatusIcon(isRunning);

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
                    _notifyIcon.Text = "VeloDPI — Aktif";
                }
            }
            else
            {
                _prevSnapshotUtc = DateTime.MinValue;
                _prevTotalBytes = 0;
                _prevTotalPackets = 0;
                _lastThroughputText = "0.0 KB/s • 0 pkt/s";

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
                    _notifyIcon.Text = "VeloDPI — Kapalı";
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

            string clean = SanitizeText(message);
            string formatted;
            if (clean.Length >= 10 && clean[0] == '[' && char.IsDigit(clean[1]))
            {
                formatted = clean;
            }
            else
            {
                formatted = string.Format("[{0:HH:mm:ss}] {1}", DateTime.Now, clean);
            }

            if (_logQueue.Count < 800)
            {
                _logQueue.Enqueue(formatted);
            }
        }

        private static string SanitizeText(string input)
        {
            if (string.IsNullOrEmpty(input))
            {
                return input;
            }

            string result = input;
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            if (!string.IsNullOrEmpty(baseDir))
            {
                string trimmedBase = baseDir.TrimEnd('\\', '/');
                if (trimmedBase.Length > 3)
                {
                    result = Regex.Replace(
                        result,
                        Regex.Escape(trimmedBase) + @"[\\/]?",
                        "",
                        RegexOptions.IgnoreCase);
                }
            }

            result = Regex.Replace(
                result,
                @"[A-Za-z]:\\Users\\[^\\\r\n\s]+",
                @"<yerel-dizini>",
                RegexOptions.IgnoreCase);
            result = Regex.Replace(
                result,
                @"\\OneDrive[^\\\r\n\s]*",
                string.Empty,
                RegexOptions.IgnoreCase);
            return result;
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
            if (engineRunning != _visualRunning)
            {
                UpdateRunningVisualState(engineRunning);
            }

            if (engineRunning)
            {
                DateTime nowUtc = DateTime.UtcNow;
                if (_prevSnapshotUtc != DateTime.MinValue)
                {
                    double dt = (nowUtc - _prevSnapshotUtc).TotalSeconds;
                    if (dt >= 0.2)
                    {
                        long dBytes = Math.Max(0L, snap.TotalBytesProcessed - _prevTotalBytes);
                        long dPkts = Math.Max(0L, snap.TotalPacketsProcessed - _prevTotalPackets);
                        double kbps = (dBytes / 1024.0) / dt;
                        long pps = (long)Math.Round(dPkts / dt);
                        _lastThroughputText = string.Format("{0:F1} KB/s • {1:N0} pkt/s", kbps, pps);
                        _prevSnapshotUtc = nowUtc;
                        _prevTotalBytes = snap.TotalBytesProcessed;
                        _prevTotalPackets = snap.TotalPacketsProcessed;
                        if (_sparkFlow != null)
                        {
                            _sparkFlow.Push((float)kbps);
                        }
                    }
                }
                else
                {
                    _prevSnapshotUtc = nowUtc;
                    _prevTotalBytes = snap.TotalBytesProcessed;
                    _prevTotalPackets = snap.TotalPacketsProcessed;
                }
            }
            else
            {
                _lastThroughputText = "0.0 KB/s • 0 pkt/s";
                if (_sparkFlow != null)
                {
                    _sparkFlow.Push(0.0f);
                }
            }

            _lblTlsValue.Text = snap.TlsHandshakesFragmented.ToString("N0");
            _lblTlsSub.Text = string.Format(
                "HTTP: {0:N0}  •  Sahte: {1:N0}",
                snap.HttpRequestsFragmented,
                snap.FakePacketsSent);

            _lblDnsValue.Text = snap.DnsQueriesRedirected.ToString("N0");
            _lblDnsSub.Text = string.Format(
                "{0} | IPv6:{1:N0} RTC:{2:N0} QUIC:{3:N0}",
                _lastThroughputText,
                snap.Ipv6DnsBlocked,
                snap.DiscordVoiceDesyncs,
                snap.QuicInitialsBlocked);
            _toolTip.SetToolTip(_lblDnsSub, _lblDnsSub.Text);

            string sni = string.IsNullOrEmpty(snap.LastSniDomain) ? "Bekleniyor..." : snap.LastSniDomain;
            if (_lblSniValue.Text != sni)
            {
                _lblSniValue.Text = sni;
                _toolTip.SetToolTip(_lblSniValue, sni);
            }
            UpdateSniSubtitleLabel();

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

        private void UpdateSniSubtitleLabel()
        {
            if (_lastRobloxServerInfo != null && _lastRobloxServerInfo.Found)
            {
                string gameText;
                if (_lastRobloxServerInfo.IsHighPingWarning)
                {
                    gameText = _lastRobloxServerInfo.PingMs.HasValue
                        ? string.Format("⚠ Uzak/Yüksek Ping: {0} ({1} ms)", _lastRobloxServerInfo.RegionName, _lastRobloxServerInfo.PingMs.Value)
                        : string.Format("⚠ Uzak Sunucu: {0} ({1})", _lastRobloxServerInfo.RegionName, _lastRobloxServerInfo.ServerIp);
                    _lblSniSub.ForeColor = ThemeAmber;
                }
                else
                {
                    gameText = _lastRobloxServerInfo.PingMs.HasValue
                        ? string.Format("Oyun Sunucusu: {0} ({1} ms)", _lastRobloxServerInfo.RegionName, _lastRobloxServerInfo.PingMs.Value)
                        : string.Format("Oyun Sunucusu: {0} ({1})", _lastRobloxServerInfo.RegionName, _lastRobloxServerInfo.ServerIp);
                    _lblSniSub.ForeColor = ThemeMuted;
                }
                _lblSniSub.Text = gameText;
                string tip = "Profil: " + GetSelectedModeShortLabel() + " | " + _lastRobloxServerInfo.StatusText;
                if (_lastRobloxServerInfo.IsHighPingWarning && !string.IsNullOrEmpty(_lastRobloxServerInfo.PingAdvice))
                {
                    tip += Environment.NewLine + _lastRobloxServerInfo.PingAdvice;
                }
                _toolTip.SetToolTip(_lblSniSub, tip);
            }
            else
            {
                _lblSniSub.ForeColor = ThemeMuted;
                _lblSniSub.Text = "Profil: " + GetSelectedModeShortLabel();
                _toolTip.SetToolTip(_lblSniSub, _lblSniSub.Text);
            }
        }

        private void HandleRobloxServerUpdate(RobloxServerInfo info)
        {
            _lastRobloxServerInfo = (info != null && info.Found) ? info : null;
            if (_lastRobloxServerInfo == null)
            {
                _lastWarnedRobloxServerIp = null;
            }

            UpdateSniSubtitleLabel();
            UpdateTrayInfoItems();

            if (_lastRobloxServerInfo != null && _lastRobloxServerInfo.IsHighPingWarning)
            {
                string ip = _lastRobloxServerInfo.ServerIp != null ? _lastRobloxServerInfo.ServerIp : string.Empty;
                if (!string.Equals(_lastWarnedRobloxServerIp, ip, StringComparison.OrdinalIgnoreCase))
                {
                    _lastWarnedRobloxServerIp = ip;
                    string advice = !string.IsNullOrEmpty(_lastRobloxServerInfo.PingAdvice)
                        ? _lastRobloxServerInfo.PingAdvice
                        : string.Format("Uzak veya yüksek pingli sunucu ({0}).", _lastRobloxServerInfo.RegionName);
                    QueueLog("[UYARI] " + advice);

                    if (_notifyIcon != null && (!this.Visible || this.WindowState == FormWindowState.Minimized))
                    {
                        _notifyIcon.ShowBalloonTip(
                            3500,
                            "VeloDPI — Yüksek Ping Uyarısı",
                            advice,
                            ToolTipIcon.Warning);
                    }
                }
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
            if (lower.Contains("[dns") || lower.Contains("[sni") || lower.Contains("[test]") ||
                lower.Contains("[oto-") || lower.Contains("[oyun modu]") || lower.Contains("[kısayol]") ||
                lower.Contains("[discord-rtc]") || lower.Contains("[quic-drop]") || lower.Contains("[doh") ||
                lower.Contains("[strateji") || lower.Contains("[sihirbaz]") || lower.Contains("[tanı]") ||
                lower.Contains("[bölge]") || lower.Contains("[liste]"))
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
            string dnsDisplay = GetSelectedDnsDisplayShort();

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
                                _lastPingDisplayText = string.Format("{0} ms", ms);
                                _lblPingValue.Text = _lastPingDisplayText;
                                _lblPingValue.ForeColor = ms < 65 ? ThemeEmerald : (ms < 120 ? ThemeAmber : ThemeRed);
                                if (_sparkPing != null)
                                {
                                    _sparkPing.Push((float)ms);
                                }
                            }
                            else if (row.DnsMs.HasValue)
                            {
                                _lastPingDisplayText = string.Format("DNS {0} ms", row.DnsMs.Value);
                                _lblPingValue.Text = _lastPingDisplayText;
                                _lblPingValue.ForeColor = ThemeBlue;
                            }
                            else
                            {
                                _lastPingDisplayText = "Çözümlendi";
                                _lblPingValue.Text = _lastPingDisplayText;
                                _lblPingValue.ForeColor = ThemeEmerald;
                            }

                            string ipText = string.IsNullOrEmpty(row.ResolvedIp) ? "-" : row.ResolvedIp;
                            if (row.JitterMs.HasValue)
                            {
                                _lblPingSub.Text = string.Format(
                                    "IP: {0}  •  DNS: {1}  •  Jitter: {2} ms",
                                    ipText,
                                    dnsDisplay,
                                    row.JitterMs.Value);
                            }
                            else
                            {
                                _lblPingSub.Text = string.Format("IP: {0}  •  DNS: {1}", ipText, dnsDisplay);
                            }
                            _toolTip.SetToolTip(_lblPingSub, _lblPingSub.Text);
                        }
                        else
                        {
                            _lastPingDisplayText = "Erişim Yok";
                            _lblPingValue.Text = _lastPingDisplayText;
                            _lblPingValue.ForeColor = ThemeRed;
                            _lblPingSub.Text = string.Format("DNS: {0}  •  {1}", dnsDisplay, row != null ? row.StatusText : "Zaman aşımı");
                            _toolTip.SetToolTip(_lblPingSub, _lblPingSub.Text);
                        }
                        UpdateTrayInfoItems();
                    }));
                }
                catch
                {
                }
            });
        }

        private void TriggerBackgroundRobloxServerCheck()
        {
            if (!IsRobloxProcessRunning())
            {
                if (_lastRobloxServerInfo != null || !string.IsNullOrEmpty(_lastWarnedRobloxServerIp))
                {
                    _lastRobloxServerInfo = null;
                    _lastWarnedRobloxServerIp = null;
                    UpdateSniSubtitleLabel();
                    UpdateTrayInfoItems();
                }
                return;
            }

            if (Interlocked.CompareExchange(ref _serverProbeInFlight, 1, 0) != 0)
            {
                return;
            }

            Task.Run(delegate
            {
                RobloxServerInfo info = null;
                try
                {
                    info = NetworkTools.GetLatestRobloxServer();
                }
                catch
                {
                    info = null;
                }
                finally
                {
                    Interlocked.Exchange(ref _serverProbeInFlight, 0);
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
                        HandleRobloxServerUpdate(info);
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
            string dnsDisplay = GetSelectedDnsDisplayShort();
            QueueLog(string.Format("[DNS] Önbellek temizleniyor ve Roblox CDN/API alan adları ısıtılıyor (DNS: {0})...", dnsDisplay));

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
                        if (this.IsDisposed)
                        {
                            return;
                        }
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
            if (_benchmarkRunning || _autoTuneRunning)
            {
                return;
            }

            _benchmarkRunning = true;
            _btnRunBenchmark.Enabled = false;
            _btnAutoTune.Enabled = false;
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
                        _btnAutoTune.Enabled = true;
                        _btnRunBenchmark.Text = "Hız Testini Başlat";

                        if (!string.IsNullOrEmpty(errorText))
                        {
                            _lblBenchmarkSummary.Text = "Test hatası: " + SanitizeText(errorText);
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
                string jitterMsText = row.JitterMs.HasValue ? string.Format("{0} ms", row.JitterMs.Value) : "-";
                string resolvedIp = string.IsNullOrEmpty(row.ResolvedIp) ? "-" : row.ResolvedIp;
                string statusText = string.IsNullOrEmpty(row.StatusText) ? (row.Success ? "Başarılı" : "Başarısız") : row.StatusText;

                int rowIdx = _dgvBenchmark.Rows.Add(
                    row.ProviderName,
                    row.DnsIp,
                    row.Domain,
                    resolvedIp,
                    dnsMsText,
                    pingMsText,
                    jitterMsText,
                    statusText);

                DataGridViewRow gridRow = _dgvBenchmark.Rows[rowIdx];
                gridRow.Cells[7].Style.ForeColor = row.Success ? ThemeEmerald : ThemeRed;

                if (row.PingMs.HasValue)
                {
                    int p = row.PingMs.Value;
                    gridRow.Cells[5].Style.ForeColor = p < 65 ? ThemeEmerald : (p < 120 ? ThemeAmber : ThemeRed);
                }

                if (row.JitterMs.HasValue)
                {
                    int j = row.JitterMs.Value;
                    gridRow.Cells[6].Style.ForeColor = j < 15 ? ThemeEmerald : (j < 35 ? ThemeAmber : ThemeRed);
                }

                if (row.Success && string.Equals(row.Domain, "tr.rbxcdn.com", StringComparison.OrdinalIgnoreCase))
                {
                    int score = (row.PingMs.HasValue ? row.PingMs.Value : 9999)
                        + (row.DnsMs.HasValue ? row.DnsMs.Value : 999)
                        + (row.JitterMs.HasValue ? row.JitterMs.Value : 0);
                    int bestScore = bestCdn == null
                        ? int.MaxValue
                        : (bestCdn.PingMs.HasValue ? bestCdn.PingMs.Value : 9999)
                            + (bestCdn.DnsMs.HasValue ? bestCdn.DnsMs.Value : 999)
                            + (bestCdn.JitterMs.HasValue ? bestCdn.JitterMs.Value : 0);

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
                string bestJitter = bestCdn.JitterMs.HasValue ? string.Format(", {0} ms jitter", bestCdn.JitterMs.Value) : "";
                _lblBenchmarkSummary.Text = string.Format(
                    "En hızlı CDN: {0} ({1}) — {2}, {3}{4}",
                    bestCdn.ProviderName,
                    bestCdn.DnsIp,
                    bestPing,
                    bestDns,
                    bestJitter);
                _lblBenchmarkSummary.ForeColor = ThemeEmerald;
                _toolTip.SetToolTip(_lblBenchmarkSummary, _lblBenchmarkSummary.Text);
                QueueLog(string.Format("[OK] Hız testi tamamlandı. Önerilen: {0} ({1})", bestCdn.ProviderName, bestCdn.DnsIp));
            }
            else
            {
                _lblBenchmarkSummary.Text = "Test tamamlandı; ayrıntılar tabloda listelendi.";
                _lblBenchmarkSummary.ForeColor = ThemeMuted;
                _toolTip.SetToolTip(_lblBenchmarkSummary, _lblBenchmarkSummary.Text);
            }
        }

        private void RunAutoTuneAsync()
        {
            if (_benchmarkRunning || _autoTuneRunning)
            {
                return;
            }

            _autoTuneRunning = true;
            _btnRunBenchmark.Enabled = false;
            _btnAutoTune.Enabled = false;
            _btnAutoTune.Text = "Optimize Ediliyor...";
            _lblBenchmarkSummary.Text = "En düşük ping + jitter sunan DNS otomatik seçiliyor...";
            _lblBenchmarkSummary.ForeColor = ThemeBlue;

            QueueLog("[OTO-OPTİMİZE] En uygun DNS sunucusu belirleniyor...");

            Task.Run(delegate
            {
                AutoTuneResult result = null;
                string errorText = null;
                try
                {
                    result = NetworkTools.RunAutoTune(delegate(string msg) { QueueLog(msg); });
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

                        _autoTuneRunning = false;
                        _btnRunBenchmark.Enabled = true;
                        _btnAutoTune.Enabled = true;
                        _btnAutoTune.Text = "⚡ Oto-Optimize";

                        if (!string.IsNullOrEmpty(errorText))
                        {
                            _lblBenchmarkSummary.Text = "Oto-Optimize hatası: " + SanitizeText(errorText);
                            _lblBenchmarkSummary.ForeColor = ThemeRed;
                            QueueLog("[HATA] Oto-Optimize başarısız: " + errorText);
                            return;
                        }

                        ApplyAutoTuneResult(result);
                    }));
                }
                catch
                {
                }
            });
        }

        private void ApplyAutoTuneResult(AutoTuneResult result)
        {
            if (result == null || !result.Success)
            {
                string failMsg = result != null && !string.IsNullOrEmpty(result.Summary)
                    ? result.Summary
                    : "Uygun DNS sunucusu bulunamadı.";
                _lblBenchmarkSummary.Text = failMsg;
                _lblBenchmarkSummary.ForeColor = ThemeAmber;
                _toolTip.SetToolTip(_lblBenchmarkSummary, failMsg);
                QueueLog("[UYARI] Oto-Optimize: " + failMsg);
                return;
            }

            int matchedIndex = FindDnsComboIndex(result.BestDnsEndpoint, false);
            if (matchedIndex >= 0)
            {
                if (_cboDns.SelectedIndex != matchedIndex)
                {
                    _cboDns.SelectedIndex = matchedIndex;
                }
                else
                {
                    SavePreferences();
                    SyncTraySelectionMenus();
                    TriggerBackgroundCdnPing();
                }
            }

            string summary = !string.IsNullOrEmpty(result.Summary)
                ? result.Summary
                : string.Format("Oto-Optimize tamamlandı: {0} ({1})", result.BestDnsName, result.BestDnsEndpoint);
            _lblBenchmarkSummary.Text = summary;
            _lblBenchmarkSummary.ForeColor = ThemeEmerald;
            _toolTip.SetToolTip(_lblBenchmarkSummary, summary);
            QueueLog("[OK] " + summary);
        }

        private int FindDnsComboIndex(string endpointSpec, bool preferDoh)
        {
            if (string.IsNullOrEmpty(endpointSpec))
            {
                return -1;
            }

            string normalized = endpointSpec.Trim();
            if (normalized.EndsWith(":53", StringComparison.Ordinal))
            {
                normalized = normalized.Substring(0, normalized.Length - 3);
            }

            for (int i = 0; i < _cboDns.Items.Count; i++)
            {
                DnsOption opt = _cboDns.Items[i] as DnsOption;
                if (opt != null &&
                    opt.UseDohProxy == preferDoh &&
                    !opt.IsCustomSlot &&
                    string.Equals(opt.EndpointString, normalized, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }
            return -1;
        }

        private void RunDiagnosticsAsync()
        {
            if (_diagRunning || _strategyRunning)
            {
                return;
            }

            _diagRunning = true;
            SetDiagnosticsButtonsEnabled(false);
            _btnRunDiagnostics.Text = "Tanı Çalışıyor...";
            _lblDiagnosticsSummary.Text = "WinDivert sürücüsü, çakışan servisler, TLS ve DoH erişimi kontrol ediliyor...";
            _lblDiagnosticsSummary.ForeColor = ThemeBlue;
            SetupDiagnosticsGridColumns();
            _dgvDiagnostics.Rows.Clear();

            QueueLog("[TANI] Bağlantı tanısı başlatıldı...");

            Task.Run(delegate
            {
                List<DiagnosticCheckRow> rows = null;
                string errorText = null;
                try
                {
                    rows = NetworkTools.RunDiagnostics(delegate(string msg) { QueueLog(msg); });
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

                        _diagRunning = false;
                        SetDiagnosticsButtonsEnabled(true);
                        _btnRunDiagnostics.Text = "🔍 Bağlantı Tanısı Çalıştır";

                        if (!string.IsNullOrEmpty(errorText))
                        {
                            _lblDiagnosticsSummary.Text = "Tanı hatası: " + SanitizeText(errorText);
                            _lblDiagnosticsSummary.ForeColor = ThemeRed;
                            QueueLog("[HATA] Bağlantı tanısı başarısız: " + errorText);
                            return;
                        }

                        _lastDiagRows = rows;
                        PopulateDiagnosticsGrid(rows);
                    }));
                }
                catch
                {
                }
            });
        }

        private void PopulateDiagnosticsGrid(List<DiagnosticCheckRow> rows)
        {
            _dgvDiagnostics.Rows.Clear();
            if (rows == null || rows.Count == 0)
            {
                _lblDiagnosticsSummary.Text = "Tanı sonucu alınamadı.";
                _lblDiagnosticsSummary.ForeColor = ThemeAmber;
                return;
            }

            int passedCount = 0;
            for (int i = 0; i < rows.Count; i++)
            {
                DiagnosticCheckRow r = rows[i];
                if (r.Passed)
                {
                    passedCount++;
                }

                int rowIdx = _dgvDiagnostics.Rows.Add(
                    r.CheckName,
                    r.Passed ? "BAŞARILI" : "SORUN / UYARI",
                    string.IsNullOrEmpty(r.Details) ? "-" : r.Details,
                    string.IsNullOrEmpty(r.Recommendation) ? "-" : r.Recommendation);

                DataGridViewRow gridRow = _dgvDiagnostics.Rows[rowIdx];
                gridRow.Cells[1].Style.ForeColor = r.Passed ? ThemeEmerald : ThemeAmber;
            }

            _lblDiagnosticsSummary.Text = string.Format(
                "Bağlantı tanısı tamamlandı: {0}/{1} kontrol sorunsuz geçti.",
                passedCount,
                rows.Count);
            _lblDiagnosticsSummary.ForeColor = passedCount == rows.Count ? ThemeEmerald : ThemeAmber;
            QueueLog(string.Format("[OK] Bağlantı tanısı tamamlandı ({0}/{1} geçti).", passedCount, rows.Count));
        }

        private void RunRegionPingAsync()
        {
            if (_diagRunning || _strategyRunning)
            {
                return;
            }

            _diagRunning = true;
            SetDiagnosticsButtonsEnabled(false);
            _btnRunRegionPing.Text = "Ölçülüyor...";
            _lblDiagnosticsSummary.Text = "İstanbul Roblox CDN, Frankfurt, Amsterdam, Londra ve Discord Gateway gecikmeleri ölçülüyor...";
            _lblDiagnosticsSummary.ForeColor = ThemeBlue;
            SetupRegionPingGridColumns();
            _dgvDiagnostics.Rows.Clear();

            string dnsEndpoint = GetSelectedDnsEndpointString();
            QueueLog(string.Format("[BÖLGE] Bölge Ping & Jitter ölçümü başlatıldı (DNS: {0})...", dnsEndpoint));

            Task.Run(delegate
            {
                List<RegionPingRow> rows = null;
                RobloxServerInfo srvInfo = null;
                string errorText = null;
                try
                {
                    rows = NetworkTools.RunRegionPingTest(dnsEndpoint, delegate(string msg) { QueueLog(msg); });
                    srvInfo = NetworkTools.GetLatestRobloxServer();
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

                        _diagRunning = false;
                        SetDiagnosticsButtonsEnabled(true);
                        _btnRunRegionPing.Text = "🌍 Bölge Ping Ölç";

                        if (!string.IsNullOrEmpty(errorText))
                        {
                            _lblDiagnosticsSummary.Text = "Bölge ping hatası: " + SanitizeText(errorText);
                            _lblDiagnosticsSummary.ForeColor = ThemeRed;
                            QueueLog("[HATA] Bölge ping başarısız: " + errorText);
                            return;
                        }

                        _lastRegionRows = rows;
                        if (srvInfo != null && srvInfo.Found)
                        {
                            HandleRobloxServerUpdate(srvInfo);
                        }
                        PopulateRegionPingGrid(rows, srvInfo);
                    }));
                }
                catch
                {
                }
            });
        }

        private void PopulateRegionPingGrid(List<RegionPingRow> rows, RobloxServerInfo srvInfo)
        {
            _dgvDiagnostics.Rows.Clear();
            if (rows == null || rows.Count == 0)
            {
                _lblDiagnosticsSummary.Text = "Bölge ping sonucu alınamadı.";
                _lblDiagnosticsSummary.ForeColor = ThemeAmber;
                return;
            }

            RegionPingRow fastest = null;
            for (int i = 0; i < rows.Count; i++)
            {
                RegionPingRow r = rows[i];
                string pingText = r.PingMs.HasValue ? string.Format("{0} ms", r.PingMs.Value) : "-";
                string jitterText = r.JitterMs.HasValue ? string.Format("{0} ms", r.JitterMs.Value) : "-";
                string ipText = string.IsNullOrEmpty(r.ResolvedIp) ? "-" : r.ResolvedIp;
                string statusText = string.IsNullOrEmpty(r.StatusText) ? (r.Success ? "Başarılı" : "Başarısız") : r.StatusText;

                int rowIdx = _dgvDiagnostics.Rows.Add(
                    r.RegionName,
                    r.TargetHost,
                    ipText,
                    pingText,
                    jitterText,
                    statusText);

                DataGridViewRow gridRow = _dgvDiagnostics.Rows[rowIdx];
                gridRow.Cells[5].Style.ForeColor = r.Success ? ThemeEmerald : ThemeRed;

                if (r.PingMs.HasValue)
                {
                    int p = r.PingMs.Value;
                    gridRow.Cells[3].Style.ForeColor = p < 65 ? ThemeEmerald : (p < 120 ? ThemeAmber : ThemeRed);
                }

                if (r.JitterMs.HasValue)
                {
                    int j = r.JitterMs.Value;
                    gridRow.Cells[4].Style.ForeColor = j < 15 ? ThemeEmerald : (j < 35 ? ThemeAmber : ThemeRed);
                }

                if (r.Success && r.PingMs.HasValue)
                {
                    if (fastest == null || r.PingMs.Value < fastest.PingMs.Value)
                    {
                        fastest = r;
                    }
                }
            }

            string srvSuffix = string.Empty;
            if (srvInfo != null && srvInfo.Found)
            {
                srvSuffix = srvInfo.PingMs.HasValue
                    ? string.Format("  |  Oyun Sunucusu: {0} ({1} ms)", srvInfo.RegionName, srvInfo.PingMs.Value)
                    : string.Format("  |  Oyun Sunucusu: {0}", srvInfo.RegionName);
            }

            if (fastest != null)
            {
                string jTxt = fastest.JitterMs.HasValue ? string.Format(", {0} ms jitter", fastest.JitterMs.Value) : "";
                _lblDiagnosticsSummary.Text = string.Format(
                    "En düşük gecikme: {0} ({1} ms{2}){3}",
                    fastest.RegionName,
                    fastest.PingMs.Value,
                    jTxt,
                    srvSuffix);
                _lblDiagnosticsSummary.ForeColor = ThemeEmerald;
            }
            else
            {
                _lblDiagnosticsSummary.Text = "Bölge ping ölçümü tamamlandı." + srvSuffix;
                _lblDiagnosticsSummary.ForeColor = ThemeMuted;
            }

            QueueLog("[OK] Bölge Ping & Jitter ölçümü tamamlandı.");
        }

        private void RunStrategyFinderAsync()
        {
            if (_strategyRunning)
            {
                if (!_strategyCancelRequested)
                {
                    _strategyCancelRequested = true;
                    _btnStrategyFinder.Text = "⏹️ Durduruluyor...";
                    _btnStrategyFinder.Enabled = false;
                    if (_btnQuickWizard != null)
                    {
                        _btnQuickWizard.Text = "⏹️ Durduruluyor...";
                        _btnQuickWizard.Enabled = false;
                    }
                    _lblDiagnosticsSummary.Text = "Tarama kullanıcı isteğiyle durduruluyor...";
                    _lblDiagnosticsSummary.ForeColor = ThemeAmber;
                    QueueLog("[STRATEJİ] Kademeli tarama durdurma isteği gönderildi...");
                }
                return;
            }

            if (_diagRunning)
            {
                return;
            }

            bool wasEngineRunning = _engine.IsRunning;
            if (wasEngineRunning)
            {
                QueueLog("[STRATEJİ] Kademeli tarama için mevcut motor geçici olarak durduruluyor...");
                _engine.Stop();
                UpdateRunningVisualState(false);
            }

            _strategyRunning = true;
            _strategyCancelRequested = false;
            SetDiagnosticsButtonsEnabled(false);
            SetHeaderConfigControlsEnabled(false);
            _btnStartStop.Enabled = false;
            _chkStopOnFirstPass.Enabled = false;

            _btnStrategyFinder.Enabled = true;
            _btnStrategyFinder.Text = "⏹️ Taramayı Durdur";
            _btnStrategyFinder.BackColor = ThemeRedDark;
            if (_btnQuickWizard != null)
            {
                _btnQuickWizard.Enabled = true;
                _btnQuickWizard.Text = "⏹️ Taramayı Durdur";
                _btnQuickWizard.BackColor = ThemeRedDark;
            }

            _lblDiagnosticsSummary.Text = "⏳ Test ediliyor (1/6): En hafif (%0 hız etkili) yöntemden başlanıyor...";
            _lblDiagnosticsSummary.ForeColor = ThemeBlue;
            SetupStrategyFinderGridColumns();
            _dgvDiagnostics.Rows.Clear();
            _lastStrategyRows = new List<StrategyTestRow>();

            string dnsEndpoint = GetSelectedDnsEndpointString();
            string blacklistPath = _blacklistPath;
            bool stopOnFirstPass = _chkStopOnFirstPass.Checked;
            QueueLog(string.Format(
                "[STRATEJİ] Kademeli En Hafif Ayar Bulucu başlatıldı (İlk geçende dur: {0})...",
                stopOnFirstPass ? "Açık" : "Kapalı"));

            Task.Run(delegate
            {
                StrategyFinderResult res = null;
                string errText = null;
                try
                {
                    res = NetworkTools.RunProgressiveStrategyFinder(
                        dnsEndpoint,
                        blacklistPath,
                        stopOnFirstPass,
                        delegate { return _strategyCancelRequested; },
                        delegate(StrategyTestRow tierRow, int currentStep, int totalSteps)
                        {
                            if (this.IsDisposed || !this.IsHandleCreated || tierRow == null)
                            {
                                return;
                            }
                            try
                            {
                                this.BeginInvoke(new Action(delegate
                                {
                                    if (this.IsDisposed || !_strategyRunning)
                                    {
                                        return;
                                    }

                                    _lastStrategyRows.Add(tierRow);
                                    AppendStrategyRow(tierRow);

                                    if (_strategyCancelRequested)
                                    {
                                        _lblDiagnosticsSummary.Text = string.Format(
                                            "⏹️ Durduruluyor ({0}/{1}): {2}",
                                            currentStep,
                                            totalSteps,
                                            tierRow.ProfileName);
                                        _lblDiagnosticsSummary.ForeColor = ThemeAmber;
                                    }
                                    else if (stopOnFirstPass && tierRow.Success)
                                    {
                                        _lblDiagnosticsSummary.Text = string.Format(
                                            "✅ En hafif çalışan ayar bulundu ({0}/{1}): {2}",
                                            currentStep,
                                            totalSteps,
                                            tierRow.ProfileName);
                                        _lblDiagnosticsSummary.ForeColor = ThemeEmerald;
                                    }
                                    else if (currentStep < totalSteps)
                                    {
                                        _lblDiagnosticsSummary.Text = string.Format(
                                            "⏳ Test ediliyor ({0}/{1}): Sonuç alındı ({2}), sonraki kademe deneniyor...",
                                            currentStep + 1,
                                            totalSteps,
                                            tierRow.ProfileName);
                                        _lblDiagnosticsSummary.ForeColor = ThemeBlue;
                                    }
                                    else
                                    {
                                        _lblDiagnosticsSummary.Text = string.Format(
                                            "⏳ Değerlendiriliyor ({0}/{1}): En uygun ayar seçiliyor...",
                                            currentStep,
                                            totalSteps);
                                        _lblDiagnosticsSummary.ForeColor = ThemeBlue;
                                    }
                                }));
                            }
                            catch
                            {
                            }
                        },
                        delegate(string msg) { QueueLog(msg); });
                }
                catch (Exception ex)
                {
                    errText = ex.Message;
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

                        _strategyRunning = false;
                        _strategyCancelRequested = false;
                        SetDiagnosticsButtonsEnabled(true);
                        SetHeaderConfigControlsEnabled(true);
                        _btnStartStop.Enabled = true;
                        _chkStopOnFirstPass.Enabled = true;

                        _btnStrategyFinder.Enabled = true;
                        _btnStrategyFinder.Text = "✨ En Hafif Ayarı Bul (Kademeli)";
                        _btnStrategyFinder.BackColor = ThemeBlueDark;
                        if (_btnQuickWizard != null)
                        {
                            _btnQuickWizard.Enabled = true;
                            _btnQuickWizard.Text = "✨ En Hafif Ayarı Bul";
                            _btnQuickWizard.BackColor = ThemeBlue;
                        }

                        if (!string.IsNullOrEmpty(errText) || res == null)
                        {
                            string msg = SanitizeText(string.IsNullOrEmpty(errText) ? "Strateji taraması tamamlanamadı." : errText);
                            _lblDiagnosticsSummary.Text = "Tarama hatası: " + msg;
                            _lblDiagnosticsSummary.ForeColor = ThemeRed;
                            QueueLog("[HATA] Kademeli Strateji Bulucu: " + msg);
                            if (wasEngineRunning)
                            {
                                StartEngineInternal(true);
                            }
                            return;
                        }

                        _lastStrategyRows = res.Rows;
                        PopulateStrategyFinderGrid(res);

                        if (res.Cancelled)
                        {
                            QueueLog("[STRATEJİ] Kademeli tarama kullanıcı tarafından durduruldu.");
                            if (wasEngineRunning)
                            {
                                StartEngineInternal(true);
                            }
                            return;
                        }

                        if (res.Success)
                        {
                            _isInitializing = true;

                            int profIdx = FindProfileComboIndex(res.RecommendedMode);
                            if (profIdx >= 0 && _cboProfile.SelectedIndex != profIdx)
                            {
                                _cboProfile.SelectedIndex = profIdx;
                            }

                            int dnsIdx = SelectDnsOptionFromStrategy(
                                res.RecommendedDnsEndpoint,
                                res.RecommendedUseDohProxy,
                                res.RecommendedDohEndpointUrl);
                            if (dnsIdx >= 0 && _cboDns.SelectedIndex != dnsIdx)
                            {
                                _cboDns.SelectedIndex = dnsIdx;
                            }

                            _chkBlockQuic.Checked = res.RecommendedBlockQuicInitial;
                            _isInitializing = false;

                            SavePreferences();
                            SyncTraySelectionMenus();
                            UpdateSniSubtitleLabel();

                            QueueLog(string.Format(
                                "[STRATEJİ] Kazanan ayar uygulandı: {0} | Hız Etkisi: {1} | DNS: {2} | QUIC Drop: {3}",
                                res.RecommendedProfileName,
                                string.IsNullOrEmpty(res.RecommendedSpeedImpact) ? "-" : res.RecommendedSpeedImpact,
                                GetSelectedDnsDisplayShort(),
                                _chkBlockQuic.Checked ? "Açık" : "Kapalı"));
                            StartEngineInternal(false);
                        }
                        else if (wasEngineRunning)
                        {
                            StartEngineInternal(true);
                        }
                    }));
                }
                catch
                {
                }
            });
        }

        private void AppendStrategyRow(StrategyTestRow row)
        {
            if (row == null)
            {
                return;
            }

            string profileText = row.SelectedAsWinner ? ("★ " + row.ProfileName) : row.ProfileName;
            string impactText = string.IsNullOrEmpty(row.SpeedImpact) ? "-" : row.SpeedImpact;
            string dnsText = !string.IsNullOrEmpty(row.DnsSummary)
                ? row.DnsSummary
                : (row.UseDohProxy ? "DoH HTTPS" : (string.IsNullOrEmpty(row.DnsEndpoint) ? "-" : row.DnsEndpoint));
            string passedTxt = string.Format("{0}/{1}", row.PassedCount, row.TotalCount);
            string rttTxt = row.AvgHandshakeMs > 0 ? string.Format("{0} ms", row.AvgHandshakeMs) : "-";
            string statusBadge = row.SelectedAsWinner
                ? "★ SEÇİLDİ"
                : (row.Success ? "BAŞARILI" : (row.PassedCount > 0 ? "KISMİ" : "BAŞARISIZ"));
            string detailText = string.IsNullOrEmpty(row.Summary)
                ? statusBadge
                : string.Format("{0} — {1}", statusBadge, SanitizeText(row.Summary));

            int rowIdx = _dgvDiagnostics.Rows.Add(
                profileText,
                impactText,
                dnsText,
                passedTxt,
                rttTxt,
                detailText);

            DataGridViewRow gridRow = _dgvDiagnostics.Rows[rowIdx];
            Color statusColor = row.Success ? ThemeEmerald : (row.PassedCount > 0 ? ThemeAmber : ThemeRed);
            gridRow.Cells[3].Style.ForeColor = statusColor;
            gridRow.Cells[5].Style.ForeColor = statusColor;

            if (row.SelectedAsWinner)
            {
                gridRow.DefaultCellStyle.BackColor = ThemeEmeraldBg;
                gridRow.DefaultCellStyle.ForeColor = ThemeText;
                gridRow.DefaultCellStyle.SelectionBackColor = ThemeEmeraldDark;
                gridRow.Cells[0].Style.Font = _dgvDiagnostics.ColumnHeadersDefaultCellStyle.Font;
                gridRow.Cells[5].Style.Font = _dgvDiagnostics.ColumnHeadersDefaultCellStyle.Font;
                gridRow.Cells[5].Style.ForeColor = ThemeEmerald;
                gridRow.Selected = true;
            }
        }

        private void PopulateStrategyFinderGrid(StrategyFinderResult res)
        {
            _dgvDiagnostics.Rows.Clear();
            if (res.Rows != null)
            {
                for (int i = 0; i < res.Rows.Count; i++)
                {
                    AppendStrategyRow(res.Rows[i]);
                }
            }

            if (res.Cancelled)
            {
                _lblDiagnosticsSummary.Text = string.IsNullOrEmpty(res.Details)
                    ? "Tarama kullanıcı tarafından durduruldu."
                    : res.Details;
                _lblDiagnosticsSummary.ForeColor = ThemeAmber;
            }
            else if (res.Success)
            {
                _lblDiagnosticsSummary.Text = string.IsNullOrEmpty(res.Details)
                    ? "En uygun hafif ayar bulundu ve uygulandı."
                    : res.Details;
                _lblDiagnosticsSummary.ForeColor = ThemeEmerald;
            }
            else
            {
                string baseFail = string.IsNullOrEmpty(res.Details)
                    ? "Çalışan bir bypass kademesi bulunamadı."
                    : res.Details;
                _lblDiagnosticsSummary.Text = baseFail + " (Antivirüs/Defender veya ağ bağlantısını kontrol edin.)";
                _lblDiagnosticsSummary.ForeColor = ThemeAmber;
            }
            _toolTip.SetToolTip(_lblDiagnosticsSummary, _lblDiagnosticsSummary.Text);
        }

        private int SelectDnsOptionFromStrategy(string dnsEndpoint, bool useDohProxy, string dohEndpointUrl)
        {
            if (useDohProxy)
            {
                if (!string.IsNullOrEmpty(dohEndpointUrl))
                {
                    for (int i = 0; i < _cboDns.Items.Count; i++)
                    {
                        DnsOption opt = _cboDns.Items[i] as DnsOption;
                        if (opt != null &&
                            opt.UseDohProxy &&
                            !string.IsNullOrEmpty(opt.DohEndpointUrl) &&
                            string.Equals(opt.DohEndpointUrl, dohEndpointUrl, StringComparison.OrdinalIgnoreCase))
                        {
                            return i;
                        }
                    }
                }

                string normDohIp = string.IsNullOrEmpty(dnsEndpoint) ? string.Empty : dnsEndpoint.Trim();
                if (normDohIp.EndsWith(":53", StringComparison.Ordinal))
                {
                    normDohIp = normDohIp.Substring(0, normDohIp.Length - 3);
                }
                if (!string.IsNullOrEmpty(normDohIp))
                {
                    for (int i = 0; i < _cboDns.Items.Count; i++)
                    {
                        DnsOption opt = _cboDns.Items[i] as DnsOption;
                        if (opt != null &&
                            opt.UseDohProxy &&
                            string.Equals(opt.Ip, normDohIp, StringComparison.OrdinalIgnoreCase))
                        {
                            return i;
                        }
                    }
                }

                for (int i = 0; i < _cboDns.Items.Count; i++)
                {
                    DnsOption opt = _cboDns.Items[i] as DnsOption;
                    if (opt != null && opt.UseDohProxy)
                    {
                        return i;
                    }
                }
                return -1;
            }

            string normalized = string.IsNullOrEmpty(dnsEndpoint) ? "1.1.1.1" : dnsEndpoint.Trim();
            if (normalized.EndsWith(":53", StringComparison.Ordinal))
            {
                normalized = normalized.Substring(0, normalized.Length - 3);
            }

            int presetIdx = FindDnsComboIndex(normalized, false);
            if (presetIdx >= 0)
            {
                return presetIdx;
            }

            for (int i = 0; i < _cboDns.Items.Count; i++)
            {
                DnsOption opt = _cboDns.Items[i] as DnsOption;
                if (opt != null &&
                    !opt.UseDohProxy &&
                    string.Equals(opt.EndpointString, normalized, StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }

            IPAddress addr;
            int port;
            if (NetworkTools.ParseDnsEndpoint(normalized, out addr, out port))
            {
                string canonical = port == 53 ? addr.ToString() : string.Format("{0}:{1}", addr, port);
                _customDnsSpec = canonical;
                int customIdx = UpsertCustomDnsOption(addr.ToString(), (ushort)port, canonical);
                RebuildTrayDnsSubmenu();
                return customIdx;
            }

            return -1;
        }

        private void SetHeaderConfigControlsEnabled(bool enabled)
        {
            if (_cboProfile != null)
            {
                _cboProfile.Enabled = enabled;
            }
            if (_cboDns != null)
            {
                _cboDns.Enabled = enabled;
            }
            if (_btnCustomDns != null)
            {
                _btnCustomDns.Enabled = enabled;
            }
        }

        private int FindProfileComboIndex(DpiMode mode)
        {
            for (int i = 0; i < _cboProfile.Items.Count; i++)
            {
                ProfileOption opt = _cboProfile.Items[i] as ProfileOption;
                if (opt != null && opt.Mode == mode)
                {
                    return i;
                }
            }
            return -1;
        }

        private void ExportSupportReport()
        {
            using (SaveFileDialog sfd = new SaveFileDialog())
            {
                sfd.Title = "Tanı ve Destek Raporunu Dışa Aktar";
                sfd.Filter = "Metin Raporu (*.txt)|*.txt|Tüm Dosyalar (*.*)|*.*";
                sfd.FileName = string.Format("VeloDPI-Rapor-{0:yyyyMMdd-HHmm}.txt", DateTime.Now);

                if (sfd.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }

                try
                {
                    FlushLogQueue();
                    DpiStatsSnapshot snap = _engine.GetSnapshot();
                    RobloxServerInfo srv = _lastRobloxServerInfo;
                    if (srv == null)
                    {
                        try { srv = NetworkTools.GetLatestRobloxServer(); } catch { srv = null; }
                    }

                    StringBuilder sb = new StringBuilder();
                    sb.AppendLine("=== VeloDPI v" + AppVersion + " Destek & Tanı Raporu ===");
                    sb.AppendLine("Oluşturulma: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                    sb.AppendLine("Çalışma Profili: " + _cboProfile.Text);
                    sb.AppendLine("DNS Ayarı: " + _cboDns.Text);
                    sb.AppendLine("Ayarlar: IPv6Koruma=" + _chkBlockIpv6Dns.Checked +
                        ", DiscordRTC=" + _chkDiscordRtcFix.Checked +
                        ", QuicDrop=" + _chkBlockQuic.Checked +
                        ", DinamikSNI=" + _chkRandomizeSni.Checked +
                        ", OtoOnarim=" + _chkAutoHeal.Checked +
                        ", OyunModu=" + _chkGameMode.Checked +
                        ", OyunOtoDurdur=" + _chkGameModeAutoStop.Checked +
                        ", IlkGecendeDur=" + _chkStopOnFirstPass.Checked);

                    if (snap != null)
                    {
                        sb.AppendLine(string.Format(
                            "Motor Telemetri: Çalışıyor={0}, TLS={1}, HTTP={2}, Sahte={3}, DNS={4}, IPv6={5}, RTC={6}, QUIC={7}, DoHYedek={8}, AktifDoH={9}, Paket={10}, Bayt={11}, SonSNI={12}",
                            snap.IsRunning,
                            snap.TlsHandshakesFragmented,
                            snap.HttpRequestsFragmented,
                            snap.FakePacketsSent,
                            snap.DnsQueriesRedirected,
                            snap.Ipv6DnsBlocked,
                            snap.DiscordVoiceDesyncs,
                            snap.QuicInitialsBlocked,
                            snap.DohFailoverSwitches,
                            string.IsNullOrEmpty(snap.ActiveDohEndpoint) ? "-" : snap.ActiveDohEndpoint,
                            snap.TotalPacketsProcessed,
                            snap.TotalBytesProcessed,
                            string.IsNullOrEmpty(snap.LastSniDomain) ? "-" : snap.LastSniDomain));
                    }

                    if (srv != null)
                    {
                        sb.AppendLine("Roblox Sunucu: " + SanitizeText(srv.StatusText));
                    }

                    if (_lastDiagRows != null && _lastDiagRows.Count > 0)
                    {
                        sb.AppendLine();
                        sb.AppendLine("--- Bağlantı Tanısı Sonuçları ---");
                        for (int i = 0; i < _lastDiagRows.Count; i++)
                        {
                            DiagnosticCheckRow d = _lastDiagRows[i];
                            sb.AppendLine(string.Format("[{0}] {1}: {2} | Öneri: {3}",
                                d.Passed ? "OK" : "UYARI",
                                d.CheckName,
                                SanitizeText(d.Details),
                                SanitizeText(d.Recommendation)));
                        }
                    }

                    if (_lastRegionRows != null && _lastRegionRows.Count > 0)
                    {
                        sb.AppendLine();
                        sb.AppendLine("--- Bölge Ping & Jitter ---");
                        for (int i = 0; i < _lastRegionRows.Count; i++)
                        {
                            RegionPingRow r = _lastRegionRows[i];
                            sb.AppendLine(string.Format("{0} ({1} -> {2}): Ping={3} ms, Jitter={4} ms, {5}",
                                r.RegionName,
                                r.TargetHost,
                                r.ResolvedIp,
                                r.PingMs.HasValue ? r.PingMs.Value.ToString() : "-",
                                r.JitterMs.HasValue ? r.JitterMs.Value.ToString() : "-",
                                r.StatusText));
                        }
                    }

                    if (_lastStrategyRows != null && _lastStrategyRows.Count > 0)
                    {
                        sb.AppendLine();
                        sb.AppendLine("--- Kademeli En Hafif Bypass Tarama Sonuçları ---");
                        for (int i = 0; i < _lastStrategyRows.Count; i++)
                        {
                            StrategyTestRow s = _lastStrategyRows[i];
                            sb.AppendLine(string.Format("{0}{1} [{2} | {3}]: {4}/{5}, {6} ms — {7}",
                                s.SelectedAsWinner ? "[SEÇİLDİ] " : string.Empty,
                                s.ProfileName,
                                string.IsNullOrEmpty(s.SpeedImpact) ? "-" : s.SpeedImpact,
                                string.IsNullOrEmpty(s.DnsSummary) ? "-" : s.DnsSummary,
                                s.PassedCount,
                                s.TotalCount,
                                s.AvgHandshakeMs,
                                SanitizeText(s.Summary)));
                        }
                    }

                    sb.AppendLine();
                    sb.AppendLine("--- Temizlenmiş Motor Günlüğü ---");
                    sb.AppendLine(SanitizeText(_rtbLog.Text));

                    File.WriteAllText(sfd.FileName, sb.ToString(), new UTF8Encoding(false));
                    QueueLog("[OK] Destek & tanı raporu dışa aktarıldı.");
                    MessageBox.Show("Destek ve tanı raporu başarıyla dışa aktarıldı.", "VeloDPI", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    string msg = SanitizeText(ex.Message);
                    QueueLog("[HATA] Rapor dışa aktarılamadı: " + msg);
                    MessageBox.Show("Rapor dışa aktarılamadı:\n" + msg, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void SetDiagnosticsButtonsEnabled(bool enabled)
        {
            _btnRunDiagnostics.Enabled = enabled;
            _btnRunRegionPing.Enabled = enabled;
            _btnStrategyFinder.Enabled = enabled;
            if (_btnQuickWizard != null)
            {
                _btnQuickWizard.Enabled = enabled;
            }
            _btnExportReport.Enabled = enabled;
            if (!_updateCheckRunning)
            {
                _btnCheckUpdate.Enabled = enabled;
            }
        }

        private void RunUpdateCheckAsync(bool showDialogOnResult)
        {
            if (_updateCheckRunning)
            {
                return;
            }

            _updateCheckRunning = true;
            _btnCheckUpdate.Enabled = false;
            _btnCheckUpdate.Text = "Kontrol Ediliyor...";
            if (_trayUpdateItem != null)
            {
                _trayUpdateItem.Enabled = false;
            }

            QueueLog("[GÜNCELLEME] GitHub üzerinden en son sürüm kontrol ediliyor...");

            Task.Run(delegate
            {
                UpdateCheckResult res = null;
                string err = null;
                try
                {
                    res = NetworkTools.CheckGitHubUpdate();
                }
                catch (Exception ex)
                {
                    err = ex.Message;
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

                        _updateCheckRunning = false;
                        _btnCheckUpdate.Enabled = !_diagRunning && !_strategyRunning;
                        _btnCheckUpdate.Text = "🔄 Güncelleme Kontrol";
                        if (_trayUpdateItem != null)
                        {
                            _trayUpdateItem.Enabled = true;
                        }

                        if (!string.IsNullOrEmpty(err) || res == null)
                        {
                            string msg = SanitizeText(string.IsNullOrEmpty(err) ? "Güncelleme bilgisi alınamadı." : err);
                            _lblDiagnosticsSummary.Text = "Güncelleme kontrolü başarısız: " + msg;
                            _lblDiagnosticsSummary.ForeColor = ThemeAmber;
                            QueueLog("[UYARI] Güncelleme kontrolü başarısız: " + msg);
                            if (showDialogOnResult)
                            {
                                MessageBox.Show("Güncelleme kontrolü başarısız:\n" + msg, "VeloDPI", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            }
                            return;
                        }

                        if (!string.IsNullOrEmpty(res.ErrorMessage))
                        {
                            _lblDiagnosticsSummary.Text = "Güncelleme kontrolü başarısız: " + res.ErrorMessage;
                            _lblDiagnosticsSummary.ForeColor = ThemeAmber;
                            QueueLog("[UYARI] Güncelleme kontrolü: " + res.ErrorMessage);
                            if (showDialogOnResult)
                            {
                                MessageBox.Show("Güncelleme kontrolü yapılamadı:\n" + res.ErrorMessage, "VeloDPI", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            }
                            return;
                        }

                        if (res.HasUpdate)
                        {
                            string updateText = string.Format(
                                "Yeni sürüm mevcut: v{0} (Mevcut: v{1})",
                                res.LatestVersion,
                                res.CurrentVersion);
                            _lblDiagnosticsSummary.Text = updateText;
                            _lblDiagnosticsSummary.ForeColor = ThemeEmerald;
                            QueueLog("[OK] " + updateText);

                            if (showDialogOnResult)
                            {
                                DialogResult dr = MessageBox.Show(
                                    string.Format(
                                        "VeloDPI için yeni bir sürüm yayınlandı!\n\nMevcut Sürüm: v{0}\nYeni Sürüm: v{1}\n\nİndirme sayfasını tarayıcıda açmak ister misiniz?",
                                        res.CurrentVersion,
                                        res.LatestVersion),
                                    "Güncelleme Mevcut",
                                    MessageBoxButtons.YesNo,
                                    MessageBoxIcon.Information);

                                if (dr == DialogResult.Yes)
                                {
                                    string targetUrl = !string.IsNullOrEmpty(res.ReleaseUrl) ? res.ReleaseUrl : res.DownloadUrl;
                                    if (!string.IsNullOrEmpty(targetUrl) && targetUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                                    {
                                        try
                                        {
                                            Process.Start(new ProcessStartInfo(targetUrl) { UseShellExecute = true });
                                        }
                                        catch
                                        {
                                        }
                                    }
                                }
                            }
                        }
                        else
                        {
                            string upToDateText = string.Format("Sürümünüz güncel (v{0}).", res.CurrentVersion);
                            _lblDiagnosticsSummary.Text = upToDateText;
                            _lblDiagnosticsSummary.ForeColor = ThemeEmerald;
                            QueueLog("[OK] " + upToDateText);

                            if (showDialogOnResult)
                            {
                                MessageBox.Show(upToDateText, "Güncelleme Kontrolü", MessageBoxButtons.OK, MessageBoxIcon.Information);
                            }
                        }
                    }));
                }
                catch
                {
                }
            });
        }

        private void RefreshLatencyTweaksButton()
        {
            if (_btnLatencyTweaks == null)
            {
                return;
            }

            try
            {
                LatencyTweaksStatus st = NetworkTools.GetWindowsLatencyTweaksStatus();
                if (st != null && st.IsApplied)
                {
                    _btnLatencyTweaks.Text = "⚡ Windows Ağ İnce Ayarı: Aktif (Geri Al)";
                    _btnLatencyTweaks.BackColor = ThemeEmeraldDark;
                }
                else
                {
                    _btnLatencyTweaks.Text = "⚡ Windows Ağ İnce Ayarı: Uygula";
                    _btnLatencyTweaks.BackColor = ThemeBlueDark;
                }
            }
            catch
            {
                _btnLatencyTweaks.Text = "⚡ Windows Ağ İnce Ayarı";
                _btnLatencyTweaks.BackColor = ThemeBlueDark;
            }
        }

        private void ToggleWindowsLatencyTweaks()
        {
            LatencyTweaksStatus st = NetworkTools.GetWindowsLatencyTweaksStatus();
            bool wantEnable = st == null || !st.IsApplied;

            string confirmMsg = wantEnable
                ? "Windows TCP ağ gecikmesi ince ayarı (NetworkThrottlingIndex = -1, etkin NIC'lerde TcpAckFrequency = 1 ve TCPNoDelay = 1) yedeklenerek uygulanacaktır.\n\nNot: TCP web/Roblox CDN/Discord API hızlandırır, oyun içi UDP trafiğine dokunmaz. İstediğiniz zaman tek tıkla geri alabilirsiniz.\n\nDevam edilsin mi?"
                : "Windows ağ ayarları kaydedilmiş yedekten orijinal haline geri yüklenecektir.\n\nDevam edilsin mi?";

            if (MessageBox.Show(confirmMsg, "Windows Ağ İnce Ayarı", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            {
                return;
            }

            string msg;
            bool ok = NetworkTools.ApplyWindowsLatencyTweaks(wantEnable, out msg);
            RefreshLatencyTweaksButton();

            string safeMsg = SanitizeText(string.IsNullOrEmpty(msg) ? (ok ? "İşlem tamamlandı." : "İşlem başarısız.") : msg);
            QueueLog((ok ? "[OK] " : "[HATA] ") + safeMsg);
            MessageBox.Show(safeMsg, "Windows Ağ İnce Ayarı", MessageBoxButtons.OK, ok ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
        }

        private void ShowDefenderGuideDialog()
        {
            using (Form dlg = new Form())
            {
                dlg.Text = "Windows Güvenliği (Defender) İstisna Rehberi";
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.ClientSize = new Size(Dpi(500), Dpi(230));
                dlg.BackColor = ThemeSurface;
                dlg.ForeColor = ThemeText;
                dlg.Font = new Font("Segoe UI", 9.0F, FontStyle.Regular);
                dlg.HandleCreated += delegate(object sender, EventArgs e)
                {
                    ApplyDarkTitleBar(dlg.Handle);
                };

                Label lblGuide = new Label();
                lblGuide.Text = NetworkTools.GetWindowsDefenderGuideText();
                lblGuide.ForeColor = ThemeText;
                lblGuide.Location = new Point(Dpi(16), Dpi(16));
                lblGuide.Size = new Size(Dpi(468), Dpi(142));
                lblGuide.BackColor = Color.Transparent;

                Button btnClose = CreateActionButton("Kapat", ThemeHover, 96, 32);
                btnClose.Location = new Point(Dpi(484) - btnClose.Width, Dpi(176));
                btnClose.DialogResult = DialogResult.Cancel;

                Button btnOpenSec = CreateActionButton("🛡️ Windows Güvenliği'ni Aç", ThemeBlue, 200, 32);
                btnOpenSec.Location = new Point(btnClose.Left - Dpi(10) - btnOpenSec.Width, Dpi(176));
                btnOpenSec.Click += delegate(object sender, EventArgs e)
                {
                    string err;
                    if (!NetworkTools.OpenWindowsDefenderSettings(out err))
                    {
                        MessageBox.Show("Windows Güvenliği açılamadı:\n" + SanitizeText(err), "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                };

                dlg.CancelButton = btnClose;
                dlg.Controls.Add(lblGuide);
                dlg.Controls.Add(btnOpenSec);
                dlg.Controls.Add(btnClose);
                dlg.ShowDialog(this);
            }
        }

        private void ExportProfileToFile()
        {
            using (SaveFileDialog sfd = new SaveFileDialog())
            {
                sfd.Title = "Profil ve Alan Adı Listesini Dışa Aktar";
                sfd.Filter = "VeloDPI Profil (*.json)|*.json|Tüm Dosyalar (*.*)|*.*";
                sfd.FileName = "VeloDPI-Profil.json";

                if (sfd.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }

                try
                {
                    List<string> domains = ParseDomainLinesFromEditor();
                    string json = BuildSettingsJsonText(domains);
                    File.WriteAllText(sfd.FileName, json, new UTF8Encoding(false));
                    QueueLog(string.Format("[OK] Profil dışa aktarıldı ({0} alan adı).", domains.Count));
                    MessageBox.Show("Profil ve alan adı listesi başarıyla dışa aktarıldı.", "VeloDPI", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    string msg = SanitizeText(ex.Message);
                    QueueLog("[HATA] Profil dışa aktarılamadı: " + msg);
                    MessageBox.Show("Profil dışa aktarılamadı:\n" + msg, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void ImportProfileFromFile()
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Title = "Profil Dosyası İçe Aktar";
                ofd.Filter = "VeloDPI Profil (*.json)|*.json|Tüm Dosyalar (*.*)|*.*";

                if (ofd.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }

                try
                {
                    string json = File.ReadAllText(ofd.FileName, Encoding.UTF8);
                    _isInitializing = true;
                    ApplyJsonSettings(json);

                    List<string> importedDomains;
                    if (TryParseJsonStringArray(json, "Domains", out importedDomains) && importedDomains.Count > 0)
                    {
                        _txtDomainList.Text = string.Join(Environment.NewLine, importedDomains.ToArray()) + Environment.NewLine;
                        UpdateDomainCountLabel();
                    }
                    _isInitializing = false;

                    SavePreferences();
                    RebuildTrayDnsSubmenu();
                    SyncTraySelectionMenus();
                    UpdateSniSubtitleLabel();

                    _gameAbsentTicks = 0;
                    if (_chkGameMode.Checked)
                    {
                        _gameDetectTimer.Start();
                    }
                    else
                    {
                        _startedByGameMode = false;
                        _gameDetectTimer.Stop();
                    }

                    QueueLog("[OK] Profil ayarları içe aktarıldı.");
                    if (_engine.IsRunning)
                    {
                        _engine.Stop();
                        StartEngineInternal(false);
                    }
                    else
                    {
                        TriggerBackgroundCdnPing();
                    }

                    MessageBox.Show("Profil başarıyla içe aktarıldı. Alan adı listeniz değiştiyse diske yazmak için 'Listeyi Kaydet'e tıklayın.", "VeloDPI", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    _isInitializing = false;
                    string msg = SanitizeText(ex.Message);
                    QueueLog("[HATA] Profil içe aktarılamadı: " + msg);
                    MessageBox.Show("Profil içe aktarılamadı:\n" + msg, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void ApplyDomainPreset(int presetKind)
        {
            string presetName;
            string content;

            if (presetKind == 1)
            {
                presetName = "Sadece Roblox";
                content = string.Join(Environment.NewLine, DefaultRobloxDomains) + Environment.NewLine;
            }
            else if (presetKind == 3)
            {
                presetName = "Sadece Discord";
                content = string.Join(Environment.NewLine, DefaultDiscordDomains) + Environment.NewLine;
            }
            else if (presetKind == 2)
            {
                presetName = "Türkiye Genel";
                if (File.Exists(_turkeyBlacklistPath))
                {
                    try
                    {
                        content = File.ReadAllText(_turkeyBlacklistPath, Encoding.UTF8);
                    }
                    catch
                    {
                        content = BuildCombinedDomainsText(true);
                    }
                }
                else
                {
                    content = BuildCombinedDomainsText(true);
                }
            }
            else
            {
                presetName = "Roblox+Discord";
                content = BuildCombinedDomainsText(false);
            }

            _txtDomainList.Text = content;
            UpdateDomainCountLabel();
            QueueLog(string.Format("[BİLGİ] \"{0}\" hazır paketi editöre yüklendi. Uygulamak için 'Listeyi Kaydet' butonuna tıklayın.", presetName));
        }

        private static string BuildCombinedDomainsText(bool includeTurkeyExtras)
        {
            List<string> list = new List<string>(DefaultRobloxDomains.Length + DefaultDiscordDomains.Length + DefaultTurkeyExtraDomains.Length);
            list.AddRange(DefaultRobloxDomains);
            list.AddRange(DefaultDiscordDomains);
            if (includeTurkeyExtras)
            {
                list.AddRange(DefaultTurkeyExtraDomains);
            }
            return string.Join(Environment.NewLine, list.ToArray()) + Environment.NewLine;
        }

        private List<string> ParseDomainLinesFromEditor()
        {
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
            return cleanLines;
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
                MessageBox.Show("Alan adı listesi okunamadı:\n" + SanitizeText(ex.Message), "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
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

                List<string> cleanLines = ParseDomainLinesFromEditor();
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
                        "VeloDPI",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                QueueLog("[HATA] Alan adı listesi kaydedilemedi: " + ex.Message);
                MessageBox.Show("Liste kaydedilemedi:\n" + SanitizeText(ex.Message), "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void PerformQuickAddDomain()
        {
            if (_txtQuickAddDomain == null || _txtDomainList == null)
            {
                return;
            }

            string raw = _txtQuickAddDomain.Text;
            string cleanDomain = NetworkTools.ExtractCleanDomainFromInput(raw);
            if (string.IsNullOrEmpty(cleanDomain))
            {
                QueueLog("[LİSTE] Geçersiz URL veya alan adı girildi; ekleme yapılmadı.");
                _txtQuickAddDomain.Focus();
                _txtQuickAddDomain.SelectAll();
                return;
            }

            List<string> existing = ParseDomainLinesFromEditor();
            for (int i = 0; i < existing.Count; i++)
            {
                string line = existing[i];
                if (!line.StartsWith("#") && string.Equals(line, cleanDomain, StringComparison.OrdinalIgnoreCase))
                {
                    QueueLog(string.Format("[LİSTE] Alan adı zaten listede mevcut: {0}", cleanDomain));
                    _txtQuickAddDomain.Text = string.Empty;
                    SelectDomainMatchInEditor(cleanDomain, true);
                    return;
                }
            }

            string curText = _txtDomainList.Text ?? string.Empty;
            if (curText.Length == 0)
            {
                _txtDomainList.Text = cleanDomain + Environment.NewLine;
            }
            else if (curText.EndsWith("\n"))
            {
                _txtDomainList.AppendText(cleanDomain + Environment.NewLine);
            }
            else
            {
                _txtDomainList.AppendText(Environment.NewLine + cleanDomain + Environment.NewLine);
            }

            _txtQuickAddDomain.Text = string.Empty;
            UpdateDomainCountLabel();
            UpdateDomainSearchMatches(false);
            QueueLog(string.Format("[LİSTE] Alan adı editöre eklendi: {0} (Kalıcı yapmak için 'Listeyi Kaydet'e basın.)", cleanDomain));
        }

        private void UpdateDomainSearchMatches(bool scrollToFirst)
        {
            if (_txtSearchDomain == null || _lblSearchMatch == null || _txtDomainList == null)
            {
                return;
            }

            string query = (_txtSearchDomain.Text ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(query))
            {
                _lblSearchMatch.Text = "0 satır";
                _lblSearchMatch.ForeColor = ThemeMuted;
                return;
            }

            int matchCount = SelectDomainMatchInEditor(query, scrollToFirst);
            _lblSearchMatch.Text = string.Format("{0} satır", matchCount);
            _lblSearchMatch.ForeColor = matchCount > 0 ? ThemeEmerald : ThemeAmber;
        }

        private int SelectDomainMatchInEditor(string query, bool scrollToFirst)
        {
            if (_txtDomainList == null || string.IsNullOrEmpty(query))
            {
                return 0;
            }

            string text = _txtDomainList.Text ?? string.Empty;
            int matchCount = 0;
            int firstMatchStart = -1;
            int firstMatchLen = 0;

            int idx = 0;
            while (idx <= text.Length)
            {
                int nl = text.IndexOf('\n', idx);
                int rawEnd = (nl >= 0) ? nl : text.Length;
                int lineLen = rawEnd - idx;
                if (lineLen > 0 && text[idx + lineLen - 1] == '\r')
                {
                    lineLen--;
                }

                if (lineLen > 0)
                {
                    string line = text.Substring(idx, lineLen);
                    string trimmed = line.Trim();
                    if (trimmed.Length > 0 && trimmed.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        matchCount++;
                        if (firstMatchStart < 0)
                        {
                            int hitInLine = line.IndexOf(query, StringComparison.OrdinalIgnoreCase);
                            firstMatchStart = idx + (hitInLine >= 0 ? hitInLine : 0);
                            firstMatchLen = query.Length;
                        }
                    }
                }

                if (nl < 0)
                {
                    break;
                }
                idx = nl + 1;
            }

            if (scrollToFirst && firstMatchStart >= 0 && firstMatchLen > 0 && firstMatchStart + firstMatchLen <= _txtDomainList.TextLength)
            {
                _txtDomainList.SelectionStart = firstMatchStart;
                _txtDomainList.SelectionLength = firstMatchLen;
                _txtDomainList.ScrollToCaret();
            }

            return matchCount;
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
            _lblDomainCount.Text = string.Format("Filtreli Mod Alan Adı Listesi ({0}) — {1} alan adı", RelativeBlacklistDisplay, count);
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

                string errMsg = SanitizeText(string.IsNullOrEmpty(error) ? "Görev Zamanlayıcı güncellenemedi." : error);
                QueueLog("[HATA] Otomatik başlatma ayarı değiştirilemedi: " + errMsg);
                MessageBox.Show(
                    "Otomatik başlatma ayarı uygulanamadı:\n\n" + errMsg,
                    "VeloDPI — Hata",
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
                        object customDnsObj = key.GetValue("CustomDns");
                        if (customDnsObj is string)
                        {
                            TryRestoreCustomDnsOption((string)customDnsObj);
                        }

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

                        object ipv6Val = key.GetValue("BlockIpv6Dns");
                        if (ipv6Val is int)
                        {
                            _chkBlockIpv6Dns.Checked = ((int)ipv6Val) != 0;
                        }

                        object rtcVal = key.GetValue("EnableDiscordRtcFix");
                        if (rtcVal is int)
                        {
                            _chkDiscordRtcFix.Checked = ((int)rtcVal) != 0;
                        }

                        object quicVal = key.GetValue("BlockQuicInitial");
                        if (quicVal is int)
                        {
                            _chkBlockQuic.Checked = ((int)quicVal) != 0;
                        }

                        object randSniVal = key.GetValue("RandomizeSniSplit");
                        if (randSniVal is int)
                        {
                            _chkRandomizeSni.Checked = ((int)randSniVal) != 0;
                        }

                        object autoHealVal = key.GetValue("AutoHealNetwork");
                        if (autoHealVal is int)
                        {
                            _chkAutoHeal.Checked = ((int)autoHealVal) != 0;
                        }

                        object gameVal = key.GetValue("GameModeAutoStart");
                        if (gameVal is int)
                        {
                            _chkGameMode.Checked = ((int)gameVal) != 0;
                        }

                        object gameAutoStopVal = key.GetValue("GameModeAutoStop");
                        if (gameAutoStopVal is int)
                        {
                            _chkGameModeAutoStop.Checked = ((int)gameAutoStopVal) != 0;
                        }

                        object stopFirstVal = key.GetValue("StopOnFirstPass");
                        if (stopFirstVal is int)
                        {
                            _chkStopOnFirstPass.Checked = ((int)stopFirstVal) != 0;
                        }
                    }
                }
            }
            catch
            {
                // Ignore registry preference read errors
            }

            // Portable settings.json overrides/falls back cleanly
            LoadSettingsJson();
        }

        private void TryRestoreCustomDnsOption(string rawSpec)
        {
            if (string.IsNullOrEmpty(rawSpec))
            {
                return;
            }

            IPAddress addr;
            int port;
            if (NetworkTools.ParseDnsEndpoint(rawSpec, out addr, out port))
            {
                string canonical = port == 53 ? addr.ToString() : string.Format("{0}:{1}", addr, port);
                _customDnsSpec = canonical;
                UpsertCustomDnsOption(addr.ToString(), (ushort)port, canonical);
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
                        key.SetValue("CustomDns", _customDnsSpec != null ? _customDnsSpec : string.Empty, RegistryValueKind.String);
                        key.SetValue("MinimizeToTray", _chkMinimizeToTray.Checked ? 1 : 0, RegistryValueKind.DWord);
                        key.SetValue("BlockIpv6Dns", _chkBlockIpv6Dns.Checked ? 1 : 0, RegistryValueKind.DWord);
                        key.SetValue("EnableDiscordRtcFix", _chkDiscordRtcFix.Checked ? 1 : 0, RegistryValueKind.DWord);
                        key.SetValue("BlockQuicInitial", _chkBlockQuic.Checked ? 1 : 0, RegistryValueKind.DWord);
                        key.SetValue("RandomizeSniSplit", _chkRandomizeSni.Checked ? 1 : 0, RegistryValueKind.DWord);
                        key.SetValue("AutoHealNetwork", _chkAutoHeal.Checked ? 1 : 0, RegistryValueKind.DWord);
                        key.SetValue("GameModeAutoStart", _chkGameMode.Checked ? 1 : 0, RegistryValueKind.DWord);
                        key.SetValue("GameModeAutoStop", _chkGameModeAutoStop.Checked ? 1 : 0, RegistryValueKind.DWord);
                        key.SetValue("StopOnFirstPass", _chkStopOnFirstPass.Checked ? 1 : 0, RegistryValueKind.DWord);
                    }
                }
            }
            catch
            {
                // Non-critical
            }

            SaveSettingsJson();
        }

        private void LoadSettingsJson()
        {
            try
            {
                if (!File.Exists(_settingsJsonPath))
                {
                    return;
                }

                string json = File.ReadAllText(_settingsJsonPath, Encoding.UTF8);
                if (string.IsNullOrEmpty(json))
                {
                    return;
                }

                ApplyJsonSettings(json);
            }
            catch
            {
                // Non-critical portable settings fallback
            }
        }

        private void ApplyJsonSettings(string json)
        {
            string customDns;
            if (TryParseJsonString(json, "CustomDns", out customDns))
            {
                TryRestoreCustomDnsOption(customDns);
            }

            int intVal;
            if (TryParseJsonInt(json, "ProfileIndex", out intVal) && intVal >= 0 && intVal < _cboProfile.Items.Count)
            {
                _cboProfile.SelectedIndex = intVal;
            }
            if (TryParseJsonInt(json, "DnsIndex", out intVal) && intVal >= 0 && intVal < _cboDns.Items.Count)
            {
                _cboDns.SelectedIndex = intVal;
            }

            bool boolVal;
            if (TryParseJsonBool(json, "MinimizeToTray", out boolVal))
            {
                _chkMinimizeToTray.Checked = boolVal;
            }
            if (TryParseJsonBool(json, "BlockIpv6Dns", out boolVal))
            {
                _chkBlockIpv6Dns.Checked = boolVal;
            }
            if (TryParseJsonBool(json, "EnableDiscordRtcFix", out boolVal))
            {
                _chkDiscordRtcFix.Checked = boolVal;
            }
            if (TryParseJsonBool(json, "BlockQuicInitial", out boolVal))
            {
                _chkBlockQuic.Checked = boolVal;
            }
            if (TryParseJsonBool(json, "RandomizeSniSplit", out boolVal))
            {
                _chkRandomizeSni.Checked = boolVal;
            }
            if (TryParseJsonBool(json, "AutoHealNetwork", out boolVal))
            {
                _chkAutoHeal.Checked = boolVal;
            }
            if (TryParseJsonBool(json, "GameModeAutoStart", out boolVal))
            {
                _chkGameMode.Checked = boolVal;
            }
            if (TryParseJsonBool(json, "GameModeAutoStop", out boolVal))
            {
                _chkGameModeAutoStop.Checked = boolVal;
            }
            if (TryParseJsonBool(json, "StopOnFirstPass", out boolVal))
            {
                _chkStopOnFirstPass.Checked = boolVal;
            }
        }

        private void SaveSettingsJson()
        {
            try
            {
                string json = BuildSettingsJsonText(null);
                File.WriteAllText(_settingsJsonPath, json, new UTF8Encoding(false));
            }
            catch
            {
                // Ignore if directory is read-only
            }
        }

        private string BuildSettingsJsonText(List<string> optionalDomains)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("{");
            sb.AppendLine(string.Format("  \"ProfileIndex\": {0},", _cboProfile.SelectedIndex));
            sb.AppendLine(string.Format("  \"DnsIndex\": {0},", _cboDns.SelectedIndex));
            sb.AppendLine(string.Format("  \"CustomDns\": \"{0}\",", EscapeJsonString(_customDnsSpec != null ? _customDnsSpec : string.Empty)));
            sb.AppendLine(string.Format("  \"MinimizeToTray\": {0},", _chkMinimizeToTray.Checked ? "true" : "false"));
            sb.AppendLine(string.Format("  \"BlockIpv6Dns\": {0},", _chkBlockIpv6Dns.Checked ? "true" : "false"));
            sb.AppendLine(string.Format("  \"EnableDiscordRtcFix\": {0},", _chkDiscordRtcFix.Checked ? "true" : "false"));
            sb.AppendLine(string.Format("  \"BlockQuicInitial\": {0},", _chkBlockQuic.Checked ? "true" : "false"));
            sb.AppendLine(string.Format("  \"RandomizeSniSplit\": {0},", _chkRandomizeSni.Checked ? "true" : "false"));
            sb.AppendLine(string.Format("  \"AutoHealNetwork\": {0},", _chkAutoHeal.Checked ? "true" : "false"));
            sb.AppendLine(string.Format("  \"GameModeAutoStart\": {0},", _chkGameMode.Checked ? "true" : "false"));
            sb.AppendLine(string.Format("  \"GameModeAutoStop\": {0},", _chkGameModeAutoStop.Checked ? "true" : "false"));
            if (optionalDomains != null)
            {
                sb.AppendLine(string.Format("  \"StopOnFirstPass\": {0},", _chkStopOnFirstPass.Checked ? "true" : "false"));
                sb.AppendLine("  \"Domains\": [");
                for (int i = 0; i < optionalDomains.Count; i++)
                {
                    string comma = (i + 1 < optionalDomains.Count) ? "," : string.Empty;
                    sb.AppendLine(string.Format("    \"{0}\"{1}", EscapeJsonString(optionalDomains[i]), comma));
                }
                sb.AppendLine("  ]");
            }
            else
            {
                sb.AppendLine(string.Format("  \"StopOnFirstPass\": {0}", _chkStopOnFirstPass.Checked ? "true" : "false"));
            }
            sb.AppendLine("}");
            return sb.ToString();
        }

        private static string EscapeJsonString(string s)
        {
            if (string.IsNullOrEmpty(s))
            {
                return string.Empty;
            }
            return s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\r", "\\r").Replace("\n", "\\n");
        }

        private static bool TryParseJsonInt(string json, string key, out int value)
        {
            value = 0;
            Match m = Regex.Match(
                json,
                "\"" + Regex.Escape(key) + "\"\\s*:\\s*(-?\\d+)",
                RegexOptions.IgnoreCase);
            if (!m.Success)
            {
                return false;
            }
            return int.TryParse(m.Groups[1].Value, out value);
        }

        private static bool TryParseJsonBool(string json, string key, out bool value)
        {
            value = false;
            Match m = Regex.Match(
                json,
                "\"" + Regex.Escape(key) + "\"\\s*:\\s*(true|false)",
                RegexOptions.IgnoreCase);
            if (!m.Success)
            {
                return false;
            }
            value = string.Equals(m.Groups[1].Value, "true", StringComparison.OrdinalIgnoreCase);
            return true;
        }

        private static bool TryParseJsonString(string json, string key, out string value)
        {
            value = string.Empty;
            Match m = Regex.Match(
                json,
                "\"" + Regex.Escape(key) + "\"\\s*:\\s*\"((?:\\\\.|[^\"\\\\])*)\"",
                RegexOptions.IgnoreCase);
            if (!m.Success)
            {
                return false;
            }
            value = m.Groups[1].Value.Replace("\\\"", "\"").Replace("\\\\", "\\");
            return true;
        }

        private static bool TryParseJsonStringArray(string json, string key, out List<string> items)
        {
            items = new List<string>();
            Match m = Regex.Match(
                json,
                "\"" + Regex.Escape(key) + "\"\\s*:\\s*\\[(.*?)\\]",
                RegexOptions.IgnoreCase | RegexOptions.Singleline);
            if (!m.Success)
            {
                return false;
            }

            MatchCollection elemMatches = Regex.Matches(m.Groups[1].Value, "\"((?:\\\\.|[^\"\\\\])*)\"");
            for (int i = 0; i < elemMatches.Count; i++)
            {
                string item = elemMatches[i].Groups[1].Value.Replace("\\\"", "\"").Replace("\\\\", "\\").Trim();
                if (!string.IsNullOrEmpty(item))
                {
                    items.Add(item);
                }
            }
            return true;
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
                if (_gameDetectTimer != null)
                {
                    _gameDetectTimer.Dispose();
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
            public readonly bool UseDohProxy;
            public readonly string DohEndpointUrl;
            public readonly bool IsCustomSlot;

            public DnsOption(string displayName, string ip, ushort port, bool useDohProxy, string dohEndpointUrl, bool isCustomSlot)
            {
                DisplayName = displayName;
                Ip = ip;
                Port = port;
                UseDohProxy = useDohProxy;
                DohEndpointUrl = dohEndpointUrl;
                IsCustomSlot = isCustomSlot;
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

        private sealed class MiniSparklineControl : Control
        {
            private const int Capacity = 40;
            private readonly float[] _samples = new float[Capacity];
            private readonly PointF[] _linePoints = new PointF[Capacity];
            private readonly GraphicsPath _linePath = new GraphicsPath();
            private readonly GraphicsPath _fillPath = new GraphicsPath();
            private int _head;
            private int _count;
            private Color _lineColor = ThemeBlue;
            private Pen _baselinePen;
            private Pen _linePen;
            private SolidBrush _fillBrush;
            private SolidBrush _dotBrush;

            public MiniSparklineControl()
            {
                this.DoubleBuffered = true;
                this.SetStyle(
                    ControlStyles.OptimizedDoubleBuffer |
                    ControlStyles.AllPaintingInWmPaint |
                    ControlStyles.UserPaint |
                    ControlStyles.ResizeRedraw |
                    ControlStyles.SupportsTransparentBackColor,
                    true);
                this.BackColor = Color.Transparent;
                RebuildGdiResources();
            }

            public Color LineColor
            {
                get { return _lineColor; }
                set
                {
                    if (_lineColor != value)
                    {
                        _lineColor = value;
                        RebuildGdiResources();
                        this.Invalidate();
                    }
                }
            }

            public void Push(float value)
            {
                if (float.IsNaN(value) || float.IsInfinity(value) || value < 0.0f)
                {
                    value = 0.0f;
                }
                _samples[_head] = value;
                _head = (_head + 1) % Capacity;
                if (_count < Capacity)
                {
                    _count++;
                }
                this.Invalidate();
            }

            public void Reset()
            {
                _head = 0;
                _count = 0;
                this.Invalidate();
            }

            private void RebuildGdiResources()
            {
                DisposeGdiResources();
                _baselinePen = new Pen(Color.FromArgb(48, 148, 163, 184), 1.0f);
                _linePen = new Pen(_lineColor, 1.5f);
                _linePen.LineJoin = LineJoin.Round;
                _linePen.StartCap = LineCap.Round;
                _linePen.EndCap = LineCap.Round;
                _fillBrush = new SolidBrush(Color.FromArgb(42, _lineColor.R, _lineColor.G, _lineColor.B));
                _dotBrush = new SolidBrush(_lineColor);
            }

            private void DisposeGdiResources()
            {
                if (_baselinePen != null) { _baselinePen.Dispose(); _baselinePen = null; }
                if (_linePen != null) { _linePen.Dispose(); _linePen = null; }
                if (_fillBrush != null) { _fillBrush.Dispose(); _fillBrush = null; }
                if (_dotBrush != null) { _dotBrush.Dispose(); _dotBrush = null; }
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                int w = this.ClientSize.Width;
                int h = this.ClientSize.Height;
                if (w < 4 || h < 4)
                {
                    return;
                }

                float bottomY = h - 2.0f;
                float topY = 2.0f;
                float drawH = bottomY - topY;

                if (_baselinePen != null)
                {
                    e.Graphics.DrawLine(_baselinePen, 0.0f, bottomY, w - 1.0f, bottomY);
                }

                if (_count <= 0)
                {
                    return;
                }

                int startIdx = (_count < Capacity) ? 0 : _head;
                float minVal = float.MaxValue;
                float maxVal = float.MinValue;
                for (int i = 0; i < _count; i++)
                {
                    float v = _samples[(startIdx + i) % Capacity];
                    if (v < minVal) minVal = v;
                    if (v > maxVal) maxVal = v;
                }

                float range = maxVal - minVal;
                float lo = minVal - (range > 1.0f ? range * 0.20f : 1.0f);
                if (lo < 0.0f) lo = 0.0f;
                float hi = maxVal + (range > 1.0f ? range * 0.15f : 2.0f);
                if (hi <= lo + 1.0f) hi = lo + 4.0f;
                float span = hi - lo;

                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

                if (_count == 1)
                {
                    float norm = (_samples[startIdx] - lo) / span;
                    if (norm < 0.0f) norm = 0.0f;
                    if (norm > 1.0f) norm = 1.0f;
                    float y = bottomY - (norm * drawH);
                    if (_linePen != null)
                    {
                        e.Graphics.DrawLine(_linePen, 0.0f, y, w - 1.0f, y);
                    }
                    if (_dotBrush != null)
                    {
                        e.Graphics.FillEllipse(_dotBrush, w - 5.0f, y - 2.0f, 4.0f, 4.0f);
                    }
                    return;
                }

                float stepX = (w - 3.0f) / (_count - 1);
                _linePath.Reset();
                _fillPath.Reset();

                for (int i = 0; i < _count; i++)
                {
                    float v = _samples[(startIdx + i) % Capacity];
                    float norm = (v - lo) / span;
                    if (norm < 0.0f) norm = 0.0f;
                    if (norm > 1.0f) norm = 1.0f;
                    float x = 1.0f + (i * stepX);
                    float y = bottomY - (norm * drawH);
                    _linePoints[i] = new PointF(x, y);
                }

                for (int i = 0; i < _count - 1; i++)
                {
                    _linePath.AddLine(_linePoints[i], _linePoints[i + 1]);
                }

                _fillPath.AddLine(_linePoints[0].X, bottomY, _linePoints[0].X, _linePoints[0].Y);
                for (int i = 0; i < _count - 1; i++)
                {
                    _fillPath.AddLine(_linePoints[i], _linePoints[i + 1]);
                }
                _fillPath.AddLine(_linePoints[_count - 1].X, _linePoints[_count - 1].Y, _linePoints[_count - 1].X, bottomY);
                _fillPath.CloseFigure();

                if (_fillBrush != null)
                {
                    e.Graphics.FillPath(_fillBrush, _fillPath);
                }
                if (_linePen != null)
                {
                    e.Graphics.DrawPath(_linePen, _linePath);
                }
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing)
                {
                    DisposeGdiResources();
                    _linePath.Dispose();
                    _fillPath.Dispose();
                }
                base.Dispose(disposing);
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
                if (e.Item is ToolStripMenuItem && !e.Item.Enabled)
                {
                    e.TextColor = ThemeMuted;
                }
                else if (e.Item is ToolStripMenuItem && (e.Item.ForeColor == ThemeRed || e.Item.ForeColor == ThemeAmber))
                {
                    e.TextColor = e.Item.ForeColor;
                }
                else
                {
                    e.TextColor = ThemeText;
                }
                base.OnRenderItemText(e);
            }

            protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
            {
                Rectangle box = new Rectangle(e.ImageRectangle.X + 2, e.ImageRectangle.Y + 2, e.ImageRectangle.Width - 4, e.ImageRectangle.Height - 4);
                using (SolidBrush bg = new SolidBrush(ThemeEmeraldBg))
                using (Pen border = new Pen(ThemeEmerald, 1))
                {
                    e.Graphics.FillRectangle(bg, box);
                    e.Graphics.DrawRectangle(border, box);
                }

                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (Pen checkPen = new Pen(ThemeEmerald, 2.0F))
                {
                    Point p1 = new Point(box.Left + 3, box.Top + (box.Height / 2));
                    Point p2 = new Point(box.Left + (box.Width / 2) - 1, box.Bottom - 4);
                    Point p3 = new Point(box.Right - 3, box.Top + 4);
                    e.Graphics.DrawLines(checkPen, new Point[] { p1, p2, p3 });
                }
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

            public override Color ImageMarginGradientBegin
            {
                get { return ThemeSurface; }
            }

            public override Color ImageMarginGradientMiddle
            {
                get { return ThemeSurface; }
            }

            public override Color ImageMarginGradientEnd
            {
                get { return ThemeSurface; }
            }

            public override Color CheckBackground
            {
                get { return ThemeSurface; }
            }

            public override Color CheckSelectedBackground
            {
                get { return Color.FromArgb(51, 65, 85); }
            }

            public override Color CheckPressedBackground
            {
                get { return Color.FromArgb(51, 65, 85); }
            }
        }
    }
}
