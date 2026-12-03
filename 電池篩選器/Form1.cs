using System.Globalization;
using ClosedXML.Excel;

namespace 電池篩選器
{
    public partial class Form1 : Form
    {
        private static readonly KvProfile[] Profiles =
        {
            new() { Kv = 4100, TimeWeight = 0.30, CapacityWeight = 0.20, ResistanceWeight = 0.50 },
            new() { Kv = 5600, TimeWeight = 0.20, CapacityWeight = 0.35, ResistanceWeight = 0.45 },
            new() { Kv = 8500, TimeWeight = 0.50, CapacityWeight = 0.30, ResistanceWeight = 0.20 }
        };

        private readonly bool _isPaidMember;
        private List<Battery> _batteries = new();
        private readonly Dictionary<int, List<BatteryScore>> _scores = new();
        private Dictionary<int, List<BatteryScore>> _matches = new();

        public Form1(bool isPaidMember)
        {
            _isPaidMember = isPaidMember;
            InitializeComponent();
            BuildDashboard();
        }

        private void ImportBatteries()
        {
            using var dialog = new OpenFileDialog
            {
                Title = "選擇電池 Excel",
                Filter = "Excel 活頁簿 (*.xlsx)|*.xlsx"
            };

            if (dialog.ShowDialog(this) != DialogResult.OK)
                return;

            try
            {
                LoadBatteryFile(dialog.FileName);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, $"Excel 匯入失敗：\n{ex.Message}", "匯入失敗",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LoadBatteryFile(string filePath)
        {
            _batteries = ImportExcel(filePath);
            _sourceFile.Text = Path.GetFileName(filePath);
            _sourceFile.AccessibleDescription = filePath;
            InvalidateScores();
            RefreshBatteryGrid();
            Navigate(DashboardPage.Settings);
            if (_batteries.Count == 0)
                SetStatus("這份 Excel 沒有電池資料，請確認第一張工作表。", true);
            else
                CalculateScores();
        }

        private static List<Battery> ImportExcel(string filePath)
        {
            var batteries = new List<Battery>();
            var batteryIds = new HashSet<string>();
            using var workbook = new XLWorkbook(filePath);
            var worksheet = workbook.Worksheet(1);

            foreach (var row in worksheet.RowsUsed().Skip(1))
            {
                var batteryId = row.Cell(1).GetString();
                if (!batteryIds.Add(batteryId))
                    throw new InvalidDataException($"第 {row.RowNumber()} 列的電池編號重複：{batteryId}");

                batteries.Add(new Battery
                {
                    BatteryId = batteryId,
                    OpenDate = row.Cell(2).GetDateTime(),
                    DischargeTime = ReadDischargeTime(row.Cell(3)),
                    CapacityMah = row.Cell(4).GetDouble(),
                    InternalResistance = row.Cell(5).GetDouble()
                });
            }
            return batteries;
        }

        private static TimeSpan ReadDischargeTime(IXLCell cell)
        {
            var value = cell.Value;
            string error = $"第 {cell.Address.RowNumber} 列的放電時間無效。請輸入分:秒（例如 12:34）、Excel 時間或數字分鐘。";
            try
            {
                if (value.IsNumber && value.GetNumber() >= 0)
                    return TimeSpan.FromMinutes(value.GetNumber());

                if ((value.IsTimeSpan || value.IsDateTime) && value.GetUnifiedNumber() >= 0)
                {
                    long ticks = checked((long)Math.Round(value.GetUnifiedNumber() * TimeSpan.TicksPerDay));
                    return TimeSpan.FromTicks(ticks);
                }

                if (value.IsText)
                {
                    string[] parts = value.GetText().Trim().Split(':');
                    if (parts.Length == 2 &&
                        int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out int minutes) &&
                        int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out int seconds) &&
                        seconds < 60)
                    {
                        return TimeSpan.FromSeconds(minutes * 60L + seconds);
                    }
                }
            }
            catch (OverflowException ex)
            {
                throw new InvalidDataException(error, ex);
            }

            throw new InvalidDataException(error);
        }

