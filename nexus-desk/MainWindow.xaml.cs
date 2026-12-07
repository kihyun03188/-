using Microsoft.Win32;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace NexusDesk;

public partial class MainWindow : Window
{
    private readonly string dataDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NexusDesk");
    private readonly string settingsPath;
    private readonly DispatcherTimer uiTimer = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly DispatcherTimer focusTimer = new() { Interval = TimeSpan.FromSeconds(1) };
    private readonly List<string> tracks = new();
    private UserSettings settings = new();
    private bool isChangingPlaylist;
    private bool isScrubbing;
    private bool isPlaying;
    private bool playWhenOpened;
    private bool notesDirty;
    private bool focusRunning;
    private bool isFullscreen;
    private TimeSpan focusRemaining = TimeSpan.FromMinutes(25);
    private int currentTrackIndex = -1;
    private ulong previousIdle;
    private ulong previousKernel;
    private ulong previousUser;
    private bool hasCpuSample;

    public MainWindow()
    {
        InitializeComponent();
        settingsPath = Path.Combine(dataDirectory, "settings.json");
        Directory.CreateDirectory(dataDirectory);
        Player.Volume = VolumeSlider.Value / 100.0;
        uiTimer.Tick += (_, _) => UpdateDashboard();
        focusTimer.Tick += (_, _) => TickFocus();
        uiTimer.Start();
        UpdateDashboard();
        UpdateFocusDisplay();
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        LoadSettings();
        UpdateDashboard();
        NotesStatusText.Text = "개인 데이터는 이 PC에만 저장됩니다.";
    }

