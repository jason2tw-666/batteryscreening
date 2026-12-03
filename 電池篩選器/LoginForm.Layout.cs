using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace 電池篩選器
{
    public partial class LoginForm
    {
        private static readonly Color LoginBlue = Color.FromArgb(28, 92, 223);
        private static readonly Color LoginInk = Color.FromArgb(21, 33, 54);
        private static readonly Color LoginMuted = Color.FromArgb(88, 105, 129);
        private static readonly Color LoginLine = Color.FromArgb(218, 227, 240);
        private static readonly Font LoginFont = new("Microsoft JhengHei UI", 10F);
        private static readonly Font LoginSmall = new("Microsoft JhengHei UI", 9F);
        private static readonly Font LoginStrong = new("Microsoft JhengHei UI", 10F, FontStyle.Bold);
        private static readonly Font LoginTitle = new("Microsoft JhengHei UI", 24F, FontStyle.Bold);
        private static readonly Font LoginIcon = new("Segoe MDL2 Assets", 20F);

        private readonly TextBox _email = new() { AccessibleName = "電子郵件", PlaceholderText = "name@example.com" };
        private readonly TextBox _password = new() { AccessibleName = "密碼", UseSystemPasswordChar = true };
        private readonly Button _signIn = LoginButton("登入", primary: true);
        private readonly Button _register = LoginButton("註冊帳號");
        private readonly LinkLabel _connection = LoginLink("檢查連線");
        private readonly Label _accountStatus = LoginLabel("", LoginSmall, LoginMuted);

        private void BuildLogin()
        {
            SuspendLayout();
            BackColor = Color.White;
            Font = LoginFont;

            var grid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = Padding.Empty };
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 298));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            Controls.Add(grid);

            var brand = new BrandPanel { Dock = DockStyle.Fill, Margin = Padding.Empty };
            grid.Controls.Add(brand, 0, 0);
            var icon = LoginLabel("\uE945", LoginIcon, Color.White);
            icon.TextAlign = ContentAlignment.MiddleCenter;
            icon.BackColor = LoginBlue;
            icon.SetBounds(33, 39, 48, 48);
            brand.Controls.Add(icon);
            var product = LoginLabel("電池篩選器", LoginTitle, Color.White);
            product.SetBounds(31, 112, 242, 51);
            brand.Controls.Add(product);
            var english = LoginLabel("Battery Analyst", LoginFont, Color.FromArgb(187, 211, 254));
            english.SetBounds(34, 162, 236, 26);
            brand.Controls.Add(english);
            var membership = LoginLabel("付費會員可將配組結果匯出 Excel。", LoginSmall, Color.FromArgb(203, 221, 253));
            membership.Dock = DockStyle.Bottom;
            membership.Height = 74;
            membership.Padding = new Padding(34, 0, 16, 12);
            brand.Controls.Add(membership);

            var form = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 1, Margin = Padding.Empty,
                Padding = new Padding(46, 35, 46, 16)
            };
            form.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            grid.Controls.Add(form, 1, 0);
            AddLoginRow(form, LoginLabel("會員登入", LoginTitle, LoginInk), 49);
            AddLoginRow(form, LoginLabel("登入後即可使用電池篩選與 KV 分析。", LoginFont, LoginMuted), 27);

            AddLoginRow(form, LoginLabel("電子郵件", LoginStrong, LoginInk), 24, new Padding(0, 19, 0, 3));
            AddLoginRow(form, LoginInput(_email), 39);
            AddLoginRow(form, LoginLabel("密碼", LoginStrong, LoginInk), 24, new Padding(0, 9, 0, 3));
            AddLoginRow(form, LoginInput(_password), 39);

            var reveal = new CheckBox { Text = "顯示密碼", Font = LoginSmall, ForeColor = LoginMuted };
            reveal.CheckedChanged += (_, _) => _password.UseSystemPasswordChar = !reveal.Checked;
            AddLoginRow(form, reveal, 25, new Padding(0, 3, 0, 7));

            var buttons = new TableLayoutPanel { ColumnCount = 2, RowCount = 1, Margin = Padding.Empty };
            buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62));
            buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38));
            buttons.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            _signIn.Margin = new Padding(0, 0, 8, 0);
            buttons.Controls.Add(_signIn, 0, 0);
            buttons.Controls.Add(_register, 1, 0);
            _signIn.Click += SignIn;
            _register.Click += Register;
            AddLoginRow(form, buttons, 42);
            AcceptButton = _signIn;

            _accountStatus.AccessibleRole = AccessibleRole.StatusBar;
            AddLoginRow(form, _accountStatus, 41);

            var footer = new FlowLayoutPanel { Margin = Padding.Empty, WrapContents = false };
            var help = LoginLink("使用說明");
            help.LinkClicked += (_, _) => ShowLoginHelp();
            _connection.LinkClicked += CheckConnection;
            footer.Controls.Add(help);
            footer.Controls.Add(_connection);
            AddLoginRow(form, footer, 28);
            ActiveControl = _email;
            ResumeLayout(true);
        }

        private void ShowLoginHelp()
        {
            var resources = new ComponentResourceManager(typeof(LoginForm));
            using var dialog = new Form
            {
                Text = "電池篩選器 · 使用說明",
                StartPosition = FormStartPosition.CenterParent,
                ClientSize = new Size(620, 440),
                Padding = new Padding(18),
                BackColor = Color.White,
                MinimizeBox = false,
                MaximizeBox = false,
                ShowInTaskbar = false
            };
            dialog.Controls.Add(new RichTextBox
            {
                Text = resources.GetString("richTextBox1.Text") ?? "",
                Font = LoginFont, ForeColor = LoginInk, BackColor = Color.White,
                BorderStyle = BorderStyle.None, ReadOnly = true, Dock = DockStyle.Fill
            });
            dialog.ShowDialog(this);
        }

        private void ShowAccountStatus(string text, bool error = false)
        {
            _accountStatus.Text = text;
            _accountStatus.ForeColor = error ? Color.FromArgb(163, 53, 43) : LoginMuted;
        }

        private void SetAccountBusy(bool busy)
        {
            _email.ReadOnly = busy;
            _password.ReadOnly = busy;
            _signIn.Enabled = !busy;
            _register.Enabled = !busy;
            _connection.Enabled = !busy;
            UseWaitCursor = busy;
        }

        private static Label LoginLabel(string text, Font font, Color color) => new()
        {
            Text = text, Font = font, ForeColor = color, BackColor = Color.Transparent,
            TextAlign = ContentAlignment.MiddleLeft, AutoSize = false, UseMnemonic = false
        };

        private static LinkLabel LoginLink(string text) => new()
        {
            Text = text, Font = LoginSmall, AutoSize = true, LinkColor = LoginBlue,
            Margin = new Padding(0, 3, 20, 0)
        };

        private static Button LoginButton(string text, bool primary = false)
        {
            var button = new Button
            {
                Text = text, Font = LoginStrong, Dock = DockStyle.Fill, FlatStyle = FlatStyle.Flat,
                BackColor = primary ? LoginBlue : Color.White, ForeColor = primary ? Color.White : LoginInk,
                Cursor = Cursors.Hand, Margin = Padding.Empty, UseVisualStyleBackColor = false
            };
            button.FlatAppearance.BorderColor = primary ? LoginBlue : LoginLine;
            button.FlatAppearance.MouseOverBackColor = primary ? Color.FromArgb(20, 75, 190) : Color.FromArgb(234, 242, 255);
            return button;
        }

        private static Panel LoginInput(TextBox input)
        {
            var field = new Panel { Padding = new Padding(11, 9, 11, 4), BackColor = Color.FromArgb(248, 250, 254) };
            input.BorderStyle = BorderStyle.None;
            input.BackColor = field.BackColor;
            input.ForeColor = LoginInk;
            input.Font = LoginFont;
            input.Dock = DockStyle.Top;
            field.Controls.Add(input);
            input.GotFocus += (_, _) => field.Invalidate();
            input.LostFocus += (_, _) => field.Invalidate();
            field.Paint += (_, e) =>
            {
                using var pen = new Pen(input.Focused ? LoginBlue : LoginLine);
                e.Graphics.DrawRectangle(pen, 0, 0, field.Width - 1, field.Height - 1);
            };
            return field;
        }

        private static void AddLoginRow(TableLayoutPanel layout, Control control, int height, Padding margin = default)
        {
            int row = layout.RowCount++;
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, height + margin.Vertical));
            control.Dock = DockStyle.Fill;
            control.Margin = margin;
            layout.Controls.Add(control, 0, row);
        }

        private sealed class BrandPanel : Panel
        {
            protected override void OnPaintBackground(PaintEventArgs e)
            {
                if (Width <= 0 || Height <= 0)
                    return;
                using var gradient = new LinearGradientBrush(ClientRectangle, Color.FromArgb(12, 29, 69),
                    Color.FromArgb(23, 66, 148), LinearGradientMode.ForwardDiagonal);
                e.Graphics.FillRectangle(gradient, ClientRectangle);
                using var arc = new Pen(Color.FromArgb(45, 145, 185, 255), 1F);
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                for (int step = 0; step < 4; step++)
                {
                    int offset = step * 22;
                    e.Graphics.DrawEllipse(arc, Width - 151 - offset, Height - 252 - offset,
                        253 + offset * 2, 253 + offset * 2);
                }
            }
        }
    }
}
