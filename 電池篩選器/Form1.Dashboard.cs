using System.Drawing.Drawing2D;

namespace 電池篩選器
{
    public partial class Form1
    {
        private enum DashboardPage { Overview, Batteries, Settings, Matches }

        private static readonly Color Canvas = Color.FromArgb(245, 247, 251);
        private static readonly Color Paper = Color.White;
        private static readonly Color Ink = Color.FromArgb(21, 33, 54);
        private static readonly Color Muted = Color.FromArgb(88, 105, 129);
        private static readonly Color Line = Color.FromArgb(225, 232, 241);
        private static readonly Color Blue = Color.FromArgb(28, 92, 223);
        private static readonly Color PaleBlue = Color.FromArgb(234, 242, 255);
        private static readonly Color Green = Color.FromArgb(14, 109, 80);
        private static readonly Color Orange = Color.FromArgb(151, 73, 15);
        private static readonly Font UiFont = new("Microsoft JhengHei UI", 10F);
        private static readonly Font SmallFont = new("Microsoft JhengHei UI", 9F);
        private static readonly Font StrongFont = new("Microsoft JhengHei UI", 10F, FontStyle.Bold);
        private static readonly Font SectionFont = new("Microsoft JhengHei UI", 12F, FontStyle.Bold);
        private static readonly Font TitleFont = new("Microsoft JhengHei UI", 23F, FontStyle.Bold);
        private static readonly Font NumberFont = new("Segoe UI", 22F, FontStyle.Bold);
        private static readonly Font IconFont = new("Segoe MDL2 Assets", 17F);

        private readonly Dictionary<DashboardPage, (Panel View, Button Nav)> _pages = new();
        private readonly Dictionary<int, TextBox> _tolerances = new();
        private readonly Dictionary<int, (Label Range, ComboBox Scores, Label Count)> _settingsKv = new();
        private readonly Button _showMatches = MakeButton("查看配組明細");
        private readonly ComboBox[] _priority = new ComboBox[3];
        private readonly CheckBox _freshness = new() { Text = "依開封日期篩選", AutoSize = true };
        private readonly DateTimePicker _openDate = new()
        {
            Format = DateTimePickerFormat.Custom,
            CustomFormat = "yyyy/MM/dd",
            Enabled = false
        };
        private readonly NumericUpDown _groupLimit = new() { Minimum = 1, Maximum = 20, Value = 1 };
        private readonly Label _sourceFile = MakeLabel("尚未匯入檔案", StrongFont, Ink);
        private readonly Label _headline = MakeLabel("", TitleFont, Ink);
        private readonly Label _description = MakeLabel("", UiFont, Muted);
        private readonly Label _status = MakeLabel("請匯入電池 Excel 開始。", SmallFont, Muted);
        private readonly Label _batteryCount = MakeLabel("0", NumberFont, Blue);
        private readonly Label _eligibleCount = MakeLabel("—", NumberFont, Ink);
        private readonly Label _highestScore = MakeLabel("—", NumberFont, Ink);
        private readonly Label _scoreCaption = MakeLabel("", SmallFont, Muted);
        private readonly Label _batteryCaption = MakeLabel("", SmallFont, Muted);
        private readonly Label _matchCaption = MakeLabel("", SmallFont, Muted);
        private readonly DataGridView _summaryGrid = MakeGrid();
        private readonly DataGridView _batteryGrid = MakeGrid();
        private readonly DataGridView _scoreGrid = MakeGrid();
        private readonly DataGridView _matchGrid = MakeGrid();
        private readonly ScoreChart _averageChart = new(false);
        private readonly ScoreChart _rangeChart = new(true);
        private readonly Button _exportButton = MakeButton("匯出 Excel");
        private readonly Button _overviewAction = MakeButton("篩選設定");

