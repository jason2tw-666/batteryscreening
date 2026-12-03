namespace 電池篩選器
{
    public partial class LoginForm : Form
    {
        private readonly Supabase.Client supabase;
        public bool isPaidMember { get; private set; }

        public LoginForm()
        {
            InitializeComponent();
            BuildLogin();
            supabase = new Supabase.Client(
                                $"https://pxlkpfwwoxvekjhlcetv.supabase.co",
                                "sb_publishable_5d3UoJwE_viKe6jcYd5e7Q_piQVS5oV");
        }

        private async void SignIn(object? sender, EventArgs e)
        {
            if (!ReadCredentials(out string email, out string password))
                return;

            await RunAccountAction("登入中…", "登入失敗", async () =>
            {
                var session = await supabase.Auth.SignIn(email, password);
                string userId = session?.User?.Id ??
                    throw new InvalidOperationException("登入服務未回傳使用者資料，請重試。");
                var result = await supabase
                    .From<PaidMember>()
                    .Where(member => member.email == email && member.UID == userId)
                    .Get();

                isPaidMember = result.Models.FirstOrDefault()?.Paid == true;
                DialogResult = DialogResult.OK;
                Close();
            });
        }

        private async void Register(object? sender, EventArgs e)
        {
            if (!ReadCredentials(out string email, out string password))
                return;

            await RunAccountAction("註冊中…", "註冊失敗", async () =>
            {
                await supabase.Auth.SignUp(email, password);
                ShowAccountStatus("註冊申請已送出。如收到驗證信，請完成驗證後登入。");
            });
        }

        private async void CheckConnection(object? sender, EventArgs e)
        {
            await RunAccountAction("正在檢查連線…", "連線檢查失敗", async () =>
            {
                await supabase.InitializeAsync();
                ShowAccountStatus("Supabase 用戶端已初始化。");
            });
        }

        private bool ReadCredentials(out string email, out string password)
        {
            email = _email.Text.Trim();
            password = _password.Text;
            if (email.Length == 0 || password.Length == 0)
            {
                ShowAccountStatus("請輸入電子郵件與密碼。", error: true);
                (email.Length == 0 ? _email : _password).Focus();
                return false;
            }
            return true;
        }

        private async Task RunAccountAction(string pending, string failureTitle, Func<Task> action)
        {
            SetAccountBusy(true);
            ShowAccountStatus(pending);
            try
            {
                await action();
            }
            catch (Exception ex)
            {
                if (!IsDisposed)
                {
                    ShowAccountStatus(failureTitle, error: true);
                    MessageBox.Show(this, ex.Message, failureTitle, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            finally
            {
                if (!IsDisposed)
                    SetAccountBusy(false);
            }
        }
    }
}
