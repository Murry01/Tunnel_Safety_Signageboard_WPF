using Microsoft.Data.SqlClient;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace TunnelSafetyDashboardWPF
{
    public partial class MainWindow : Window
    {
        // ───── SensorType codes ─────
        private const int SensorType_Oxygen = 81; // O₂
        private const int SensorType_Methane = 82; // CH₄
        private const int SensorType_HydrogenSulfide = 83; // H₂S
        private const int SensorType_CarbonMonoxide = 84; // CO

        // ───── Target sensor_code → label map ─────
        private const int O2_START_CODE = 82409; // lblOxygenStart
        private const int O2_END_CODE = 82413; // lblOxygenEnd

        private const int CO_START_CODE = 82412; // lblCOStart
        private const int CO_END_CODE = 82416; // lblCOEnd

        private const int H2S_START_CODE = 82411; // lblH2SStart
        private const int H2S_END_CODE = 82415; // lblH2SEnd

        private const int CH4_START_CODE = 82410; // lblMethaneStart
        private const int CH4_END_CODE = 82414; // lblMethaneEnd

        // Remember XAML defaults (fallbacks)
        private readonly string _defO2Start, _defO2End;
        private readonly string _defCOStart, _defCOEnd;
        private readonly string _defH2SStart, _defH2SEnd;
        private readonly string _defCH4Start, _defCH4End;



        // ───── Services & timers ─────
        private readonly AuthService _authService;
        private readonly SensorService _sensorService;
        private readonly DispatcherTimer _sensorTimer = new();
        private bool _hasShownEnvError;

        readonly DispatcherTimer _clientTimer = new() { Interval = TimeSpan.FromSeconds(10) };
        readonly DispatcherTimer _contractorTimer = new() { Interval = TimeSpan.FromSeconds(10) };
        readonly DispatcherTimer _subcontractorTimer = new() { Interval = TimeSpan.FromSeconds(10) };

        private const string _connStr =
           "Server=ebmeng01.iptime.org,2022;" +
           "Database=T_EBMENG;" +
           "User Id=sa;" +
           "Password=Mssql5919@trsadmin;" +
           "Encrypt=True;" +
           "TrustServerCertificate=True;";

        private readonly DispatcherTimer _clockTimer = new();
        private readonly DispatcherTimer _scrollTimer = new();
        private double _scrollX;

        public MainWindow()
        {
            InitializeComponent();

            // Clock
            _clockTimer.Interval = TimeSpan.FromSeconds(1);
            _clockTimer.Tick += (_, __) =>
            {
                var now = DateTime.Now;
                lblDate.Content = now.ToString("M'월/'dd'일'");
                lblTime.Content = now.ToString("HH:mm");
            };
            _clockTimer.Start();

            // Notice scroll
            _scrollTimer.Interval = TimeSpan.FromMilliseconds(20);
            _scrollTimer.Tick += ScrollText;

            Loaded += MainWindow_Loaded;

            BtnMinimize.Click += BtnMinimize_Click;
            BtnClose.Click += BtnClose_Click;

            // Services
            _authService = new AuthService();
            //_sensorService = new SensorService(_authService);
            _sensorService = new SensorService(_authService, _connStr);

            // Env refresh timer
            _sensorTimer.Interval = TimeSpan.FromSeconds(20);
            _sensorTimer.Tick += async (_, __) => await UpdateEnvironmentAsync();
            _sensorTimer.Start();

            // Initial env fetch
            Loaded += async (_, __) =>
            {
                try { await UpdateEnvironmentAsync(); }
                catch (Exception ex)
                {
                    MessageBox.Show($"Failed to fetch sensors:\n{ex.Message}",
                                    "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            };

            // Capture the default label texts from XAML (includes units like "%", "ppm")
            _defO2Start = lblOxygenStart.Content?.ToString() ?? "";
            _defO2End = lblOxygenEnd.Content?.ToString() ?? "";
            _defCOStart = lblCOStart.Content?.ToString() ?? "";
            _defCOEnd = lblCOEnd.Content?.ToString() ?? "";
            _defH2SStart = lblH2SStart.Content?.ToString() ?? "";
            _defH2SEnd = lblH2SEnd.Content?.ToString() ?? "";
            _defCH4Start = lblMethaneStart.Content?.ToString() ?? "";
            _defCH4End = lblMethaneEnd.Content?.ToString() ?? "";


            // Restore saved stuff
            RestoreWorkProgress();
            RestoreNotice();
            RestoreIllumination();

            // People timers
            _clientTimer.Tick += async (_, __) => await RefreshClientsAsync();
            _contractorTimer.Tick += async (_, __) => await RefreshContractorsAsync();
            _subcontractorTimer.Tick += async (_, __) => await RefreshSubcontractorsAsync();

            _clientTimer.Start(); _ = RefreshClientsAsync();
            _contractorTimer.Start(); _ = RefreshContractorsAsync();
            _subcontractorTimer.Start(); _ = RefreshSubcontractorsAsync();
        }

        // ────────────────────────── Restore methods ──────────────────────────
        private void RestoreWorkProgress()
        {
            var last = SettingsService.Load<WorkProgressSettings>("workprogress.json");
            if (last == null) return;

            lblTotalLength.Content = $"{last.TotalLength} m";
            lblWorkedLength.Content = $"{last.WorkedLength} m";
            circularProgress.Value = last.TotalLength > 0
                ? (int)Math.Round(last.WorkedLength / last.TotalLength * 100, MidpointRounding.AwayFromZero)
                : 0;
        }

        private void RestoreNotice()
        {
            var n = SettingsService.Load<NoticeSettings>("notice.json");
            if (n != null) lblscrolling.Text = n.NoticeText;
        }

        private void RestoreIllumination()
        {
            var illum = SettingsService.Load<IlluminationSettings>("illumination.json");
            if (illum == null) return;

            lblAreaLux1.Content = illum.Area1;
            lblAreaLux2.Content = illum.Area2;
            lblAreaLux3.Content = illum.Area3;
        }

        // ────────────────────────── Loaded ──────────────────────────
        private void MainWindow_Loaded(object? sender, RoutedEventArgs e)
        {
            // Restore work items
            var wc = SettingsService.Load<WorkContentsSettings>("workcontents.json");
            if (wc != null)
            {
                listBoxWorkStart.Items.Clear();
                foreach (var it in wc.StartItems)
                    listBoxWorkStart.Items.Add(it);

                listBoxWorkEnd.Items.Clear();
                foreach (var it in wc.EndItems)
                    listBoxWorkEnd.Items.Add(it);
            }

            UpdateLayout();
            InitializeScrollPosition();
            _scrollTimer.Start();
        }

        // ────────────────────────── Notice scroll ──────────────────────────
        private void InitializeScrollPosition()
        {
            lblscrolling.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            _scrollX = scrollHost.ActualWidth;
            scrollTransform.X = _scrollX;
        }

        private void ScrollText(object? sender, EventArgs e)
        {
            _scrollX -= 2;
            scrollTransform.X = _scrollX;

            if (_scrollX < -lblscrolling.ActualWidth)
                InitializeScrollPosition();
        }

        // ────────────────────────── Buttons ──────────────────────────
        private void BtnMinimize_Click(object? sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
        private void BtnClose_Click(object? sender, RoutedEventArgs e) => Close();

        private void BtnCurrentProgress_Click(object? sender, RoutedEventArgs e)
        {
            var dlg = new WorkProgressWindow { Owner = this };
            if (dlg.ShowDialog() != true) return;

            lblTotalLength.Content = $"{dlg.TotalLength} m";
            lblWorkedLength.Content = $"{dlg.WorkedLength} m";
            circularProgress.Value = dlg.WorkPercentage;

            try
            {
                SaveProgressToCsv(dlg.TotalLength, dlg.WorkedLength, dlg.WorkPercentage);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"현재공정률 저장 중 오류가 발생했습니다:\n{ex.Message}",
                                "오류", MessageBoxButton.OK, MessageBoxImage.Error);
            }

            SettingsService.Save("workprogress.json", new WorkProgressSettings
            {
                TotalLength = dlg.TotalLength,
                WorkedLength = dlg.WorkedLength
            });
        }

        private void BtnWorkContents_Click(object? sender, RoutedEventArgs e)
        {
            var dlg = new WorkWindow { Owner = this };
            if (dlg.ShowDialog() != true) return;

            listBoxWorkStart.Items.Clear();
            foreach (var item in dlg.StartItems)
                listBoxWorkStart.Items.Add(item);

            listBoxWorkEnd.Items.Clear();
            foreach (var item in dlg.EndItems)
                listBoxWorkEnd.Items.Add(item);

            try
            {
                SaveWorkContentsToCsv(dlg.StartItems, dlg.EndItems);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"작업 내용 저장 중 오류가 발생했습니다:\n{ex.Message}",
                                "오류", MessageBoxButton.OK, MessageBoxImage.Error);
            }

            SettingsService.Save("workcontents.json", new WorkContentsSettings
            {
                StartItems = dlg.StartItems,
                EndItems = dlg.EndItems
            });
        }

        private void BtnNotice_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new NoticeWindow { Owner = this };
            if (dlg.ShowDialog() != true) return;

            string notice = dlg.NoticeText;
            lblscrolling.Text = notice;

            try
            {
                SaveNoticeToCsv(notice);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"공지 저장 중 오류가 발생했습니다:\n{ex.Message}",
                                "오류", MessageBoxButton.OK, MessageBoxImage.Error);
            }

            SettingsService.Save("notice.json", new NoticeSettings { NoticeText = notice });
            InitializeScrollPosition();
        }

        private void BtnIlluminationStatus_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new IlluminationWindow { Owner = this };
            if (dlg.ShowDialog() != true) return;

            lblAreaLux1.Content = dlg.LuxArea1Text + " Lux";
            lblAreaLux2.Content = dlg.LuxArea2Text + " Lux";
            lblAreaLux3.Content = dlg.LuxArea3Text + " Lux";

            try
            {
                SaveIlluminationToCsv(dlg.LuxArea1Text, dlg.LuxArea2Text, dlg.LuxArea3Text);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"조도 현황 저장 중 오류가 발생했습니다:\n{ex.Message}",
                                "오류", MessageBoxButton.OK, MessageBoxImage.Error);
            }

            SettingsService.Save("illumination.json", new IlluminationSettings
            {
                Area1 = dlg.LuxArea1Text,
                Area2 = dlg.LuxArea2Text,
                Area3 = dlg.LuxArea3Text
            });
        }

        // ────────────────────────── CSV helpers ──────────────────────────
        private static void SaveProgressToCsv(double totalLength, double workedLength, int percent)
        {
            string desktop = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
            string baseDir = Path.Combine(desktop, "TunnelSafetyDashboardWPF", "Progress");
            Directory.CreateDirectory(baseDir);

            string fileName = $"Progress_{DateTime.Now:yyyy-MM-dd}.csv";
            string filePath = Path.Combine(baseDir, fileName);

            bool isNew = !File.Exists(filePath);
            using var sw = new StreamWriter(filePath, append: true, encoding: new UTF8Encoding(true));
            if (isNew) sw.WriteLine("타임스탬프,총연장(m),작업연장(m),공정률(%)");

            string ts = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            sw.WriteLine($"\"{ts}\",\"{totalLength}\",\"{workedLength}\",\"{percent}\"");
        }

        private static void SaveWorkContentsToCsv(List<string> startItems, List<string> endItems)
        {
            string desktop = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
            string baseDir = Path.Combine(desktop, "TunnelSafetyDashboardWPF", "WorkContents");
            Directory.CreateDirectory(baseDir);

            string fileName = $"WorkContents_{DateTime.Now:yyyy-MM-dd}.csv";
            string filePath = Path.Combine(baseDir, fileName);

            bool isNew = !File.Exists(filePath);
            using var sw = new StreamWriter(filePath, append: true, encoding: new UTF8Encoding(true));
            if (isNew) sw.WriteLine("타임스탬프,시점측,종점측");

            string ts = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            int maxCount = Math.Max(startItems.Count, endItems.Count);
            for (int i = 0; i < maxCount; i++)
            {
                string s = i < startItems.Count ? startItems[i].Replace("\"", "\"\"") : "";
                string e = i < endItems.Count ? endItems[i].Replace("\"", "\"\"") : "";
                sw.WriteLine($"\"{ts}\",\"{s}\",\"{e}\"");
            }
        }

        private static void SaveNoticeToCsv(string noticeText)
        {
            string desktop = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
            string baseDir = Path.Combine(desktop, "TunnelSafetyDashboardWPF", "Notices");
            Directory.CreateDirectory(baseDir);

            string fileName = $"Notices_{DateTime.Now:yyyy-MM-dd}.csv";
            string filePath = Path.Combine(baseDir, fileName);

            bool isNew = !File.Exists(filePath);
            using var sw = new StreamWriter(filePath, append: true, encoding: new UTF8Encoding(true));
            if (isNew) sw.WriteLine("타임스탬프,공지사항");

            string ts = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            string escaped = noticeText.Replace("\"", "\"\"");
            sw.WriteLine($"\"{ts}\",\"{escaped}\"");
        }

        private static void SaveIlluminationToCsv(string area1, string area2, string area3)
        {
            string desktop = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
            string baseDir = Path.Combine(desktop, "TunnelSafetyDashboardWPF", "Illumination");
            Directory.CreateDirectory(baseDir);

            string fileName = $"Illumination_{DateTime.Now:yyyy-MM-dd}.csv";
            string filePath = Path.Combine(baseDir, fileName);

            bool isNew = !File.Exists(filePath);
            using var sw = new StreamWriter(filePath, append: true, encoding: new UTF8Encoding(true));
            if (isNew) sw.WriteLine("타임스탬프,막장구간(Lux),터널중간(Lux),터널입·출구(Lux)");

            string ts = DateTime.Now.ToString("yyyy-MM-dd");
            sw.WriteLine($"\"{ts}\",\"{area1}\",\"{area2}\",\"{area3}\"");
        }



        // ────────────────────────── ENV UPDATE (DB → show value; else revert to XAML default) ──────────────────────────
        private async Task UpdateEnvironmentAsync()
        {
            try
            {
                int[] codes =
                [
            O2_START_CODE, O2_END_CODE,
            CO_START_CODE, CO_END_CODE,
            H2S_START_CODE, H2S_END_CODE,
            CH4_START_CODE, CH4_END_CODE
        ];

                var dict = await _sensorService.GetLatestBySensorCodesAsync(codes);

                // helper: set label if we have a usable value; otherwise keep/restore default
                void SetValueOrDefault(Label label, int code, string unit, string defaultText)
                {
                    if (dict.TryGetValue(code, out var row))
                    {
                        string? val = row.ValueNumeric.HasValue
                                      ? row.ValueNumeric.Value.ToString("0.#")
                                      : row.ValueRaw?.Trim();

                        if (!string.IsNullOrEmpty(val))
                        {
                            label.Content = val + unit;
                            return;
                        }
                    }

                    // No data or empty value → revert to the original XAML default
                    label.Content = defaultText;
                }

                Dispatcher.Invoke(() =>
                {
                    // O2 (%)
                    SetValueOrDefault(lblOxygenStart, O2_START_CODE, " %", _defO2Start);
                    SetValueOrDefault(lblOxygenEnd, O2_END_CODE, " %", _defO2End);

                    // CO (ppm)
                    SetValueOrDefault(lblCOStart, CO_START_CODE, " ppm", _defCOStart);
                    SetValueOrDefault(lblCOEnd, CO_END_CODE, " ppm", _defCOEnd);

                    // H2S (ppm)
                    SetValueOrDefault(lblH2SStart, H2S_START_CODE, " ppm", _defH2SStart);
                    SetValueOrDefault(lblH2SEnd, H2S_END_CODE, " ppm", _defH2SEnd);

                    // CH4 (%)
                    SetValueOrDefault(lblMethaneStart, CH4_START_CODE, " %", _defCH4Start);
                    SetValueOrDefault(lblMethaneEnd, CH4_END_CODE, " %", _defCH4End);
                });
            }
            catch (Exception)
            {
                // Timeout/DB error → put every label back to its XAML default.
                Dispatcher.Invoke(() =>
                {
                    lblOxygenStart.Content = _defO2Start;
                    lblOxygenEnd.Content = _defO2End;
                    lblCOStart.Content = _defCOStart;
                    lblCOEnd.Content = _defCOEnd;
                    lblH2SStart.Content = _defH2SStart;
                    lblH2SEnd.Content = _defH2SEnd;
                    lblMethaneStart.Content = _defCH4Start;
                    lblMethaneEnd.Content = _defCH4End;
                });

                // (Optional) keep your existing message-box-once logic if you want
                if (!_hasShownEnvError)
                {
                    _hasShownEnvError = true;
                    Dispatcher.Invoke(() =>
                        MessageBox.Show("센서 데이터를 불러오지 못했습니다. 기본 표시값으로 복구했습니다.",
                                        "알림", MessageBoxButton.OK, MessageBoxImage.Information));
                }
            }
        }




        // 1) 발주처 및 외부인사 (“감리단”)


        private async Task RefreshClientsAsync()
        {
            var names = new List<string>();
            try
            {
                using var conn = new SqlConnection(_connStr);
                await conn.OpenAsync();
                using var cmd = conn.CreateCommand();

                cmd.CommandText = @"
WITH x AS (
  SELECT BeaconId, BeaconName, LastSeen,
         ROW_NUMBER() OVER (PARTITION BY BeaconId ORDER BY LastSeen DESC) rn
  FROM dbo.vw_BCStatus
  WHERE CurrentScan LIKE N'%경사갱 #1%'
    AND Status = N'Inside'
    AND CorpName = N'감리단'
)
SELECT BeaconName
FROM x
WHERE rn = 1
ORDER BY LastSeen DESC;";

                using var rdr = await cmd.ExecuteReaderAsync();
                while (await rdr.ReadAsync())
                    names.Add(rdr.GetString(0));
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"RefreshClientsAsync failed: {ex}");
                return;
            }

            ugClients.Children.Clear();
            foreach (var n in names)
            {
                ugClients.Children.Add(new Label
                {
                    Content = n,
                    FontSize = 35,
                    Foreground = Brushes.Black,
                    HorizontalContentAlignment = HorizontalAlignment.Center
                });
            }
            lblClientCount.Content = $"({names.Count})";
        }

        // 2) 시공사 (쌍용건설 (주))

        private async Task RefreshContractorsAsync()
        {
            var names = new List<string>();
            try
            {
                using var conn = new SqlConnection(_connStr);
                await conn.OpenAsync();
                using var cmd = conn.CreateCommand();

                // Added the missing ')' after the WHERE clause
                cmd.CommandText = @"
WITH x AS (
  SELECT BeaconId, BeaconName, LastSeen,
         ROW_NUMBER() OVER (PARTITION BY BeaconId ORDER BY LastSeen DESC) rn
  FROM dbo.vw_BCStatus
  WHERE CurrentScan LIKE N'%경사갱 #1%'
    AND Status = N'Inside'
    AND CorpName = N'쌍용건설㈜'
)
SELECT BeaconName
FROM x
WHERE rn = 1
ORDER BY LastSeen DESC;";

                using var rdr = await cmd.ExecuteReaderAsync();
                while (await rdr.ReadAsync())
                    names.Add(rdr.GetString(0));
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"RefreshContractorsAsync failed: {ex}");
                return;
            }

            // This UI update code will now execute correctly
            ugContractors.Children.Clear();
            foreach (var n in names)
            {
                ugContractors.Children.Add(new Label
                {
                    Content = n,
                    FontSize = 35,
                    Foreground = Brushes.Black,
                    HorizontalContentAlignment = HorizontalAlignment.Center
                });
            }
            lblContractorCount.Content = $"({names.Count})";
        }


        // 3) 협력업체 ((주) 서진산업개발)

        private async Task RefreshSubcontractorsAsync()
        {
            var names = new List<string>();
            try
            {
                using var conn = new SqlConnection(_connStr);
                await conn.OpenAsync();
                using var cmd = conn.CreateCommand();

                cmd.CommandText = @"
WITH x AS (
  SELECT BeaconId, BeaconName, LastSeen,
         ROW_NUMBER() OVER (PARTITION BY BeaconId ORDER BY LastSeen DESC) rn
  FROM dbo.vw_BCStatus
  WHERE CurrentScan LIKE N'%경사갱 #1%'
    AND Status = N'Inside'
    AND (CorpName = N'㈜서진산업개발' OR CorpName = N'서진산업개발(주)')
)
SELECT BeaconName
FROM x
WHERE rn = 1
ORDER BY LastSeen DESC;";

                using var rdr = await cmd.ExecuteReaderAsync();
                while (await rdr.ReadAsync())
                    names.Add(rdr.GetString(0));
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"RefreshSubcontractorsAsync failed: {ex}");
                return;
            }

            ugSubcontractors.Children.Clear();
            foreach (var n in names)
            {
                ugSubcontractors.Children.Add(new Label
                {
                    Content = n,
                    FontSize = 35,
                    Foreground = Brushes.Black,
                    HorizontalContentAlignment = HorizontalAlignment.Center
                });
            }
            lblSubcontractorCount.Content = $"({names.Count})";
        }



    }
}