        private void BuildDashboard()
        {
            SuspendLayout();
            Font = UiFont;
            BackColor = Canvas;

            var shell = Columns(206, -100);
            shell.Dock = DockStyle.Fill;
            Controls.Add(shell);

            var sidebar = Stack();
            sidebar.Dock = DockStyle.Fill;
            sidebar.BackColor = Paper;
            sidebar.Padding = new Padding(14, 20, 14, 12);
            shell.Controls.Add(sidebar, 0, 0);

            var brand = Columns(44, -100);
            brand.Dock = DockStyle.Fill;
            var mark = MakeLabel("\uE945", IconFont, Color.White, ContentAlignment.MiddleCenter);
            mark.BackColor = Blue;
            mark.Margin = new Padding(0, 6, 6, 6);
            brand.Controls.Add(mark, 0, 0);
            var brandText = Stack();
            brandText.Dock = DockStyle.Fill;
            AddRow(brandText, MakeLabel("電池篩選器", SectionFont, Ink), 26);
            AddRow(brandText, MakeLabel("Battery Analyst", SmallFont, Muted), 20);
            brand.Controls.Add(brandText, 1, 0);
            AddRow(sidebar, brand, 48, new Padding(5, 0, 0, 0));
            AddRow(sidebar, MakeLabel("工作區", SmallFont, Muted), 25, new Padding(9, 26, 0, 4));

            var workspace = Stack();
            workspace.Dock = DockStyle.Fill;
            workspace.Padding = new Padding(24, 18, 24, 0);
            workspace.Paint += (_, e) => e.Graphics.DrawLine(SystemPens.ControlLight, 0, 0, 0, workspace.Height);
            shell.Controls.Add(workspace, 1, 0);

            var header = Columns(-100, 244);
            var heading = Stack();
            heading.Dock = DockStyle.Fill;
            AddRow(heading, _headline, 44);
            AddRow(heading, _description, 27);
            header.Controls.Add(heading, 0, 0);

            var actions = Columns(-50, -50);
            actions.Dock = DockStyle.Fill;
            actions.Padding = new Padding(0, 8, 0, 25);
            var import = MakeButton("匯入 Excel", true);
            import.Click += (_, _) => ImportBatteries();
            import.Margin = new Padding(0, 4, 9, 0);
            _exportButton.Margin = new Padding(0, 4, 0, 0);
            _exportButton.Click += (_, _) =>
            {
                Navigate(DashboardPage.Matches);
                SaveMatches();
            };
            actions.Controls.Add(import, 0, 0);
            actions.Controls.Add(_exportButton, 1, 0);
            header.Controls.Add(actions, 1, 0);
            AddRow(workspace, header, 72);

            var body = new Panel { Dock = DockStyle.Fill, Margin = Padding.Empty };
            workspace.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            workspace.Controls.Add(body, 0, workspace.RowCount++);

            _status.AccessibleRole = AccessibleRole.StatusBar;
            _status.AutoEllipsis = true;
            AddRow(workspace, _status, 35);

            AddPage(DashboardPage.Overview, "▦   KV 分析", BuildOverview(), sidebar, body);
            AddPage(DashboardPage.Batteries, "≡   電池明細", BuildBatteryPage(), sidebar, body);
            AddPage(DashboardPage.Settings, "⚙   篩選設定", BuildSettingsPage(), sidebar, body);
            AddPage(DashboardPage.Matches, "◈   配組結果", BuildMatchesPage(), sidebar, body);

            sidebar.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            sidebar.RowCount++;
            AddRow(sidebar, MakeLabel(_isPaidMember ? "付費會員 · 可匯出" : "一般會員", SmallFont, Muted),
                35, new Padding(9, 0, 0, 0));

            _freshness.CheckedChanged += (_, _) =>
            {
                _openDate.Enabled = _freshness.Checked;
                InvalidateScores();
            };
            _openDate.ValueChanged += (_, _) => InvalidateScores();
            _groupLimit.ValueChanged += (_, _) => InvalidateMatches();
            foreach (var input in _priority)
                input.SelectedIndexChanged += (_, _) => InvalidateMatches();
            foreach (var input in _tolerances.Values)
                input.TextChanged += (_, _) => InvalidateMatches();

            RefreshBatteryGrid();
            RefreshSummary();
            RefreshMatches();
            Navigate(DashboardPage.Overview);
            SetStatus("請匯入電池 Excel 開始。");
            ResumeLayout(true);
        }

