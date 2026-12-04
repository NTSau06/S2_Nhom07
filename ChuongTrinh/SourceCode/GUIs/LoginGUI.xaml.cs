using System.Windows;

namespace BankingManagesandServicesApp.GUIs
{
    public partial class LoginGUI : Window
    {
        public LoginGUI()
        {
            InitializeComponent();
        }

        private void BtnForgotPassword_Click(object sender, RoutedEventArgs e)
        {
            MessageBox.Show(
                "Vui lòng liên hệ quản trị viên hoặc chi nhánh Ngân hàng Nhóm 07 để đặt lại mật khẩu.",
                "Quên mật khẩu",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }

        private void BtnLogin_Click(object sender, RoutedEventArgs e)
        {
            string username = TxtPhoneOrUsername.Text.Trim();
            string password = PwdPassword.Password;

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                MessageBox.Show(
                    "Vui lòng nhập đầy đủ số điện thoại / tên đăng nhập và mật khẩu.",
                    "Thiếu thông tin",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            MessageBox.Show(
                $"Đăng nhập thành công với tài khoản: {username}",
                "Đăng nhập",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }

        private void BtnGoToRegister_Click(object sender, RoutedEventArgs e)
        {
            var registerWindow = new RegisterGUI();
            registerWindow.Show();
            Close();
        }
    }
}
