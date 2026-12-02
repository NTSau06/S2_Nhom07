using BankingManagesandServicesApp.Controls;
using BankingManagesandServicesApp.DBConnectandManages;
using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace BankingManagesandServicesApp.GUIs
{
    /// <summary>
    /// Interaction logic for AccountBankFixGUI.xaml
    /// </summary>
    public partial class AccountBankFixGUI : Window
    {
        private readonly AccountBankingControl abc;
        private readonly string _idacc;
        private readonly string _cccd;
        private readonly string _originalPhone;
        private readonly string _originalAddress;
        private readonly string _originalEmail;

        private bool _isInitialized = false;
        public bool IsUpdated { get; private set; } = false;

        public AccountBankFixGUI(AccountBank account)
        {
            InitializeComponent();
            _idacc = account.idacc;
            _cccd = account.CCCD;
            _originalPhone = account.phone;
            _originalAddress = account.address;
            _originalEmail = account.email ?? string.Empty;

            TxtOwnerSummary.Text = $"{account.fullname}  ·  {account.typeacc}";

            IDText.Text = _idacc;
            CCCDText.Text = _cccd;
            PhoneText.Text = _originalPhone;
            AddressText.Text = _originalAddress;
            EmailText.Text = _originalEmail;

            _isInitialized = true;
            UpdateSaveButtonState();
            abc = new AccountBankingControl();
        }

        private void InputField_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!_isInitialized)
            {
                return;
            }

            UpdateSaveButtonState();
        }

        private void UpdateSaveButtonState()
        {
            bool hasChanged =
                PhoneText.Text != _originalPhone ||
                AddressText.Text != _originalAddress ||
                EmailText.Text != _originalEmail;

            HoanThanhButton.IsEnabled = hasChanged;

            if (hasChanged)
            {
                BadgeChangeStatus.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#40F59E0B"));
                BadgeChangeStatus.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#80FBBF24"));
                TxtChangeStatus.Text = "Có thay đổi chưa lưu";
                TxtChangeStatus.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FEF3C7"));
            }
            else
            {
                BadgeChangeStatus.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#22FFFFFF"));
                BadgeChangeStatus.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#38FFFFFF"));
                TxtChangeStatus.Text = "Chưa có thay đổi";
                TxtChangeStatus.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E2E8F0"));
            }
        }

        public void showABFG()
        {
            base.Show();
        }

        private void SukienHoanThanh(object sender, RoutedEventArgs e)
        {
            int updatestatus = abc.updateaccountcontrol(
                _cccd,
                PhoneText.Text,
                AddressText.Text,
                EmailText.Text
            );
            if (updatestatus == 1)
            {
                MessageBox.Show(
                    "Thông tin nhập chưa đúng định dạng.\nVui lòng kiểm tra SĐT (10 chữ số), Địa chỉ (tối đa 150 ký tự) và Email (@gmail.com).",
                    "Lỗi cập nhật",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning
                );
            }
            else if (updatestatus == 2)
            {
                IsUpdated = true;
                MessageBox.Show(
                    "Tài khoản đã được cập nhật thành công!",
                    "Thông báo",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information
                );
            }
        }

        private void SukienHoanTac(object sender, RoutedEventArgs e)
        {
            PhoneText.Text = _originalPhone;
            AddressText.Text = _originalAddress;
            EmailText.Text = _originalEmail;
        }

        private void SukienDong(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