        private void CalculateScores()
        {
            if (_batteries.Count == 0)
            {
                SetStatus("請先匯入含有電池資料的 Excel。", true);
                return;
            }

            var eligible = _batteries
                .Where(battery => !_freshness.Checked || battery.OpenDate.Date >= _openDate.Value.Date)
                .ToList();
            if (eligible.Count == 0)
            {
                SetStatus("沒有符合開封日期的電池，請調整日期後重新計算。", true);
                return;
            }

            // 各項分數以整份匯入資料的範圍正規化。
            TimeSpan minTime = _batteries.Min(x => x.DischargeTime);
            double timeRangeSeconds = (_batteries.Max(x => x.DischargeTime) - minTime).TotalSeconds;
            double minCapacity = _batteries.Min(x => x.CapacityMah);
            double maxCapacity = _batteries.Max(x => x.CapacityMah);
            double minResistance = _batteries.Min(x => x.InternalResistance);
            double maxResistance = _batteries.Max(x => x.InternalResistance);

            _scores.Clear();
            foreach (var profile in Profiles)
            {
                _scores.Add(profile.Kv, eligible.Select(battery => new BatteryScore
                {
                    type = profile.Kv,
                    Battery = battery,
                    Score = Normalize((battery.DischargeTime - minTime).TotalSeconds, timeRangeSeconds) * profile.TimeWeight
                        + Normalize(battery.CapacityMah - minCapacity, maxCapacity - minCapacity) * profile.CapacityWeight
                        + Normalize(maxResistance - battery.InternalResistance, maxResistance - minResistance) * profile.ResistanceWeight
                }).ToList());
            }

            InvalidateMatches();
            RefreshSummary();
            SetStatus($"已預跑 {eligible.Count:N0} 顆符合條件的電池，共匯入 {_batteries.Count:N0} 顆。");
        }

        private static double Normalize(double difference, double range) =>
            range == 0 ? 0 : difference / range;

        private void PreviewMatches() => CalculateMatches(openResults: true);

        private void CalculateMatches(bool openResults)
        {
            InvalidateMatches();

            if (_scores.Count == 0)
            {
                SetStatus("請先在篩選設定計算匹配率。", true);
                return;
            }

            var order = _priority.Select(input => input.SelectedItem).OfType<int>().ToArray();
            if (order.Distinct().Count() != Profiles.Length)
            {
                Navigate(DashboardPage.Settings);
                SetStatus("三個優先順序的 KV 組別不得重複。", true);
                return;
            }

            var tolerances = new Dictionary<int, double>();
            foreach (var (kv, input) in _tolerances)
            {
                if (!double.TryParse(input.Text, out double value) ||
                    !double.IsFinite(value) || value < 0 || value > 1)
                {
                    Navigate(DashboardPage.Settings);
                    SetStatus($"{kv} KV 的分數容許差請輸入 0 到 1。", true);
                    input.Focus();
                    return;
                }
                tolerances.Add(kv, value);
            }

            var used = new HashSet<string>();
            var matches = new Dictionary<int, List<BatteryScore>>();
            foreach (int kv in order)
            {
                var candidates = _scores[kv].Where(score => !used.Contains(score.Battery.BatteryId)).ToList();
                var selected = GetMatchDetails(candidates, (int)_groupLimit.Value, tolerances[kv]);
                matches.Add(kv, selected);
                used.UnionWith(selected.Select(score => score.Battery.BatteryId));
            }

            _matches = matches;
            RefreshMatches();
            if (openResults)
                Navigate(DashboardPage.Matches);
            SetStatus(used.Count == 0
                ? "沒有符合條件的四顆配組，可調整各 KV 的分數容許差。"
                : $"已配出 {used.Count / 4:N0} 組，共 {used.Count:N0} 顆電池。", used.Count == 0);
        }

