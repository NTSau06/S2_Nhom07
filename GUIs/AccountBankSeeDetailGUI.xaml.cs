using BankingManagesandServicesApp.DBConnectandManages;
using System.Windows;

namespace BankingManagesandServicesApp.GUIs
{
    /// <summary>
    /// Interaction logic for AccountBankSeeDetailGUI.xaml
    /// </summary>
    public partial class AccountBankSeeDetailGUI : Window
    {
        private string _actualPassword = string.Empty;
        private bool _isPasswordVisible = false;

        public AccountBankSeeDetailGUI(AccountBank account)
        {
            InitializeComponent();
            BindAccountData(account);
        }

        public void showABSDG()
        {
            base.Show();
        }

        private void BindAccountData(AccountBank acc)
        {
            _actualPassword = acc.passwordacc ?? string.Empty;
            _isPasswordVisible = false;

            // Hero Header Card
            TxtHeroType.Text = string.IsNullOrWhiteSpace(acc.typeacc) ? "Tài khoản ngân hàng" : acc.typeacc;
            TxtHeroFullName.Text = acc.fullname;
            TxtHeroID.Text = acc.idacc;
            TxtHeroBalance.Text = $"{acc.money:N0} VNĐ";
            TxtHeroProvideDate.Text = $"Ngày mở: {acc.provideaccdate:dd/MM/yyyy HH:mm}";

            // Detail Fields
            IDText.Text = acc.idacc;
            PasswordText.Text = MaskPassword(_actualPassword);
            FullNameText.Text = acc.fullname;
            GenderText.Text = acc.gender;
            BirthdayText.Text = acc.birthday.ToString("yyyy-MM-dd");
            CCCDText.Text = acc.CCCD;
            PhoneText.Text = acc.phone;
            AddressText.Text = acc.address;
            EmailText.Text = string.IsNullOrWhiteSpace(acc.email) ? "(Chưa cập nhật)" : acc.email;
            TypeText.Text = acc.typeacc;
            ProvidedateText.Text = acc.provideaccdate.ToString("yyyy-MM-dd HH:mm:ss");
            MoneyText.Text = $"{acc.money:N0} VNĐ";
        }

        private static string MaskPassword(string password)
        {
            return string.IsNullOrEmpty(password) ? "" : new string('•', password.Length);
        }

        private void BtnTogglePassword_Click(object sender, RoutedEventArgs e)
        {
            _isPasswordVisible = !_isPasswordVisible;
            PasswordText.Text = _isPasswordVisible ? _actualPassword : MaskPassword(_actualPassword);
            BtnTogglePassword.Content = _isPasswordVisible ? "Ẩn" : "Hiện";
        }

        private void BtnCopyID_Click(object sender, RoutedEventArgs e)
        {
            if (!string.IsNullOrEmpty(IDText.Text))
            {
                Clipboard.SetText(IDText.Text);
                TxtCopyFeedback.Text = "✓ Đã sao chép mã tài khoản vào clipboard";
            }
        }

        private void BtnCopyPassword_Click(object sender, RoutedEventArgs e)
        {
            if (!string.IsNullOrEmpty(_actualPassword))
            {
                Clipboard.SetText(_actualPassword);
                TxtCopyFeedback.Text = "✓ Đã sao chép mật khẩu vào clipboard";
            }
        }

        private void SukienDong(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