        private void AddPage(DashboardPage page, string title, TableLayoutPanel layout, TableLayoutPanel sidebar, Panel body)
        {
            var nav = MakeButton(title);
            nav.TextAlign = ContentAlignment.MiddleLeft;
            nav.Padding = new Padding(10, 0, 0, 0);
            nav.FlatAppearance.BorderSize = 0;
            nav.Click += (_, _) => Navigate(page);
            AddRow(sidebar, nav, 42, new Padding(0, 0, 0, 5));

            var view = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Visible = false };
            layout.Dock = DockStyle.Top;
            layout.AutoSize = true;
            layout.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            view.Controls.Add(layout);
            body.Controls.Add(view);
            _pages.Add(page, (view, nav));
        }

        private void Navigate(DashboardPage page)
        {
            foreach (var (key, (view, nav)) in _pages)
            {
                bool active = key == page;
                view.Visible = active;
                nav.BackColor = active ? PaleBlue : Paper;
                nav.ForeColor = active ? Blue : Ink;
            }
            (_headline.Text, _description.Text) = page switch
            {
                DashboardPage.Overview => ("KV 分析", "比較各 KV 組別的匹配率，選擇組別可查看單顆電池分數。"),
                DashboardPage.Batteries => ("電池明細", "查看從 Excel 第一張工作表讀取的電池資料。"),
                DashboardPage.Settings => ("篩選設定", "查看預跑分數，設定各 KV 的容許差，再試算能配出的組數。"),
                _ => ("配組結果", "預覽每組四顆電池與其匹配率，再匯出 Excel。")
            };
            SetStatus("");
        }

        private TableLayoutPanel BuildOverview()
        {
            var page = Stack();
            var metrics = Columns(-100, -100, -100);
            metrics.Controls.Add(Metric("已匯入電池", _batteryCount, "顆", new Padding(0, 0, 7, 0)), 0, 0);
            metrics.Controls.Add(Metric("符合篩選條件", _eligibleCount, "顆", new Padding(7, 0, 7, 0)), 1, 0);
            metrics.Controls.Add(Metric("最高匹配率", _highestScore, "", new Padding(7, 0, 0, 0)), 2, 0);
            AddRow(page, metrics, 99, new Padding(0, 0, 0, 14));

            _overviewAction.Click += (_, _) =>
            {
                if (_scores.Count == 0)
                    Navigate(DashboardPage.Settings);
                else
                    PreviewMatches();
            };
            var summary = Card("KV 組別", _overviewAction);
            AddColumns(_summaryGrid, ("KV 組別", 98), ("電池數", 76),
                ("平均匹配率", 106), ("最高匹配率", 106), ("最低匹配率", 106), ("計算狀態", 112));
            _summaryGrid.Columns[0].DefaultCellStyle.ForeColor = Blue;
            _summaryGrid.Columns[0].DefaultCellStyle.Font = StrongFont;
            _summaryGrid.CurrentCellChanged += (_, _) => RefreshScoreGrid();
            AddRow(summary, _summaryGrid, 137);
            AddRow(summary, MakeLabel("點選組別可在下方查看明細。", SmallFont, Muted), 25);
            AddRow(page, summary, 220, new Padding(0, 0, 0, 14));

            var charts = Columns(-50, -50);
            var averageCard = Card("各 KV 平均匹配率");
            AddRow(averageCard, _averageChart, 162);
            averageCard.Margin = new Padding(0, 0, 7, 0);
            charts.Controls.Add(averageCard, 0, 0);
            var rangeCard = Card("各 KV 最高與最低匹配率");
            AddRow(rangeCard, _rangeChart, 162);
            rangeCard.Margin = new Padding(7, 0, 0, 0);
            charts.Controls.Add(rangeCard, 1, 0);
            AddRow(page, charts, 218, new Padding(0, 0, 0, 14));

            var detail = Card("單顆電池分數");
            AddRow(detail, _scoreCaption, 27);
            AddColumns(_scoreGrid, ("電池編號", 120), ("匹配率", 78), ("開封日期", 90),
                ("放電時間（分:秒）", 125), ("容量（mAh）", 100), ("內阻（Ω）", 90));
            AddRow(detail, _scoreGrid, 242);
            AddRow(page, detail, 319, new Padding(0, 0, 0, 10));
            return page;
        }

