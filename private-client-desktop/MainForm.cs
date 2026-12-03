using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Text.Json;

namespace PrivateClientOverlay;

public sealed class MainForm : Form
{
    private const int HotkeyId = 0x5052;
    private const int WmHotkey = 0x0312;
    private const uint ModNoRepeat = 0x4000;
    private const uint VkF8 = 0x77;

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    [DllImport("user32.dll")]
    private static extern bool ReleaseCapture();

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

    private const int WmNcLButtonDown = 0x00A1;
    private static readonly IntPtr HtCaption = new(2);

    private readonly string settingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "PrivateClientCompanion",
        "settings.json");

    private UserSettings settings = new();
    private readonly Panel content = new();
    private readonly Dictionary<string, Panel> pages = new();
    private readonly Dictionary<string, Button> navButtons = new();
    private readonly NotifyIcon trayIcon = new();
    private readonly System.Windows.Forms.Timer clockTimer = new();
    private readonly System.Windows.Forms.Timer countdownTimer = new();
    private readonly StudioBridgeServer bridgeServer = new();
    private BridgeForm? bridgeWindow;
    private readonly StudioBridgeServer bridgeServer = new();
    private BridgeForm? bridgeWindow;

    private Label timerDisplay = new();
    private Label timerHint = new();
    private NumericUpDown timerMinutes = new();
    private int remainingSeconds;
    private bool timerRunning;
    private bool allowExit;
    private bool hotkeyRegistered;

    private TrackBar fovTrack = new();
    private Label fovValue = new();
    private TrackBar opacityTrack = new();
    private Label opacityValue = new();
    private ComboBox themeCombo = new();
    private CheckBox topmostCheck = new();
    private TextBox notesBox = new();

    private static readonly string[] ThemeNames = ["기본", "선명", "따뜻함", "차가움"];

    public MainForm()
    {
        LoadSettings();

        Text = "Private Client Companion";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.None;
        ClientSize = new Size(440, 650);
        MinimumSize = new Size(410, 590);
        BackColor = Color.FromArgb(11, 18, 32);
        ForeColor = Color.FromArgb(239, 245, 255);
        TopMost = settings.AlwaysOnTop;
        ShowInTaskbar = true;
        KeyPreview = true;
        Opacity = settings.Opacity;

        BuildShell();
        BuildPages();
        ShowPage("home");
        InitTray();
        InitTimers();
        ApplySettingsToControls();
        bridgeServer.Start();
        bridgeServer.Start();

        Shown += (_, _) =>
        {
            hotkeyRegistered = RegisterHotKey(Handle, HotkeyId, ModNoRepeat, VkF8);
            if (!hotkeyRegistered)
                SetStatus("F8 단축키를 등록하지 못했어요. 다른 프로그램과 겹치는지 확인해 주세요.");
        };
        FormClosing += MainForm_FormClosing;
    }

    private void BuildShell()
    {
        var root = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(11, 18, 32),
            Padding = new Padding(14)
        };
        Controls.Add(root);

        var header = new Panel
        {
            Dock = DockStyle.Top,
            Height = 58,
            BackColor = Color.FromArgb(15, 25, 42)
        };
        header.MouseDown += DragWindow;
        root.Controls.Add(header);

        var logo = new Label
        {
            Text = "P",
            Location = new Point(2, 9),
            Size = new Size(38, 38),
            TextAlign = ContentAlignment.MiddleCenter,
            BackColor = Color.FromArgb(130, 229, 201),
            ForeColor = Color.FromArgb(9, 40, 32),
            Font = new Font("Segoe UI", 19, FontStyle.Bold)
        };
        header.Controls.Add(logo);
        logo.MouseDown += DragWindow;

        var title = new Label
        {
            Text = "PRIVATE CLIENT",
            Location = new Point(49, 9),
            Size = new Size(190, 22),
            ForeColor = Color.FromArgb(238, 246, 255),
            Font = new Font("Segoe UI", 12, FontStyle.Bold)
        };
        header.Controls.Add(title);
        title.MouseDown += DragWindow;

        var subtitle = new Label
        {
            Text = "DESKTOP OVERLAY  ·  F8",
            Location = new Point(50, 31),
            Size = new Size(190, 18),
            ForeColor = Color.FromArgb(133, 158, 183),
            Font = new Font("Segoe UI", 8, FontStyle.Bold)
        };
        header.Controls.Add(subtitle);
        subtitle.MouseDown += DragWindow;

        var hide = SmallButton("—", Color.FromArgb(39, 55, 79));
        hide.SetBounds(ClientSize.Width - 76, 13, 27, 27);
        hide.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        hide.Click += (_, _) => HideToTray();
        header.Controls.Add(hide);

        var exit = SmallButton("×", Color.FromArgb(91, 48, 62));
        exit.SetBounds(ClientSize.Width - 42, 13, 27, 27);
        exit.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        exit.Click += (_, _) => ExitApp();
        header.Controls.Add(exit);

        var nav = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 47,
            Padding = new Padding(0, 8, 0, 7),
            WrapContents = false,
            BackColor = Color.FromArgb(11, 18, 32)
        };
        root.Controls.Add(nav);

        AddNav(nav, "home", "⌂  홈");
        AddNav(nav, "notes", "✎  메모");
        AddNav(nav, "timer", "◷  타이머");
        AddNav(nav, "settings", "⚙  설정");

        content.Dock = DockStyle.Fill;
        content.BackColor = Color.FromArgb(11, 18, 32);
        root.Controls.Add(content);
    }

    private void AddNav(FlowLayoutPanel parent, string key, string text)
    {
        var button = new Button
        {
            Text = text,
            Width = 93,
            Height = 31,
            Margin = new Padding(0, 0, 7, 0),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(28, 42, 64),
            ForeColor = Color.FromArgb(190, 207, 226),
            Font = new Font("Segoe UI", 9, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        button.FlatAppearance.BorderColor = Color.FromArgb(47, 67, 92);
        button.FlatAppearance.BorderSize = 1;
        button.Click += (_, _) => ShowPage(key);
        parent.Controls.Add(button);
        navButtons[key] = button;
    }

    private void BuildPages()
    {
        pages["home"] = BuildHomePage();
        pages["notes"] = BuildNotesPage();
        pages["timer"] = BuildTimerPage();
        pages["settings"] = BuildSettingsPage();

        foreach (var page in pages.Values)
        {
            page.Dock = DockStyle.Fill;
            page.Visible = false;
            content.Controls.Add(page);
        }
    }

    private Panel NewPage()
    {
        return new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            BackColor = Color.FromArgb(11, 18, 32),
            Padding = new Padding(1, 4, 1, 8)
        };
    }

    private Panel Card(int height)
    {
        var card = new Panel
        {
            Height = height,
            Dock = DockStyle.Top,
            BackColor = Color.FromArgb(21, 32, 51),
            Padding = new Padding(13),
            Margin = new Padding(0, 0, 0, 10)
        };
        return card;
    }

    private Label LabelText(string text, int x, int y, int width, int height, float size = 10, bool bold = false, Color? color = null)
    {
        return new Label
        {
            Text = text,
            Location = new Point(x, y),
            Size = new Size(width, height),
            ForeColor = color ?? Color.FromArgb(225, 236, 249),
            BackColor = Color.Transparent,
            Font = new Font("Segoe UI", size, bold ? FontStyle.Bold : FontStyle.Regular)
        };
    }

    private Button SmallButton(string text, Color background)
    {
        var button = new Button
        {
            Text = text,
            FlatStyle = FlatStyle.Flat,
            BackColor = background,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 9, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        button.FlatAppearance.BorderSize = 0;
        return button;
    }

    private Panel BuildHomePage()
    {
        var page = NewPage();

        var heading = LabelText("게임 위에서 쓰는 개인용 도구", 2, 5, 385, 25, 15, true);
        page.Controls.Add(heading);

        var intro = LabelText("Roblox를 창 모드로 실행하고 F8을 눌러 패널을 열고 닫으세요.", 3, 34, 390, 32, 9, false, Color.FromArgb(151, 172, 194));
        page.Controls.Add(intro);

        var statusCard = Card(112);
        statusCard.Location = new Point(2, 78);
        statusCard.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        statusCard.Width = 390;
        statusCard.Controls.Add(LabelText("OVERLAY STATUS", 13, 12, 250, 17, 8, true, Color.FromArgb(130, 229, 201)));
        statusCard.Controls.Add(LabelText("앱이 Roblox 위에 표시될 수 있어요.", 13, 37, 350, 22, 12, true));
        statusCard.Controls.Add(LabelText("F8: 패널 표시 / 숨기기     Alt + Tab: 창 전환", 13, 69, 350, 20, 9, false, Color.FromArgb(157, 176, 198)));
        page.Controls.Add(statusCard);

        var quickCard = Card(135);
        quickCard.Location = new Point(2, 202);
        quickCard.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        quickCard.Width = 390;
        quickCard.Controls.Add(LabelText("QUICK ACCESS", 13, 12, 250, 17, 8, true, Color.FromArgb(173, 154, 255)));

        var notesButton = SmallButton("✎  빠른 메모 열기", Color.FromArgb(44, 61, 89));
        notesButton.SetBounds(13, 39, 165, 34);
        notesButton.Click += (_, _) => ShowPage("notes");
        quickCard.Controls.Add(notesButton);

        var timerButton = SmallButton("◷  타이머 열기", Color.FromArgb(44, 61, 89));
        timerButton.SetBounds(188, 39, 165, 34);
        timerButton.Click += (_, _) => ShowPage("timer");
        quickCard.Controls.Add(timerButton);

        var profileButton = SmallButton("↔  Roblox Studio 실시간 연결", Color.FromArgb(36, 82, 72));
        profileButton.SetBounds(13, 82, 340, 34);
        profileButton.Click += (_, _) => OpenBridgeWindow();
        quickCard.Controls.Add(profileButton);
        page.Controls.Add(quickCard);

        var warning = Card(105);
        warning.Location = new Point(2, 348);
        warning.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        warning.Width = 390;
        warning.Controls.Add(LabelText("사용 범위 안내", 13, 12, 250, 18, 10, true, Color.FromArgb(244, 212, 124)));
        warning.Controls.Add(LabelText("이 앱은 별도 창 오버레이예요. 게임 코드 주입, 메모리 읽기, 다른 플레이어 조작, 게임 내부 설정 변경은 하지 않아요.", 13, 37, 350, 55, 9, false, Color.FromArgb(166, 183, 204)));
        page.Controls.Add(warning);

        return page;
    }

    private Panel BuildNotesPage()
    {
        var page = NewPage();
        page.Controls.Add(LabelText("빠른 메모", 2, 5, 370, 25, 15, true));
        page.Controls.Add(LabelText("게임 중 기억할 내용을 적어 두세요. 이 PC에 자동 저장됩니다.", 3, 33, 385, 25, 9, false, Color.FromArgb(151, 172, 194)));

        notesBox = new TextBox
        {
            Location = new Point(3, 67),
            Size = new Size(390, 390),
            Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
            Multiline = true,
            AcceptsReturn = true,
            AcceptsTab = true,
            ScrollBars = ScrollBars.Vertical,
            WordWrap = true,
            BackColor = Color.FromArgb(8, 15, 27),
            ForeColor = Color.FromArgb(220, 239, 230),
            BorderStyle = BorderStyle.FixedSingle,
            Font = new Font("Consolas", 10),
            Text = settings.Notes
        };
        notesBox.TextChanged += (_, _) =>
        {
            settings.Notes = notesBox.Text;
            SaveSettings();
        };
        page.Controls.Add(notesBox);

        var clear = SmallButton("메모 지우기", Color.FromArgb(82, 49, 62));
        clear.SetBounds(3, 468, 110, 32);
        clear.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        clear.Click += (_, _) =>
        {
            if (MessageBox.Show("메모를 모두 지울까요?", "확인", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                notesBox.Clear();
        };
        page.Controls.Add(clear);
        return page;
    }

    private Panel BuildTimerPage()
    {
        var page = NewPage();
        page.Controls.Add(LabelText("게임용 타이머", 2, 5, 370, 25, 15, true));
        page.Controls.Add(LabelText("휴식 시간이나 연습 시간을 설정하세요.", 3, 33, 385, 24, 9, false, Color.FromArgb(151, 172, 194)));

        var timerCard = Card(245);
        timerCard.Location = new Point(2, 76);
        timerCard.Width = 390;
        timerCard.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        timerCard.Controls.Add(LabelText("남은 시간", 15, 16, 340, 20, 9, true, Color.FromArgb(130, 229, 201)));

        timerDisplay = LabelText("05:00", 15, 52, 340, 75, 36, true, Color.White);
        timerDisplay.TextAlign = ContentAlignment.MiddleCenter;
        timerCard.Controls.Add(timerDisplay);

        timerMinutes = new NumericUpDown
        {
            Minimum = 1,
            Maximum = 180,
            Value = 5,
            Location = new Point(15, 145),
            Size = new Size(75, 30),
            BackColor = Color.FromArgb(8, 15, 27),
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 10, FontStyle.Bold)
        };
        timerCard.Controls.Add(timerMinutes);
        timerCard.Controls.Add(LabelText("분", 95, 151, 35, 20, 10, false, Color.FromArgb(174, 192, 211)));

        var start = SmallButton("시작 / 재개", Color.FromArgb(44, 112, 91));
        start.SetBounds(145, 143, 105, 33);
        start.Click += (_, _) => StartCountdown();
        timerCard.Controls.Add(start);

        var reset = SmallButton("초기화", Color.FromArgb(46, 62, 86));
        reset.SetBounds(260, 143, 95, 33);
        reset.Click += (_, _) => ResetCountdown();
        timerCard.Controls.Add(reset);

        timerHint = LabelText("타이머 대기 중", 15, 193, 340, 23, 9, false, Color.FromArgb(151, 172, 194));
        timerCard.Controls.Add(timerHint);
        page.Controls.Add(timerCard);

        var note = Card(85);
        note.Location = new Point(2, 337);
        note.Width = 390;
        note.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        note.Controls.Add(LabelText("알림", 13, 11, 250, 17, 9, true, Color.FromArgb(244, 212, 124)));
        note.Controls.Add(LabelText("시간이 끝나면 이 앱에서 알림을 표시합니다. 게임 소리나 입력에는 손대지 않습니다.", 13, 36, 350, 34, 9, false, Color.FromArgb(166, 183, 204)));
        page.Controls.Add(note);

        return page;
    }

    private Panel BuildSettingsPage()
    {
        var page = NewPage();
        page.Controls.Add(LabelText("오버레이 설정", 2, 5, 370, 25, 15, true));
        page.Controls.Add(LabelText("앱 창이 게임 위에 표시되는 방식을 조절합니다.", 3, 33, 385, 24, 9, false, Color.FromArgb(151, 172, 194)));

        var windowCard = Card(105);
        windowCard.Location = new Point(2, 76);
        windowCard.Width = 390;
        windowCard.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        windowCard.Controls.Add(LabelText("창 표시", 13, 12, 250, 18, 10, true, Color.FromArgb(130, 229, 201)));

        topmostCheck = new CheckBox
        {
            Text = "항상 위에 표시 (Roblox 위에 보이기)",
            Location = new Point(13, 40),
            Size = new Size(350, 25),
            ForeColor = Color.FromArgb(225, 236, 249),
            BackColor = Color.Transparent,
            Font = new Font("Segoe UI", 9, FontStyle.Bold),
            Checked = settings.AlwaysOnTop
        };
        topmostCheck.CheckedChanged += (_, _) =>
        {
            settings.AlwaysOnTop = topmostCheck.Checked;
            TopMost = settings.AlwaysOnTop;
            SaveSettings();
        };
        windowCard.Controls.Add(topmostCheck);
        page.Controls.Add(windowCard);

        var opacityCard = Card(105);
        opacityCard.Location = new Point(2, 194);
        opacityCard.Width = 390;
        opacityCard.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        opacityCard.Controls.Add(LabelText("창 투명도", 13, 10, 250, 18, 10, true));

        opacityValue = LabelText($"{settings.Opacity:P0}", 325, 10, 45, 18, 10, true, Color.FromArgb(130, 229, 201));
        opacityCard.Controls.Add(opacityValue);

        opacityTrack = new TrackBar
        {
            Minimum = 65,
            Maximum = 100,
            TickFrequency = 5,
            Value = Math.Clamp((int)Math.Round(settings.Opacity * 100), 65, 100),
            Location = new Point(9, 34),
            Size = new Size(365, 46),
            BackColor = opacityCard.BackColor
        };
        opacityTrack.ValueChanged += (_, _) =>
        {
            settings.Opacity = opacityTrack.Value / 100d;
            Opacity = settings.Opacity;
            opacityValue.Text = $"{settings.Opacity:P0}";
            SaveSettings();
        };
        opacityCard.Controls.Add(opacityTrack);
        page.Controls.Add(opacityCard);

        var profileCard = Card(170);
        profileCard.Location = new Point(2, 312);
        profileCard.Width = 390;
        profileCard.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        profileCard.Controls.Add(LabelText("내 게임용 설정 프로필", 13, 10, 260, 18, 10, true));

        profileCard.Controls.Add(LabelText("카메라 시야각 (FOV)", 13, 39, 250, 18, 9));
        fovValue = LabelText($"{settings.Fov}°", 326, 39, 40, 18, 10, true, Color.FromArgb(130, 229, 201));
        profileCard.Controls.Add(fovValue);

        fovTrack = new TrackBar
        {
            Minimum = 60,
            Maximum = 100,
            Value = Math.Clamp(settings.Fov, 60, 100),
            TickFrequency = 10,
            Location = new Point(8, 61),
            Size = new Size(366, 42),
            BackColor = profileCard.BackColor
        };
        fovTrack.ValueChanged += (_, _) =>
        {
            settings.Fov = fovTrack.Value;
            fovValue.Text = $"{settings.Fov}°";
            SaveSettings();
        };
        profileCard.Controls.Add(fovTrack);

        profileCard.Controls.Add(LabelText("화면 색감 프리셋", 13, 108, 150, 18, 9));
        themeCombo = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Location = new Point(165, 104),
            Size = new Size(205, 28),
            BackColor = Color.FromArgb(8, 15, 27),
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 9)
        };
        themeCombo.Items.AddRange(ThemeNames);
        themeCombo.SelectedIndex = Math.Clamp(settings.ThemeIndex, 0, 3);
        themeCombo.SelectedIndexChanged += (_, _) =>
        {
            settings.ThemeIndex = Math.Max(0, themeCombo.SelectedIndex);
            SaveSettings();
        };
        profileCard.Controls.Add(themeCombo);
        page.Controls.Add(profileCard);

        var export = SmallButton("Luau 설정 파일 내보내기", Color.FromArgb(44, 112, 91));
        export.SetBounds(2, 494, 390, 37);
        export.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        export.Click += (_, _) => ExportLuaConfig();
        page.Controls.Add(export);

        var disclaimer = LabelText("이 프로필은 앱에 저장되는 값입니다. Roblox 게임에 자동 적용되지는 않으며, 네가 관리하는 경험에 Luau 설정을 내보내 사용할 수 있어요.", 4, 539, 385, 48, 8, false, Color.FromArgb(139, 158, 181));
        page.Controls.Add(disclaimer);
        return page;
    }

    private void ShowPage(string key)
    {
        foreach (var entry in pages)
            entry.Value.Visible = entry.Key == key;

        foreach (var entry in navButtons)
        {
            bool active = entry.Key == key;
            entry.Value.BackColor = active
                ? Color.FromArgb(38, 75, 72)
                : Color.FromArgb(28, 42, 64);
            entry.Value.ForeColor = active
                ? Color.FromArgb(205, 255, 239)
                : Color.FromArgb(190, 207, 226);
        }
    }

    private void InitTimers()
    {
        clockTimer.Interval = 1000;
        clockTimer.Tick += (_, _) =>
        {
            if (timerRunning && remainingSeconds > 0)
            {
                remainingSeconds--;
                UpdateTimerDisplay();
            }
        };

        countdownTimer.Interval = 1000;
        countdownTimer.Tick += (_, _) =>
        {
            if (!timerRunning) return;
            remainingSeconds--;
            UpdateTimerDisplay();
            if (remainingSeconds <= 0)
            {
                timerRunning = false;
                countdownTimer.Stop();
                timerHint.Text = "시간이 끝났어요!";
                System.Media.SystemSounds.Exclamation.Play();
                trayIcon.ShowBalloonTip(2500, "Private Client", "설정한 타이머가 끝났습니다.", ToolTipIcon.Info);
            }
        };
    }

    private void StartCountdown()
    {
        if (remainingSeconds <= 0)
            remainingSeconds = (int)timerMinutes.Value * 60;

        timerRunning = true;
        timerHint.Text = "타이머 실행 중";
        countdownTimer.Start();
        UpdateTimerDisplay();
    }

    private void ResetCountdown()
    {
        countdownTimer.Stop();
        timerRunning = false;
        remainingSeconds = (int)timerMinutes.Value * 60;
        timerHint.Text = "타이머 대기 중";
        UpdateTimerDisplay();
    }

    private void UpdateTimerDisplay()
    {
        int minutes = Math.Max(0, remainingSeconds) / 60;
        int seconds = Math.Max(0, remainingSeconds) % 60;
        timerDisplay.Text = $"{minutes:00}:{seconds:00}";
    }

    private void ApplySettingsToControls()
    {
        TopMost = settings.AlwaysOnTop;
        Opacity = settings.Opacity;
        if (topmostCheck is not null) topmostCheck.Checked = settings.AlwaysOnTop;
        if (opacityTrack is not null)
        {
            opacityTrack.Value = Math.Clamp((int)Math.Round(settings.Opacity * 100), 65, 100);
            opacityValue.Text = $"{settings.Opacity:P0}";
        }
        if (fovTrack is not null)
        {
            fovTrack.Value = Math.Clamp(settings.Fov, 60, 100);
            fovValue.Text = $"{settings.Fov}°";
        }
        if (themeCombo is not null)
            themeCombo.SelectedIndex = Math.Clamp(settings.ThemeIndex, 0, 3);
        if (notesBox is not null)
            notesBox.Text = settings.Notes;
    }

    private void ExportLuaConfig()
    {
        string lua = string.Join(Environment.NewLine,
        [
            "local DEFAULT_CONFIG = {",
            $"    aura = false, -- 앱에서 캐릭터 오라 설정은 별도 LocalScript 기능이 필요합니다.",
            $"    crosshair = false,",
            $"    fov = {settings.Fov},",
            $"    themeIndex = {settings.ThemeIndex + 1}, -- 1=기본, 2=선명, 3=따뜻함, 4=차가움",
            "}",
        ]);

        using var dialog = new SaveFileDialog
        {
            Title = "Luau 설정 파일 저장",
            Filter = "Lua file (*.lua)|*.lua|Text file (*.txt)|*.txt",
            FileName = "private-client-config.lua"
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        File.WriteAllText(dialog.FileName, lua);
        SetStatus("설정 파일을 저장했습니다. 네가 관리하는 게임의 LocalScript에 적용하세요.");
    }

    private void InitTray()
    {
        var menu = new ContextMenuStrip();
        menu.Items.Add("Roblox Studio 실시간 연결", null, (_, _) => OpenBridgeWindow());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Roblox Studio 실시간 연결", null, (_, _) => OpenBridgeWindow());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("패널 열기 / 숨기기 (F8)", null, (_, _) => ToggleVisibility());
        menu.Items.Add("종료", null, (_, _) => ExitApp());

        trayIcon.Icon = SystemIcons.Application;
        trayIcon.Text = "Private Client Companion · F8";
        trayIcon.ContextMenuStrip = menu;
        trayIcon.Visible = true;
        trayIcon.DoubleClick += (_, _) => ShowOverlay();
    }

    private void OpenBridgeWindow()
    {
        if (bridgeWindow is null || bridgeWindow.IsDisposed)
        {
            bridgeWindow = new BridgeForm(bridgeServer);
            bridgeWindow.FormClosed += (_, _) => bridgeWindow = null;
        }
        bridgeWindow.Show();
        bridgeWindow.WindowState = FormWindowState.Normal;
        bridgeWindow.BringToFront();
    }

    private void OpenBridgeWindow()
    {
        if (bridgeWindow is null || bridgeWindow.IsDisposed)
        {
            bridgeWindow = new BridgeForm(bridgeServer);
            bridgeWindow.FormClosed += (_, _) => bridgeWindow = null;
        }
        bridgeWindow.Show();
        bridgeWindow.WindowState = FormWindowState.Normal;
        bridgeWindow.BringToFront();
    }

    private void DragWindow(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;
        ReleaseCapture();
        SendMessage(Handle, WmNcLButtonDown, HtCaption, IntPtr.Zero);
    }

    private void HideToTray()
    {
        Hide();
        ShowInTaskbar = false;
        trayIcon.ShowBalloonTip(1500, "Private Client", "F8 키로 다시 열 수 있어요.", ToolTipIcon.Info);
    }

    private void ShowOverlay()
    {
        ShowInTaskbar = true;
        if (!Visible) Show();
        WindowState = FormWindowState.Normal;
        TopMost = settings.AlwaysOnTop;
        BringToFront();
        Activate();
    }

    private void ToggleVisibility()
    {
        if (Visible)
        {
            HideToTray();
        }
        else
        {
            ShowOverlay();
        }
    }

    private void ExitApp()
    {
        allowExit = true;
        trayIcon.Visible = false;
        trayIcon.Dispose();
        bridgeServer.Dispose();
        if (hotkeyRegistered)
        {
            UnregisterHotKey(Handle, HotkeyId);
            hotkeyRegistered = false;
        }
        Close();
    }

    private void MainForm_FormClosing(object? sender, FormClosingEventArgs e)
    {
        if (!allowExit && e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            HideToTray();
            return;
        }
        SaveSettings();
        trayIcon.Visible = false;
    }

    private void SetStatus(string message)
    {
        trayIcon.BalloonTipTitle = "Private Client";
        trayIcon.BalloonTipText = message;
        trayIcon.ShowBalloonTip(1800);
    }

    private void LoadSettings()
    {
        try
        {
            if (File.Exists(settingsPath))
            {
                var loaded = JsonSerializer.Deserialize<UserSettings>(File.ReadAllText(settingsPath));
                if (loaded is not null)
                    settings = loaded;
            }
        }
        catch
        {
            settings = new UserSettings();
        }

        settings.Fov = Math.Clamp(settings.Fov, 60, 100);
        settings.ThemeIndex = Math.Clamp(settings.ThemeIndex, 0, 3);
        settings.Opacity = Math.Clamp(settings.Opacity, 0.65, 1.0);
        settings.Notes ??= "";
    }

    private void SaveSettings()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(settingsPath)!);
            File.WriteAllText(settingsPath, JsonSerializer.Serialize(settings, new JsonSerializerOptions
            {
                WriteIndented = true
            }));
        }
        catch
        {
            // Settings are optional; keep the app responsive if local storage is unavailable.
        }
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WmHotkey && m.WParam.ToInt32() == HotkeyId)
        {
            ToggleVisibility();
            return;
        }
        base.WndProc(ref m);
    }

    protected override void OnHandleDestroyed(EventArgs e)
    {
        if (hotkeyRegistered)
        {
            UnregisterHotKey(Handle, HotkeyId);
            hotkeyRegistered = false;
        }
        base.OnHandleDestroyed(e);
    }

    private sealed class UserSettings
    {
        public bool AlwaysOnTop { get; set; } = true;
        public double Opacity { get; set; } = 0.96;
        public int Fov { get; set; } = 70;
        public int ThemeIndex { get; set; } = 0;
        public string Notes { get; set; } = "";
    }
}