        private static List<BatteryScore> GetMatchDetails(
            List<BatteryScore> candidates, int groupLimit, double tolerance)
        {
            const int groupSize = 4;
            var details = new List<BatteryScore>();
            while (candidates.Count >= groupSize && details.Count / groupSize < groupLimit)
            {
                int bestIndex = -1;
                double bestDifference = double.MaxValue;
                double bestAverage = double.MinValue;

                // 依原始資料順序比較相鄰四顆，先取最高平均，再比較分數差。
                for (int i = 0; i <= candidates.Count - groupSize; i++)
                {
                    double min = candidates[i].Score;
                    double max = min;
                    double sum = min;
                    for (int j = 1; j < groupSize; j++)
                    {
                        double score = candidates[i + j].Score;
                        min = Math.Min(min, score);
                        max = Math.Max(max, score);
                        sum += score;
                    }

                    double difference = max - min;
                    double average = sum / groupSize;
                    if (difference <= tolerance &&
                        (average > bestAverage || (average == bestAverage && difference < bestDifference)))
                    {
                        bestIndex = i;
                        bestDifference = difference;
                        bestAverage = average;
                    }
                }

                if (bestIndex < 0)
                    break;

                details.AddRange(candidates.GetRange(bestIndex, groupSize));
                candidates.RemoveRange(bestIndex, groupSize);
            }
            return details;
        }

        private void SaveMatches()
        {
            if (!_isPaidMember)
            {
                SetStatus("Excel 匯出限付費會員使用。", true);
                return;
            }

            if (!_matches.Values.Any(group => group.Count > 0))
            {
                SetStatus("請先產生有電池的配組預覽。", true);
                return;
            }

            using var dialog = new SaveFileDialog
            {
                Title = "匯出配組 Excel",
                Filter = "Excel 活頁簿 (*.xlsx)|*.xlsx",
                DefaultExt = "xlsx",
                FileName = $"電池整理-{DateTime.Now:yyyyMMddHHmmss}.xlsx"
            };
            if (dialog.ShowDialog(this) != DialogResult.OK)
                return;

            try
            {
                File.WriteAllBytes(dialog.FileName, ExportToExcel(_matches[4100], _matches[5600], _matches[8500]));
                SetStatus($"已匯出 {Path.GetFileName(dialog.FileName)}");
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, $"Excel 匯出失敗：\n{ex.Message}", "匯出失敗",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        public byte[] ExportToExcel(
                                       List<BatteryScore> battery4100list,
                                       List<BatteryScore> battery5600list,
                                       List<BatteryScore> battery8500list)

        {
            using var workbook = new XLWorkbook();

            AddWorksheet(workbook, battery4100list, "4100KV");
            AddWorksheet(workbook, battery5600list, "5600KV");
            AddWorksheet(workbook, battery8500list, "8500KV");

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);

            return stream.ToArray();
        }

        protected void AddWorksheet(XLWorkbook workbook,
                                      List<BatteryScore> batteries,
                                      string sheetName)
        {
            var worksheet = workbook.Worksheets.Add(sheetName);

            worksheet.Cell(1, 1).Value = $@"電池編號";
            worksheet.Cell(1, 2).Value = $@"匹配率";
            worksheet.Cell(1, 3).Value = $@"內阻";
            worksheet.Cell(1, 4).Value = $@"容量";
            worksheet.Cell(1, 5).Value = $@"放電時間";
            worksheet.Column(5).Style.NumberFormat.Format = "[m]:ss";
            worksheet.Cell(1, 6).Value = $@"電池組別";

            int groupS = 4;
            int groupSname = 0;

            for (int i = 0; i < batteries.Count; i++)
            {
                var battery = batteries[i];

                if (groupS >= 4)
                {
                    groupSname += 1;
                    // 在每組 4 顆電池之後插入分隔線
                    worksheet.Cell(i + 2, 6).Value = $"-----組別{groupSname}組------";
                    groupS = 0; // 重置計數器
                }

                worksheet.Cell(i + 2, 1).Value = battery.Battery.BatteryId;
                worksheet.Cell(i + 2, 2).Value = battery.Score;
                worksheet.Cell(i + 2, 3).Value = $"{battery.Battery.InternalResistance} Ω";
                worksheet.Cell(i + 2, 4).Value = $"{battery.Battery.CapacityMah} mah";
                worksheet.Cell(i + 2, 5).Value = battery.Battery.DischargeTime;

                groupS += 1;
            }

            worksheet.Columns().AdjustToContents();
        }
    }
}