        private TableLayoutPanel BuildBatteryPage()
        {
            var page = Stack();
            var card = Card("匯入資料", "篩選設定", () => Navigate(DashboardPage.Settings));
            _sourceFile.AutoEllipsis = true;
            AddRow(card, _sourceFile, 26);
            AddRow(card, _batteryCaption, 27);
            AddColumns(_batteryGrid, ("電池編號", 130), ("開封日期", 100),
                ("放電時間（分:秒）", 125), ("容量（mAh）", 100), ("內阻（Ω）", 90));
            AddRow(card, _batteryGrid, 416);
            AddRow(page, card, 520);
            return page;
        }

        private TableLayoutPanel BuildSettingsPage()
        {
            var page = Stack();
            var filters = Card("電池範圍", "重新預跑", CalculateScores);
            AddRow(filters, MakeLabel("匯入後會自動預跑三種 KV。變更開封日期條件後，請重新預跑。", SmallFont, Muted), 28);
            var dateFields = Columns(178, 160, -100);
            _freshness.Anchor = AnchorStyles.Left;
            _openDate.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            _openDate.AccessibleName = "最早開封日期";
            dateFields.Controls.Add(_freshness, 0, 0);
            dateFields.Controls.Add(_openDate, 1, 0);
            AddRow(filters, dateFields, 39);
            AddRow(page, filters, 124, new Padding(0, 0, 0, 14));

            var settings = Card("配組條件", "試算配組", () => CalculateMatches(openResults: false), true);
            AddRow(settings, MakeLabel("依序配組，每組固定四顆，同一顆電池只會使用一次。", SmallFont, Muted), 27);
            var priorityFields = Columns(-100, -100, -100);
            string[] labels = { "第一優先", "第二優先", "第三優先" };
            for (int i = 0; i < _priority.Length; i++)
            {
                var input = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, FormattingEnabled = true };
                input.Format += (_, e) => e.Value = $"{e.ListItem} KV";
                input.Items.AddRange(Profiles.Select(profile => (object)profile.Kv).ToArray());
                input.SelectedIndex = i;
                _priority[i] = input;
                priorityFields.Controls.Add(Field(labels[i], input), i, 0);
            }
            AddRow(settings, priorityFields, 58, new Padding(0, 6, 0, 9));