    private void Window_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        SaveSettings();
        uiTimer.Stop();
        focusTimer.Stop();
        Player.Stop();
    }

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            WindowState = WindowState.Minimized;
            e.Handled = true;
        }
        else if (e.Key == Key.F11)
        {
            ToggleFullscreen();
            e.Handled = true;
        }
        else if (e.Key == Key.Space && Keyboard.Modifiers == ModifierKeys.Control)
        {
            TogglePlayback();
            e.Handled = true;
        }
    }

    private void UpdateDashboard()
    {
        var now = DateTime.Now;
        ClockText.Text = now.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
        DateText.Text = now.ToString("dddd / dd MMM yyyy", CultureInfo.InvariantCulture).ToUpperInvariant();
        UpdateSystemMetrics();
    }

    private void UpdateSystemMetrics()
    {
        try
        {
            if (GetSystemTimes(out var idle, out var kernel, out var user))
            {
                ulong idleNow = idle.ToUInt64();
                ulong kernelNow = kernel.ToUInt64();
                ulong userNow = user.ToUInt64();

                if (hasCpuSample)
                {
                    ulong total = (kernelNow - previousKernel) + (userNow - previousUser);
                    ulong idleDelta = idleNow - previousIdle;
                    double usage = total == 0 ? 0 : Math.Clamp((1.0 - (double)idleDelta / total) * 100.0, 0, 100);
                    CpuBar.Value = usage;
                    CpuValueText.Text = $"{usage:0}%";
                }

                previousIdle = idleNow;
                previousKernel = kernelNow;
                previousUser = userNow;
                hasCpuSample = true;
            }

            var memory = new MemoryStatusEx { Length = (uint)Marshal.SizeOf<MemoryStatusEx>() };
            if (GlobalMemoryStatusEx(ref memory))
            {
                double usedPercent = memory.TotalPhysical == 0 ? 0 :
                    (1.0 - (double)memory.AvailablePhysical / memory.TotalPhysical) * 100.0;
                double usedGb = (memory.TotalPhysical - memory.AvailablePhysical) / 1024d / 1024d / 1024d;
                double totalGb = memory.TotalPhysical / 1024d / 1024d / 1024d;
                MemoryBar.Value = usedPercent;
                MemoryValueText.Text = $"{usedPercent:0}%";
                SystemDetailText.Text = $"RAM {usedGb:0.0} / {totalGb:0.0} GB     •     Windows {Environment.OSVersion.Version}";
            }
            CoreStatusText.Text = "READY";
        }
        catch
        {
            CoreStatusText.Text = "LIMITED";
            SystemDetailText.Text = "일부 시스템 정보를 읽을 수 없습니다.";
        }
    }

    private void LoadSettings()
    {
        try
        {
            if (File.Exists(settingsPath))
            {
                settings = JsonSerializer.Deserialize<UserSettings>(File.ReadAllText(settingsPath)) ?? new UserSettings();
            }

            NotesBox.Text = settings.Notes ?? string.Empty;
            YouTubeUrlBox.Text = settings.YouTubeUrl ?? string.Empty;

            foreach (string path in settings.MusicFiles ?? new List<string>())
            {
                if (File.Exists(path))
                    tracks.Add(path);
            }
            RefreshPlaylist();
            if (tracks.Count > 0)
                TrackInfoText.Text = $"{tracks.Count}개 음악 파일을 불러왔습니다. 재생할 곡을 선택하세요.";
        }
        catch (Exception ex)
        {
            FooterStatusText.Text = "SETTINGS LOAD ISSUE";
            NotesStatusText.Text = "설정 파일을 읽지 못했습니다: " + ex.Message;
        }
    }

    private void SaveSettings()
    {
        try
        {
            Directory.CreateDirectory(dataDirectory);
            settings.Notes = NotesBox.Text;
            settings.YouTubeUrl = YouTubeUrlBox.Text.Trim();
            settings.MusicFiles = tracks.ToList();
            File.WriteAllText(settingsPath, JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true }));
            notesDirty = false;
            if (NotesStatusText is not null)
                NotesStatusText.Text = "저장됨 · 이 PC에만 보관";
        }
        catch (Exception ex)
        {
            if (NotesStatusText is not null)
                NotesStatusText.Text = "저장 실패: " + ex.Message;
        }
    }

    private void NotesBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        notesDirty = true;
        if (NotesStatusText is not null)
            NotesStatusText.Text = "변경 사항 있음 · SAVE NOTES를 눌러 저장";
    }

    private void SaveNotes_Click(object sender, RoutedEventArgs e) => SaveSettings();

    private void AddTracks_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "음악 파일 추가",
            Filter = "Audio files|*.mp3;*.wav;*.wma;*.m4a;*.aac;*.flac;*.mid;*.midi|All files|*.*",
            Multiselect = true
        };
        if (dialog.ShowDialog(this) != true)
            return;

        foreach (string path in dialog.FileNames)
        {
            if (!tracks.Contains(path, StringComparer.OrdinalIgnoreCase))
                tracks.Add(path);
        }
        RefreshPlaylist();
        SaveSettings();
        TrackInfoText.Text = $"{tracks.Count}개 음악 파일 · 목록에서 곡을 선택하세요.";
        if (currentTrackIndex < 0 && tracks.Count > 0)
            PlaylistList.SelectedIndex = 0;
    }

    private void RefreshPlaylist()
    {
        isChangingPlaylist = true;
        PlaylistList.Items.Clear();
        foreach (string path in tracks)
            PlaylistList.Items.Add(Path.GetFileNameWithoutExtension(path));
        isChangingPlaylist = false;
    }

    private void PlaylistList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (isChangingPlaylist || PlaylistList.SelectedIndex < 0)
            return;
        PlayTrack(PlaylistList.SelectedIndex);
    }

    private void PlaylistList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (PlaylistList.SelectedIndex >= 0)
            PlayTrack(PlaylistList.SelectedIndex);
    }

    private void PlayTrack(int index)
    {
        if (index < 0 || index >= tracks.Count)
            return;

        string path = tracks[index];
        if (!File.Exists(path))
        {
            TrackInfoText.Text = "파일을 찾을 수 없습니다: " + path;
            return;
        }

        currentTrackIndex = index;
        isChangingPlaylist = true;
        PlaylistList.SelectedIndex = index;
        isChangingPlaylist = false;
        playWhenOpened = true;
        isPlaying = false;
        Player.Stop();
        Player.Source = new Uri(path, UriKind.Absolute);
        TrackTitleText.Text = Path.GetFileNameWithoutExtension(path);
        TrackInfoText.Text = "파일을 여는 중...";
        PlayPauseButton.Content = "…";
    }

    private void Player_MediaOpened(object sender, RoutedEventArgs e)
    {
        var duration = Player.NaturalDuration;
        if (duration.HasTimeSpan)
        {
            PositionSlider.Maximum = Math.Max(1, duration.TimeSpan.TotalSeconds);
            DurationText.Text = FormatTime(duration.TimeSpan);
        }
        else
        {
            PositionSlider.Maximum = 100;
            DurationText.Text = "--:--";
        }

        Player.Volume = VolumeSlider.Value / 100.0;
        if (playWhenOpened)
        {
            Player.Play();
            isPlaying = true;
            playWhenOpened = false;
            PlayPauseButton.Content = "Ⅱ PAUSE";
            TrackInfoText.Text = "NOW PLAYING  /  LOCAL AUDIO";
        }
    }

    private void Player_MediaEnded(object sender, RoutedEventArgs e)
    {
        if (tracks.Count > 1)
            PlayTrack((currentTrackIndex + 1) % tracks.Count);
        else
        {
            isPlaying = false;
            PlayPauseButton.Content = "▶ PLAY";
        }
    }

    private void Player_MediaFailed(object sender, ExceptionRoutedEventArgs e)
    {
        isPlaying = false;
        playWhenOpened = false;
        PlayPauseButton.Content = "▶ PLAY";
        TrackInfoText.Text = "이 파일 형식은 Windows에서 재생할 수 없습니다.";
    }

    private void PlayPause_Click(object sender, RoutedEventArgs e) => TogglePlayback();

    private void TogglePlayback()
    {
        if (Player.Source is null)
        {
            if (tracks.Count > 0)
                PlayTrack(currentTrackIndex >= 0 ? currentTrackIndex : 0);
            else
                TrackInfoText.Text = "ADD TRACKS를 눌러 음악 파일을 추가하세요.";
            return;
        }

        if (isPlaying)
        {
            Player.Pause();
            isPlaying = false;
            PlayPauseButton.Content = "▶ PLAY";
            TrackInfoText.Text = "PAUSED";
        }
        else
        {
            Player.Play();
            isPlaying = true;
            PlayPauseButton.Content = "Ⅱ PAUSE";
            TrackInfoText.Text = "NOW PLAYING  /  LOCAL AUDIO";
        }
    }

    private void PreviousTrack_Click(object sender, RoutedEventArgs e)
    {
        if (tracks.Count == 0) return;
        int next = currentTrackIndex <= 0 ? tracks.Count - 1 : currentTrackIndex - 1;
        PlayTrack(next);
    }

    private void NextTrack_Click(object sender, RoutedEventArgs e)
    {
        if (tracks.Count == 0) return;
        PlayTrack((currentTrackIndex + 1) % tracks.Count);
    }

    private void ClearPlaylist_Click(object sender, RoutedEventArgs e)
    {
        Player.Stop();
        Player.Source = null;
        isPlaying = false;
        playWhenOpened = false;
        currentTrackIndex = -1;
        tracks.Clear();
        RefreshPlaylist();
        TrackTitleText.Text = "재생할 음악을 추가하세요";
        TrackInfoText.Text = "재생 목록을 비웠습니다.";
        PositionSlider.Value = 0;
        DurationText.Text = "00:00";
        ElapsedText.Text = "00:00";
        SaveSettings();
    }

    private void PositionSlider_PreviewMouseDown(object sender, MouseButtonEventArgs e) => isScrubbing = true;
    private void PositionSlider_PreviewMouseUp(object sender, MouseButtonEventArgs e) => SeekToSlider();
    private void PositionSlider_PreviewTouchDown(object sender, TouchEventArgs e) => isScrubbing = true;
    private void PositionSlider_PreviewTouchUp(object sender, TouchEventArgs e) => SeekToSlider();

    private void PositionSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (!isScrubbing && Player.Source is null)
            ElapsedText.Text = "00:00";
    }

    private void SeekToSlider()
    {
        if (Player.Source is not null && Player.NaturalDuration.HasTimeSpan)
        {
            Player.Position = TimeSpan.FromSeconds(PositionSlider.Value);
            ElapsedText.Text = FormatTime(Player.Position);
        }
        isScrubbing = false;
    }

    private void VolumeSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (Player is not null)
            Player.Volume = Math.Clamp(VolumeSlider.Value / 100.0, 0, 1);
    }

    private void YouTubeHistory_Click(object sender, RoutedEventArgs e)
    {
        OpenExternalUrl("https://www.youtube.com/feed/history");
    }

    private void YouTube_Click(object sender, RoutedEventArgs e) => OpenExternalUrl("https://www.youtube.com/");
    private void YouTubeMusic_Click(object sender, RoutedEventArgs e) => OpenExternalUrl("https://music.youtube.com/");
    private void Browser_Click(object sender, RoutedEventArgs e) => OpenExternalUrl("https://www.google.com/");

    private void SaveYouTubeLink_Click(object sender, RoutedEventArgs e)
    {
        if (!TryGetYouTubeUrl(out var url))
        {
            MessageBox.Show(this, "YouTube 영상 주소를 입력해 주세요. (youtube.com 또는 youtu.be)", "NEXUS",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        YouTubeUrlBox.Text = url.ToString();
        SaveSettings();
        FooterStatusText.Text = "YOUTUBE LINK SAVED LOCALLY";
    }

    private void ResumeYouTube_Click(object sender, RoutedEventArgs e)
    {
        if (!TryGetYouTubeUrl(out var url))
        {
            YouTubeHistory_Click(sender, e);
            return;
        }
        OpenExternalUrl(url.ToString());
    }

    private bool TryGetYouTubeUrl(out Uri uri)
    {
        uri = new Uri("https://www.youtube.com/");
        string input = YouTubeUrlBox.Text.Trim();
        if (!Uri.TryCreate(input, UriKind.Absolute, out var candidate) || candidate.Scheme != Uri.UriSchemeHttps)
            return false;

        string host = candidate.Host.ToLowerInvariant();
        if (host != "youtube.com" && host != "www.youtube.com" &&
            host != "m.youtube.com" && host != "youtu.be")
            return false;

        uri = candidate;
        return true;
    }

    private void OpenExternalUrl(string url)
    {
        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "브라우저를 열지 못했습니다.\n" + ex.Message, "NEXUS",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void Explorer_Click(object sender, RoutedEventArgs e) => LaunchApp("explorer.exe");
    private void Notepad_Click(object sender, RoutedEventArgs e) => LaunchApp("notepad.exe");
    private void Calculator_Click(object sender, RoutedEventArgs e) => LaunchApp("calc.exe");
    private void Settings_Click(object sender, RoutedEventArgs e) => LaunchApp("ms-settings:");

    private void LaunchApp(string target)
    {
        try
        {
            Process.Start(new ProcessStartInfo(target) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, "앱을 열지 못했습니다.\n" + ex.Message, "NEXUS",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void FocusStart_Click(object sender, RoutedEventArgs e)
    {
        if (focusRemaining <= TimeSpan.Zero)
            focusRemaining = TimeSpan.FromMinutes(25);
        focusRunning = true;
        focusTimer.Start();
        FocusStatusText.Text = "FOCUS SESSION ACTIVE";
    }

    private void FocusPause_Click(object sender, RoutedEventArgs e)
    {
        focusRunning = false;
        focusTimer.Stop();
        FocusStatusText.Text = "PAUSED";
    }

    private void FocusReset_Click(object sender, RoutedEventArgs e)
    {
        focusRunning = false;
        focusTimer.Stop();
        focusRemaining = TimeSpan.FromMinutes(25);
        UpdateFocusDisplay();
        FocusStatusText.Text = "READY WHEN YOU ARE";
    }

    private void Focus15_Click(object sender, RoutedEventArgs e) => SetFocusDuration(15);
    private void Focus25_Click(object sender, RoutedEventArgs e) => SetFocusDuration(25);
    private void Focus45_Click(object sender, RoutedEventArgs e) => SetFocusDuration(45);

    private void SetFocusDuration(int minutes)
    {
        focusRunning = false;
        focusTimer.Stop();
        focusRemaining = TimeSpan.FromMinutes(minutes);
        UpdateFocusDisplay();
        FocusStatusText.Text = $"{minutes} MIN SESSION READY";
    }

    private void TickFocus()
    {
        if (!focusRunning)
            return;

        focusRemaining -= TimeSpan.FromSeconds(1);
        if (focusRemaining <= TimeSpan.Zero)
        {
            focusRemaining = TimeSpan.Zero;
            focusRunning = false;
            focusTimer.Stop();
            FocusStatusText.Text = "SESSION COMPLETE";
            System.Media.SystemSounds.Asterisk.Play();
        }
        UpdateFocusDisplay();
    }

    private void UpdateFocusDisplay() => FocusTimeText.Text = $"{(int)focusRemaining.TotalMinutes:00}:{focusRemaining.Seconds:00}";

    private static string FormatTime(TimeSpan time)
    {
        if (time.TotalHours >= 1)
            return time.ToString(@"h\:mm\:ss", CultureInfo.InvariantCulture);
        return time.ToString(@"mm\:ss", CultureInfo.InvariantCulture);
    }

    private void Topmost_Click(object sender, RoutedEventArgs e)
    {
        Topmost = !Topmost;
        TopmostButton.Content = Topmost ? "PIN ON" : "PIN OFF";
    }

    private void PinOn_Click(object sender, RoutedEventArgs e)
    {
        Topmost = true;
        TopmostButton.Content = "PIN ON";
    }

    private void Minimize_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    private void Fullscreen_Click(object sender, RoutedEventArgs e) => ToggleFullscreen();

    private void ToggleFullscreen()
    {
        if (!isFullscreen)
        {
            WindowedBounds = new Rect(Left, Top, Width, Height);
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            WindowState = WindowState.Maximized;
            isFullscreen = true;
        }
        else
        {
            WindowState = WindowState.Normal;
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.CanResize;
            if (WindowedBounds.Width > 0 && WindowedBounds.Height > 0)
            {
                Left = WindowedBounds.Left;
                Top = WindowedBounds.Top;
                Width = WindowedBounds.Width;
                Height = WindowedBounds.Height;
            }
            isFullscreen = false;
        }
    }

    private Rect WindowedBounds { get; set; } = new(100, 100, 1440, 900);

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeFileTime
    {
        public uint Low;
        public uint High;
        public readonly ulong ToUInt64() => ((ulong)High << 32) | Low;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetSystemTimes(out NativeFileTime idleTime, out NativeFileTime kernelTime, out NativeFileTime userTime);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private struct MemoryStatusEx
    {
        public uint Length;
        public uint MemoryLoad;
        public ulong TotalPhysical;
        public ulong AvailablePhysical;
        public ulong TotalPageFile;
        public ulong AvailablePageFile;
        public ulong TotalVirtual;
        public ulong AvailableVirtual;
        public ulong AvailableExtendedVirtual;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalMemoryStatusEx(ref MemoryStatusEx buffer);

    private sealed class UserSettings
    {
        public string Notes { get; set; } = string.Empty;
        public string YouTubeUrl { get; set; } = string.Empty;
        public List<string> MusicFiles { get; set; } = new();
    }
}
