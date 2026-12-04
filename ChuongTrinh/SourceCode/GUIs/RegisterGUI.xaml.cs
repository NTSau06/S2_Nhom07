using System.Windows;

namespace BankingManagesandServicesApp.GUIs
{
    public partial class RegisterGUI : Window
    {
        public RegisterGUI()
        {
            InitializeComponent();
        }

        private void BtnTerms_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show(
                "Khách hàng cam kết cung cấp thông tin chính xác và tuân thủ quy định sử dụng dịch vụ Ngân hàng Nhóm 07.",
                "Điều khoản sử dụng",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }

        private void BtnCreateAccount_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtFullName.Text) ||
                string.IsNullOrWhiteSpace(TxtCCCD.Text) ||
                string.IsNullOrWhiteSpace(TxtPhone.Text) ||
                string.IsNullOrWhiteSpace(PwdPassword.Password))
            {
                MessageBox.Show(
                    "Vui lòng nhập đầy đủ Họ và tên, Số CCCD, Số điện thoại và Mật khẩu.",
                    "Thiếu thông tin",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            if (PwdPassword.Password.Length < 8)
            {
                MessageBox.Show(
                    "Mật khẩu phải có tối thiểu 8 ký tự.",
                    "Mật khẩu chưa hợp lệ",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            if (ChkTerms.IsChecked != true)
            {
                MessageBox.Show(
                    "Vui lòng đồng ý với điều khoản sử dụng trước khi tạo tài khoản.",
                    "Chưa đồng ý điều khoản",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            MessageBox.Show(
                $"Đăng ký tài khoản thành công cho {TxtFullName.Text.Trim()}!",
                "Đăng ký thành công",
                MessageBoxButton.OK,
                MessageBoxImage.Information);

            var loginWindow = new LoginGUI();
            loginWindow.Show();
            Close();
        }

        private void BtnGoToLogin_Click(object sender, RoutedEventArgs e)
        {
            var loginWindow = new LoginGUI();
            loginWindow.Show();
            Close();
        }
    }
}
