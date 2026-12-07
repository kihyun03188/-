using Microsoft.Win32;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Threading.Tasks;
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
    private readonly HardwareMonitor hardwareMonitor = new();
    private readonly DispatcherTimer notesSaveTimer = new() { Interval = TimeSpan.FromMilliseconds(850) };
    private readonly List<string> tracks = new();
    private readonly List<string> youtubeLinks = new();
    private UserSettings settings = new();
    private bool isChangingPlaylist;
    private bool isScrubbing;
    private bool isPlaying;
    private bool playWhenOpened;
    private bool focusRunning;
    private bool isFullscreen;
    private bool wallpaperDimmed = true;
    private TimeSpan focusRemaining = TimeSpan.FromMinutes(25);
    private int currentTrackIndex = -1;
    private ulong previousIdle;
    private ulong previousKernel;
    private ulong previousUser;
    private bool hasCpuSample;
    private bool hardwareReadInProgress;
    private bool isClosing;
    private bool hardwareMonitorDisposed;
    private DateTime nextHardwareRefresh = DateTime.MinValue;
    private WallpaperWindow? liveWallpaper;

    public MainWindow()
    {
        InitializeComponent();
        settingsPath = Path.Combine(dataDirectory, "settings.json");
        Directory.CreateDirectory(dataDirectory);
        Player.Volume = VolumeSlider.Value / 100.0;
        uiTimer.Tick += (_, _) => UpdateDashboard();
        focusTimer.Tick += (_, _) => TickFocus();
        notesSaveTimer.Tick += (_, _) => { notesSaveTimer.Stop(); SaveSettings(); };
        uiTimer.Start();
        UpdateDashboard();
        UpdateFocusDisplay();
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        LoadSettings();
        UpdateDashboard();
        NotesStatusText.Text = "개인 데이터는 이 PC에만 저장됩니다.";

        if (settings.LiveWallpaperEnabled)
            Dispatcher.BeginInvoke(new Action(() => SetLiveWallpaper(true, false)), DispatcherPriority.Background);
    }

    private void Window_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        isClosing = true;
        SaveSettings();
        uiTimer.Stop();
        focusTimer.Stop();
        notesSaveTimer.Stop();
        Player.Stop();

        if (liveWallpaper is not null)
        {
            var wallpaper = liveWallpaper;
            liveWallpaper = null;
            wallpaper.Close();
        }

        if (!hardwareReadInProgress)
            DisposeHardwareMonitor();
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
        else if (e.Key == Key.K && Keyboard.Modifiers == ModifierKeys.Control)
        {
            CommandBox.Focus();
            CommandBox.SelectAll();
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
        DateText.Text = now.ToString("yyyy.MM.dd dddd", new CultureInfo("ko-KR"));
        GreetingText.Text = now.Hour < 6 ? "늦은 시간에도 함께할게요." :
                            now.Hour < 12 ? "좋은 아침이에요." :
                            now.Hour < 18 ? "오늘도 차근차근 해봐요." : "편안한 저녁 보내세요.";
        UpdateSystemMetrics();
        if (!hardwareReadInProgress && now >= nextHardwareRefresh)
            _ = UpdateHardwareMetricsAsync();

        if (!isScrubbing && isPlaying && Player.Source is not null && Player.NaturalDuration.HasTimeSpan)
        {
            PositionSlider.Value = Player.Position.TotalSeconds;
            ElapsedText.Text = FormatTime(Player.Position);
        }
    }

    private async Task UpdateHardwareMetricsAsync()
    {
        if (hardwareReadInProgress || isClosing)
            return;

        hardwareReadInProgress = true;
        nextHardwareRefresh = DateTime.Now.AddSeconds(3);

        try
        {
            HardwareSnapshot snapshot = await Task.Run(() => hardwareMonitor.Read());
            if (isClosing)
                return;

            GpuNameText.Text = string.IsNullOrWhiteSpace(snapshot.GpuName)
                ? "GPU NOT DETECTED"
                : snapshot.GpuName;

            GpuTemperatureText.Text = snapshot.GpuTemperatureC.HasValue
                ? $"{snapshot.GpuTemperatureC.Value:0}°C"
                : "--°C";
            GpuTemperatureBar.Value = snapshot.GpuTemperatureC.HasValue
                ? Math.Clamp(snapshot.GpuTemperatureC.Value, 0, 110)
                : 0;
            GpuTemperatureText.Foreground = snapshot.GpuTemperatureC >= 90
                ? new SolidColorBrush(Color.FromRgb(255, 92, 110))
                : new SolidColorBrush(Color.FromRgb(255, 177, 74));

            GpuLoadText.Text = snapshot.GpuLoadPercent.HasValue
                ? $"{snapshot.GpuLoadPercent.Value:0}%"
                : "--%";
            GpuLoadBar.Value = Math.Clamp(snapshot.GpuLoadPercent.GetValueOrDefault(), 0, 100);

            CpuTemperatureText.Text = snapshot.CpuTemperatureC.HasValue
                ? $"CPU {snapshot.CpuTemperatureC.Value:0}°C"
                : "CPU --°C";

            var details = new List<string>();
            if (snapshot.GpuHotspotC.HasValue)
                details.Add($"HOTSPOT {snapshot.GpuHotspotC.Value:0}°C");
            if (snapshot.GpuCoreClockMhz.HasValue)
                details.Add($"CORE {snapshot.GpuCoreClockMhz.Value:0} MHz");
            if (snapshot.GpuFanPercent.HasValue)
                details.Add($"FAN {snapshot.GpuFanPercent.Value:0}%");

            GpuDetailText.Text = snapshot.GpuTemperatureC.HasValue
                ? (details.Count > 0 ? string.Join("   ·   ", details) : "실시간 GPU 센서 데이터 · 3초 간격 갱신")
                : "온도 센서 미지원 또는 접근 제한 · 일부 장치는 센서 권한/드라이버가 필요합니다.";
        }
        catch (Exception ex)
        {
            if (!isClosing)
            {
                GpuNameText.Text = "GPU SENSOR UNAVAILABLE";
                GpuTemperatureText.Text = "--°C";
                GpuTemperatureBar.Value = 0;
                GpuLoadText.Text = "--%";
                GpuLoadBar.Value = 0;
                GpuDetailText.Text = $"센서 연결을 사용할 수 없습니다. ({ex.GetType().Name})";
            }
        }
        finally
        {
            hardwareReadInProgress = false;
            if (isClosing)
                DisposeHardwareMonitor();
        }
    }

    private void DisposeHardwareMonitor()
    {
        if (hardwareMonitorDisposed)
            return;

        hardwareMonitorDisposed = true;
        try { hardwareMonitor.Dispose(); }
        catch { }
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
            foreach (string link in settings.YouTubeLinks ?? new List<string>())
            {
                if (TryNormalizeYouTubeUrl(link, out var validLink) &&
                    !youtubeLinks.Contains(validLink.ToString(), StringComparer.OrdinalIgnoreCase))
                    youtubeLinks.Add(validLink.ToString());
            }
            if (TryNormalizeYouTubeUrl(settings.YouTubeUrl ?? string.Empty, out var legacyLink) &&
                !youtubeLinks.Contains(legacyLink.ToString(), StringComparer.OrdinalIgnoreCase))
                youtubeLinks.Add(legacyLink.ToString());
            RefreshYouTubeLinks();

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
            settings.YouTubeLinks = youtubeLinks.ToList();
            settings.MusicFiles = tracks.ToList();
            string temporaryPath = settingsPath + ".tmp";
            File.WriteAllText(temporaryPath, JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true }));
            File.Move(temporaryPath, settingsPath, true);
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
        if (NotesStatusText is null)
            return;
        NotesStatusText.Text = "저장 중…";
        notesSaveTimer.Stop();
        notesSaveTimer.Start();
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

    private void RemoveTrack_Click(object sender, RoutedEventArgs e)
    {
        int index = PlaylistList.SelectedIndex;
        if (index < 0 || index >= tracks.Count)
        {
            TrackInfoText.Text = "삭제할 곡을 먼저 선택해 주세요.";
            return;
        }

        bool removingCurrent = index == currentTrackIndex;
        if (removingCurrent)
        {
            Player.Stop();
            Player.Source = null;
            isPlaying = false;
            playWhenOpened = false;
            currentTrackIndex = -1;
        }
        else if (index < currentTrackIndex)
        {
            currentTrackIndex--;
        }

        string removed = Path.GetFileNameWithoutExtension(tracks[index]);
        tracks.RemoveAt(index);
        RefreshPlaylist();
        if (removingCurrent)
        {
            TrackTitleText.Text = "재생할 음악을 추가하세요";
            PlayPauseButton.Content = "▶ PLAY";
            PositionSlider.Value = 0;
            ElapsedText.Text = "00:00";
            DurationText.Text = "00:00";
        }
        TrackInfoText.Text = $"'{removed}' 곡을 재생목록에서 삭제했어요.";
        SaveSettings();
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

    private void RefreshYouTubeLinks()
    {
        YouTubeLinksList.Items.Clear();
        foreach (string link in youtubeLinks)
            YouTubeLinksList.Items.Add(GetYouTubeLinkLabel(link));
    }

    private static string GetYouTubeLinkLabel(string link)
    {
        if (!Uri.TryCreate(link, UriKind.Absolute, out var uri))
            return "YouTube 영상";

        string id = uri.Host.Equals("youtu.be", StringComparison.OrdinalIgnoreCase)
            ? uri.AbsolutePath.Trim('/')
            : string.Empty;

        if (id.Length == 0)
        {
            foreach (string part in uri.Query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
            {
                string[] pair = part.Split('=', 2);
                if (pair.Length == 2 && Uri.UnescapeDataString(pair[0]) == "v")
                {
                    id = Uri.UnescapeDataString(pair[1]);
                    break;
                }
            }
        }

        if (id.Length == 0)
            id = uri.AbsolutePath.Trim('/');
        if (id.Length > 18)
            id = id[..18] + "…";
        return string.IsNullOrWhiteSpace(id) ? "YouTube 영상" : $"YouTube  ·  {id}";
    }

    private void YouTubeLinksList_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        OpenSelectedYouTubeLink();
    }

    private void RemoveYouTubeLink_Click(object sender, RoutedEventArgs e)
    {
        int index = YouTubeLinksList.SelectedIndex;
        if (index < 0 || index >= youtubeLinks.Count)
        {
            FooterStatusText.Text = "삭제할 영상 링크를 먼저 선택해 주세요.";
            return;
        }

        youtubeLinks.RemoveAt(index);
        RefreshYouTubeLinks();
        SaveSettings();
        FooterStatusText.Text = "영상 링크를 목록에서 삭제했어요.";
    }

    private void OpenSelectedYouTubeLink()
    {
        int index = YouTubeLinksList.SelectedIndex;
        if (index >= 0 && index < youtubeLinks.Count)
        {
            OpenExternalUrl(youtubeLinks[index]);
            FooterStatusText.Text = "저장한 YouTube 영상을 브라우저에서 열었어요.";
        }
        else
        {
            ResumeYouTube_Click(this, new RoutedEventArgs());
        }
    }

    private void YouTube_Click(object sender, RoutedEventArgs e) => OpenExternalUrl("https://www.youtube.com/");
    private void YouTubeMusic_Click(object sender, RoutedEventArgs e) => OpenExternalUrl("https://music.youtube.com/");
    private void Browser_Click(object sender, RoutedEventArgs e) => OpenExternalUrl("https://www.google.com/");

    private void SaveYouTubeLink_Click(object sender, RoutedEventArgs e)
    {
        if (!TryGetYouTubeUrl(out var url))
        {
            MessageBox.Show(this, "youtube.com 또는 youtu.be 영상 주소를 입력해 주세요.", "NEXUS",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        YouTubeUrlBox.Text = url.ToString();
        if (!youtubeLinks.Contains(url.ToString(), StringComparer.OrdinalIgnoreCase))
        {
            youtubeLinks.Add(url.ToString());
            if (youtubeLinks.Count > 25)
                youtubeLinks.RemoveAt(0);
        }
        RefreshYouTubeLinks();
        YouTubeLinksList.SelectedIndex = youtubeLinks.Count - 1;
        SaveSettings();
        FooterStatusText.Text = "영상 링크를 이 PC에 저장했어요.";
    }

    private void ResumeYouTube_Click(object sender, RoutedEventArgs e)
    {
        if (YouTubeLinksList.SelectedIndex >= 0 && YouTubeLinksList.SelectedIndex < youtubeLinks.Count)
        {
            OpenSelectedYouTubeLink();
            return;
        }

        if (!TryGetYouTubeUrl(out var url))
        {
            YouTubeHistory_Click(sender, e);
            return;
        }
        OpenExternalUrl(url.ToString());
    }

    private bool TryGetYouTubeUrl(out Uri uri) =>
        TryNormalizeYouTubeUrl(YouTubeUrlBox.Text.Trim(), out uri);

    private static bool TryNormalizeYouTubeUrl(string input, out Uri uri)
    {
        uri = new Uri("https://www.youtube.com/");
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

    private void CommandBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            RunCommand();
            e.Handled = true;
        }
    }

    private void CommandRun_Click(object sender, RoutedEventArgs e) => RunCommand();

    private void CommandHelp_Click(object sender, RoutedEventArgs e)
    {
        MessageBox.Show(this,
            "사용할 수 있는 명령 예시\n\n" +
            "• 유튜브 / 시청 기록\n" +
            "• 유튜브 뮤직\n" +
            "• 음악 재생 / 음악 정지 / 음악 다음 / 음악 이전\n" +
            "• 메모 / 메모장\n" +
            "• 탐색기 / 계산기 / 설정\n" +
            "• 브라우저\n" +
            "• 검색 고양이 사진\n" +
            "• 전체 화면 / 항상 위 / 최소화\n" +
            "• 집중 타이머 시작",
            "NEXUS 빠른 명령", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void RunCommand()
    {
        string command = CommandBox.Text.Trim().ToLowerInvariant();
        if (string.IsNullOrWhiteSpace(command))
            return;

        if (command.StartsWith("검색 ") || command.StartsWith("search "))
        {
            string query = command[(command.IndexOf(' ') + 1)..].Trim();
            if (query.Length > 0)
            {
                OpenExternalUrl("https://www.google.com/search?q=" + Uri.EscapeDataString(query));
                FooterStatusText.Text = $"'{query}' 검색 결과를 브라우저에서 열었어요.";
            }
            return;
        }

        if (command.Contains("유튜브 뮤직") || command.Contains("youtube music"))
            YouTubeMusic_Click(this, new RoutedEventArgs());
        else if (command.Contains("시청 기록") || command.Contains("이어보기") || command.Contains("watch history"))
            YouTubeHistory_Click(this, new RoutedEventArgs());
        else if (command.Contains("유튜브") || command.Contains("youtube"))
            YouTube_Click(this, new RoutedEventArgs());
        else if (command.Contains("음악") || command.Contains("music"))
        {
            if (command.Contains("정지") || command.Contains("멈춤") || command.Contains("pause"))
            {
                if (isPlaying) TogglePlayback();
            }
            else if (command.Contains("다음")) NextTrack_Click(this, new RoutedEventArgs());
            else if (command.Contains("이전")) PreviousTrack_Click(this, new RoutedEventArgs());
            else if (!isPlaying) TogglePlayback();
            FooterStatusText.Text = "음악 플레이어 명령을 실행했어요.";
        }
        else if (command.Contains("메모장") || command.Contains("notepad"))
            Notepad_Click(this, new RoutedEventArgs());
        else if (command.Contains("메모") || command.Contains("note"))
        {
            NotesBox.Focus();
            FooterStatusText.Text = "메모 입력란으로 이동했어요.";
        }
        else if (command.Contains("탐색기") || command.Contains("파일") || command.Contains("explorer"))
            Explorer_Click(this, new RoutedEventArgs());
        else if (command.Contains("계산기") || command.Contains("calculator") || command.Contains("calc"))
            Calculator_Click(this, new RoutedEventArgs());
        else if (command.Contains("설정") || command.Contains("settings"))
            Settings_Click(this, new RoutedEventArgs());
        else if (command.Contains("브라우저") || command.Contains("인터넷") || command.Contains("browser"))
            Browser_Click(this, new RoutedEventArgs());
        else if (command.Contains("전체 화면") || command.Contains("fullscreen"))
            ToggleFullscreen();
        else if (command.Contains("항상 위") || command.Contains("고정"))
            PinOn_Click(this, new RoutedEventArgs());
        else if (command.Contains("최소화") || command.Contains("바탕화면"))
            Minimize_Click(this, new RoutedEventArgs());
        else if (command.Contains("타이머") || command.Contains("집중"))
            FocusStart_Click(this, new RoutedEventArgs());
        else
        {
            FooterStatusText.Text = "명령을 찾지 못했어요. 도움말에서 가능한 명령을 확인해 주세요.";
            return;
        }

        CommandBox.SelectAll();
        CommandBox.Focus();
    }

    private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed && WindowState != WindowState.Maximized)
            DragMove();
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

    private void Background_Click(object sender, RoutedEventArgs e)
    {
        wallpaperDimmed = !wallpaperDimmed;
        WallpaperDimmer.Fill = new SolidColorBrush(
            Color.FromArgb(wallpaperDimmed ? (byte)0x9A : (byte)0x68, 6, 17, 29));
        BackgroundButton.Content = wallpaperDimmed ? "배경 강조" : "배경 어둡게";
        FooterStatusText.Text = wallpaperDimmed
            ? "배경을 어둡게 조정했어요. 패널이 더 잘 보입니다."
            : "사이버펑크 도시 배경을 더 선명하게 표시합니다.";
    }

    private void WallpaperToggle_Click(object sender, RoutedEventArgs e) =>
        SetLiveWallpaper(liveWallpaper?.IsAttached != true, true);

    private void SetLiveWallpaper(bool enabled, bool persist)
    {
        if (enabled)
        {
            if (liveWallpaper?.IsAttached == true)
                return;

            var candidate = new WallpaperWindow();
            try
            {
                candidate.Show();
                if (!candidate.TryAttachToDesktop(out string reason))
                {
                    candidate.Close();
                    settings.LiveWallpaperEnabled = false;
                    WallpaperToggleButton.Content = "라이브 배경 적용";
                    FooterStatusText.Text = "라이브 배경을 연결하지 못했습니다.";
                    SaveSettings();

                    if (persist)
                        MessageBox.Show(this,
                            "Windows 데스크톱 배경 계층에 연결하지 못했습니다.\n\n" + reason +
                            "\n\n일반 전체 화면 창으로 대신 표시하지는 않았습니다.",
                            "NEXUS 라이브 배경", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                liveWallpaper = candidate;
                candidate.Closed += (_, _) =>
                {
                    if (!isClosing)
                    {
                        liveWallpaper = null;
                        settings.LiveWallpaperEnabled = false;
                        WallpaperToggleButton.Content = "라이브 배경 적용";
                        FooterStatusText.Text = "라이브 배경이 중지되었습니다.";
                        SaveSettings();
                    }
                };

                WallpaperToggleButton.Content = "라이브 배경 중지";
                FooterStatusText.Text = "NIGHT CITY LIVE WALLPAPER ACTIVE · 바탕화면 아이콘은 그대로 표시됩니다.";
                settings.LiveWallpaperEnabled = true;
                if (persist)
                    SaveSettings();
            }
            catch (Exception ex)
            {
                try { candidate.Close(); } catch { }
                liveWallpaper = null;
                settings.LiveWallpaperEnabled = false;
                WallpaperToggleButton.Content = "라이브 배경 적용";
                FooterStatusText.Text = "라이브 배경 연결 실패";
                SaveSettings();
                if (persist)
                    MessageBox.Show(this, "라이브 배경을 시작하지 못했습니다.\n" + ex.Message,
                        "NEXUS", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
        else
        {
            var current = liveWallpaper;
            liveWallpaper = null;
            if (current is not null)
                current.Close();

            settings.LiveWallpaperEnabled = false;
            WallpaperToggleButton.Content = "라이브 배경 적용";
            FooterStatusText.Text = "라이브 배경을 중지했습니다.";
            if (persist)
                SaveSettings();
        }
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
        public List<string> YouTubeLinks { get; set; } = new();
        public List<string> MusicFiles { get; set; } = new();
        public bool LiveWallpaperEnabled { get; set; }
    }
}