            AddRow(settings, MakeLabel("容許差是四顆電池中最高與最低分數的最大差距，例如 0.05。", SmallFont, Muted), 27);
            var kvFields = Columns(-100, -100, -100);
            for (int i = 0; i < Profiles.Length; i++)
            {
                int kv = Profiles[i].Kv;
                var input = new TextBox { Text = "0", BorderStyle = BorderStyle.FixedSingle };
                var range = MakeLabel("尚未預跑", SmallFont, Muted);
                var count = MakeLabel("配組數待試算", StrongFont, Muted);
                var scores = new ComboBox
                {
                    DropDownStyle = ComboBoxStyle.DropDownList,
                    MaxDropDownItems = 12
                };
                _settingsKv.Add(kv, (range, scores, count));
                _tolerances.Add(kv, input);

                var kvCard = Card($"{kv} KV");
                kvCard.Margin = new Padding(0, 0, i == Profiles.Length - 1 ? 0 : 9, 0);
                AddRow(kvCard, range, 24);
                AddRow(kvCard, Field("單顆分數 · 由高到低", scores), 53);
                AddRow(kvCard, Field("分數容許差（0–1）", input), 53);
                AddRow(kvCard, count, 25);
                kvFields.Controls.Add(kvCard, i, 0);
            }
            AddRow(settings, kvFields, 213);
            var limitRow = Columns(158, -100, 138);
            limitRow.Controls.Add(Field("每個 KV 最多組數", _groupLimit), 0, 0);
            _showMatches.Margin = new Padding(0, 15, 0, 4);
            _showMatches.Click += (_, _) => Navigate(DashboardPage.Matches);
            limitRow.Controls.Add(_showMatches, 2, 0);
            AddRow(settings, limitRow, 58, new Padding(0, 11, 0, 0));
            AddRow(page, settings, 470);
            return page;
        }

        private TableLayoutPanel BuildMatchesPage()
        {
            var page = Stack();
            var card = Card("已配組電池", "重新預覽", PreviewMatches);
            AddRow(card, _matchCaption, 27);
            AddColumns(_matchGrid, ("KV 組別", 90), ("配組", 65), ("電池編號", 110),
                ("匹配率", 75), ("放電時間（分:秒）", 125), ("容量（mAh）", 100), ("內阻（Ω）", 85));
            AddRow(card, _matchGrid, 423);
            AddRow(page, card, 504);
            return page;
        }

        private void InvalidateScores()
        {
            _scores.Clear();
            InvalidateMatches();
            RefreshSummary();
        }

        private void InvalidateMatches()
        {
            _matches.Clear();
            RefreshMatches();
        }

        private void RefreshSummary()
        {
            int? selectedKv = _summaryGrid.CurrentRow?.Tag as int?;
            _summaryGrid.Rows.Clear();
            var chartValues = new List<ScoreChart.Value>();
            foreach (var profile in Profiles)
            {
                object[] cells = { $"{profile.Kv} KV", "—", "—", "—", "—", "待計算" };
                bool calculated = _scores.TryGetValue(profile.Kv, out var scores);
                if (scores != null)
                {
                    double average = scores.Average(score => score.Score);
                    double high = scores.Max(score => score.Score);
                    double low = scores.Min(score => score.Score);
                    cells = new object[] { $"{profile.Kv} KV", scores.Count, average.ToString("F4"),
                        high.ToString("F4"), low.ToString("F4"), "已計算" };
                    chartValues.Add(new ScoreChart.Value($"{profile.Kv} KV", average, low, high));
                }
                var row = _summaryGrid.Rows[_summaryGrid.Rows.Add(cells)];
                row.Tag = profile.Kv;
                row.Cells[5].Style.ForeColor = calculated ? Green : Muted;
                row.Cells[5].Style.BackColor = calculated ? Color.FromArgb(234, 247, 241) : Canvas;
                if (profile.Kv == selectedKv)
                    _summaryGrid.CurrentCell = row.Cells[0];

                var (range, scoreList, _) = _settingsKv[profile.Kv];
                scoreList.BeginUpdate();
                scoreList.Items.Clear();
                scoreList.Enabled = scores != null;
                range.Text = "尚未預跑";
                if (scores != null)
                {
                    range.Text = $"高 {cells[3]}   低 {cells[4]}";
                    scoreList.Items.AddRange(scores.OrderByDescending(score => score.Score)
                        .Select(score => $"{score.Score:F4} · {score.Battery.BatteryId}").ToArray());
                    scoreList.SelectedIndex = 0;
                }
                scoreList.EndUpdate();
            }

            _batteryCount.Text = _batteries.Count.ToString("N0");
            _overviewAction.Text = _scores.Count == 0 ? "篩選設定" : "預覽配組";
            _eligibleCount.Text = _scores.Count == 0 ? "—" : _scores[Profiles[0].Kv].Count.ToString("N0");
            _highestScore.Text = chartValues.Count == 0 ? "—" : chartValues.Max(value => value.High).ToString("F4");
            _averageChart.SetValues(chartValues);
            _rangeChart.SetValues(chartValues);
            RefreshScoreGrid();
        }

        private void RefreshScoreGrid()
        {
            _scoreGrid.Rows.Clear();
            _scoreCaption.Text = "尚未計算匹配率。";
            if (_summaryGrid.CurrentRow?.Tag is not int kv || !_scores.TryGetValue(kv, out var scores))
                return;

            _scoreCaption.Text = $"{kv} KV · {scores.Count:N0} 顆 · 匹配率由高到低";
            foreach (var score in scores.OrderByDescending(score => score.Score))
            {
                var b = score.Battery;
                _scoreGrid.Rows.Add(b.BatteryId, score.Score, b.OpenDate,
                    FormatDischargeTime(b.DischargeTime), b.CapacityMah, b.InternalResistance);
            }
            _scoreGrid.Columns[1].DefaultCellStyle.Format = "F4";
            _scoreGrid.Columns[2].DefaultCellStyle.Format = "yyyy/MM/dd";
        }

        private void RefreshBatteryGrid()
        {
            _batteryGrid.Rows.Clear();
            _batteryCaption.Text = _batteries.Count == 0 ? "尚無電池資料。" : $"共 {_batteries.Count:N0} 顆電池";
            foreach (var b in _batteries)
                _batteryGrid.Rows.Add(b.BatteryId, b.OpenDate, FormatDischargeTime(b.DischargeTime), b.CapacityMah, b.InternalResistance);
            _batteryGrid.Columns[1].DefaultCellStyle.Format = "yyyy/MM/dd";
        }

        private void RefreshMatches()
        {
            _matchGrid.Rows.Clear();
            int count = 0;
            _showMatches.Enabled = _matches.Values.Any(scores => scores.Count > 0);
            foreach (var (kv, (_, _, result)) in _settingsKv)
            {
                int? groups = _matches.TryGetValue(kv, out var scores) ? scores.Count / 4 : null;
                result.Text = groups.HasValue ? $"可配 {groups.Value:N0} 組" : "配組數待試算";
                result.ForeColor = groups > 0 ? Green : Muted;
            }
            foreach (var (kv, scores) in _matches)
            {
                for (int i = 0; i < scores.Count; i++)
                {
                    var score = scores[i];
                    var b = score.Battery;
                    _matchGrid.Rows.Add($"{kv} KV", i / 4 + 1, b.BatteryId, score.Score,
                        FormatDischargeTime(b.DischargeTime), b.CapacityMah, b.InternalResistance);
                }
                count += scores.Count;
            }
            _matchGrid.Columns[3].DefaultCellStyle.Format = "F4";
            _matchCaption.Text = _matches.Count == 0
                ? "尚未產生配組預覽。"
                : $"共 {count / 4:N0} 組，{count:N0} 顆電池";
        }

        private static string FormatDischargeTime(TimeSpan duration)
        {
            long seconds = (long)Math.Round(duration.TotalSeconds, MidpointRounding.AwayFromZero);
            return $"{seconds / 60:00}:{seconds % 60:00}";
        }

        private void SetStatus(string message, bool warning = false)
        {
            _status.ForeColor = warning ? Orange : Muted;
            _status.Text = message;
        }

        private static Label MakeLabel(string value, Font font, Color color,
            ContentAlignment align = ContentAlignment.MiddleLeft) => new()
        {
            Text = value, Font = font, ForeColor = color, TextAlign = align,
            Dock = DockStyle.Fill, Margin = Padding.Empty, UseMnemonic = false
        };

        private static Button MakeButton(string value, bool primary = false)
        {
            var button = new Button
            {
                Text = value, Font = StrongFont, Dock = DockStyle.Fill, FlatStyle = FlatStyle.Flat,
                ForeColor = primary ? Paper : Ink, BackColor = primary ? Blue : Paper,
                Cursor = Cursors.Hand, Margin = Padding.Empty, UseVisualStyleBackColor = false
            };
            button.FlatAppearance.BorderColor = primary ? Blue : Line;
            button.FlatAppearance.MouseOverBackColor = primary ? Color.FromArgb(20, 75, 190) : PaleBlue;
            return button;
        }

        private static TableLayoutPanel Columns(params int[] widths)
        {
            var panel = new TableLayoutPanel
            {
                ColumnCount = widths.Length, RowCount = 1, Margin = Padding.Empty, Dock = DockStyle.Fill
            };
            foreach (int width in widths)
            {
                panel.ColumnStyles.Add(width < 0
                    ? new ColumnStyle(SizeType.Percent, -width)
                    : new ColumnStyle(SizeType.Absolute, width));
            }
            panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            return panel;
        }

        private static TableLayoutPanel Stack()
        {
            var panel = Columns(-100);
            panel.RowStyles.Clear();
            panel.RowCount = 0;
            return panel;
        }

        private static void AddRow(TableLayoutPanel panel, Control control, int height, Padding margin = default)
        {
            int at = panel.RowCount++;
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, height + margin.Vertical));
            control.Dock = DockStyle.Fill;
            control.Margin = margin;
            panel.Controls.Add(control, 0, at);
        }

        private static TableLayoutPanel Card(string heading, string action, Action onClick, bool primary = false)
        {
            var button = MakeButton(action, primary);
            button.Click += (_, _) => onClick();
            return Card(heading, button);
        }

        private static TableLayoutPanel Card(string heading, Button? button = null)
        {
            var card = Surface();
            if (button == null)
            {
                AddRow(card, MakeLabel(heading, SectionFont, Ink), 34);
            }
            else
            {
                var header = Columns(-100, 126);
                header.Controls.Add(MakeLabel(heading, SectionFont, Ink), 0, 0);
                button.Margin = new Padding(0, 0, 0, 3);
                header.Controls.Add(button, 1, 0);
                AddRow(card, header, 34);
            }
            return card;
        }

        private static TableLayoutPanel Surface()
        {
            var card = Stack();
            card.BackColor = Paper;
            card.Padding = new Padding(15, 10, 15, 10);
            card.Paint += (_, e) =>
            {
                using var outline = new Pen(Line);
                e.Graphics.DrawRectangle(outline, 0, 0, card.ClientSize.Width - 1, card.ClientSize.Height - 1);
            };
            return card;
        }

        private static TableLayoutPanel Metric(string heading, Label value, string unit, Padding margin)
        {
            var card = Surface();
            card.Margin = margin;
            AddRow(card, MakeLabel(heading, SmallFont, Muted), 23);
            var figure = Columns(-100, 40);
            figure.Controls.Add(value, 0, 0);
            figure.Controls.Add(MakeLabel(unit, SmallFont, Muted, ContentAlignment.MiddleRight), 1, 0);
            AddRow(card, figure, 46);
            return card;
        }

        private static TableLayoutPanel Field(string title, Control input)
        {
            var field = Stack();
            field.Margin = new Padding(0, 0, 12, 0);
            input.AccessibleName = title;
            AddRow(field, MakeLabel(title, SmallFont, Muted), 23);
            AddRow(field, input, 30);
            return field;
        }

        private static DataGridView MakeGrid()
        {
            var grid = new DataGridView
            {
                BackgroundColor = Paper, BorderStyle = BorderStyle.None,
                ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false, RowHeadersVisible = false, MultiSelect = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                ColumnHeadersHeight = 32, ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
                EnableHeadersVisualStyles = false, GridColor = Line,
                CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
                ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None,
                Margin = Padding.Empty
            };
            grid.RowTemplate.Height = 33;
            grid.DefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Paper, ForeColor = Ink, SelectionBackColor = PaleBlue,
                SelectionForeColor = Blue, Font = UiFont, Padding = new Padding(7, 0, 4, 0)
            };
            grid.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Canvas, ForeColor = Muted, SelectionBackColor = Canvas,
                SelectionForeColor = Muted, Font = SmallFont, Padding = new Padding(7, 0, 4, 0)
            };
            return grid;
        }

        private static void AddColumns(DataGridView grid, params (string Title, int Width)[] columns)
        {
            foreach (var (title, width) in columns)
            {
                grid.Columns.Add(new DataGridViewTextBoxColumn
                {
                    HeaderText = title, FillWeight = width, MinimumWidth = 56,
                    SortMode = DataGridViewColumnSortMode.NotSortable
                });
            }
        }

        private sealed class ScoreChart : Control
        {
            internal record Value(string Label, double Average, double Low, double High);

            private readonly bool _showRange;
            private IReadOnlyList<Value> _values = Array.Empty<Value>();

            internal ScoreChart(bool showRange)
            {
                _showRange = showRange;
                DoubleBuffered = true;
                ResizeRedraw = true;
                BackColor = Paper;
                AccessibleRole = AccessibleRole.Chart;
                AccessibleName = showRange ? "各 KV 最高與最低匹配率" : "各 KV 平均匹配率";
            }

            internal void SetValues(IReadOnlyList<Value> values)
            {
                _values = values;
                AccessibleDescription = values.Count == 0 ? "完成計算後顯示" : string.Join("，", values.Select(value => _showRange
                    ? $"{value.Label} 最高 {value.High:F4} 最低 {value.Low:F4}"
                    : $"{value.Label} 平均 {value.Average:F4}"));
                Invalidate();
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                var g = e.Graphics;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                int left = 40, top = 12, right = Width - 12, bottom = Height - 45;
                if (right <= left || bottom <= top)
                    return;

                using var grid = new Pen(Line) { DashStyle = DashStyle.Dot };
                using var text = new SolidBrush(Muted);
                using var blue = new SolidBrush(Blue);
                using var light = new SolidBrush(Color.FromArgb(24, 147, 152));
                using var center = new StringFormat { Alignment = StringAlignment.Center };
                for (int i = 0; i <= 4; i++)
                {
                    float y = bottom - (bottom - top) * i / 4F;
                    g.DrawLine(grid, left, y, right, y);
                    g.DrawString((i / 4F).ToString("0.00"), SmallFont, text, 0, y - 8);
                }

                float step = (right - left) / 3F;
                for (int i = 0; i < Profiles.Length; i++)
                {
                    float x = left + step * (i + 0.5F);
                    g.DrawString($"{Profiles[i].Kv} KV", SmallFont, text, x, bottom + 7, center);
                }

                if (_values.Count == 0)
                {
                    g.DrawString("完成計算後顯示", SmallFont, text, (left + right) / 2F, (top + bottom) / 2F - 8, center);
                    return;
                }

                float PointY(double value) => bottom - (bottom - top) * (float)value;
                if (!_showRange)
                {
                    for (int i = 0; i < _values.Count; i++)
                    {
                        var value = _values[i];
                        float x = left + step * (i + 0.5F);
                        float y = PointY(value.Average);
                        g.FillRectangle(blue, x - 17, y, 34, Math.Max(1, bottom - y));
                        g.DrawString(value.Average.ToString("F4"), SmallFont, text, x, Math.Max(0, y - 17), center);
                    }
                    return;
                }

                using var highPen = new Pen(Blue, 2.3F);
                using var lowPen = new Pen(light, 2.3F) { DashStyle = DashStyle.Dash };
                var highs = _values.Select((value, index) => new PointF(left + step * (index + 0.5F), PointY(value.High))).ToArray();
                var lows = _values.Select((value, index) => new PointF(left + step * (index + 0.5F), PointY(value.Low))).ToArray();
                g.DrawLines(highPen, highs);
                g.DrawLines(lowPen, lows);
                foreach (var point in highs)
                    g.FillEllipse(blue, point.X - 3.5F, point.Y - 3.5F, 7, 7);
                foreach (var point in lows)
                    g.FillEllipse(light, point.X - 2.5F, point.Y - 2.5F, 5, 5);
                g.DrawString("● 最高匹配率", SmallFont, blue, (left + right) / 2F - 48, Height - 19, center);
                g.DrawString("● 最低匹配率", SmallFont, light, (left + right) / 2F + 48, Height - 19, center);
            }
        }
    }
}
