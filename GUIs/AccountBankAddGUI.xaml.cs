using BankingManagesandServicesApp.Controls;
using BankingManagesandServicesApp.DBConnectandManages;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;

namespace BankingManagesandServicesApp.GUIs
{
    public partial class AccountBankAddGUI : Window
    {
        private readonly AccountBankingControl abc;
        private string genderselected = "";
        private string typeselected = "";
        private readonly AccountBankingManageOverviewGUI? _ownerOverview;
        private bool _isLoadingCccd = false;

        public AccountBankAddGUI(AccountBankingManageOverviewGUI? ownerOverview = null)
        {
            InitializeComponent();
            abc = new AccountBankingControl();
            _ownerOverview = ownerOverview;
            LoadExistingCccdToComboBox();
        }

        public void showABAddG()
        {
            base.Show();
        }

        private void BtnCalendar_Click(object sender, RoutedEventArgs e)
        {
            if (DateTime.TryParseExact(BirthdayText.Text?.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime parsed))
            {
                BirthdayCalendar.SelectedDate = parsed;
                BirthdayCalendar.DisplayDate = parsed;
            }
            CalendarPopup.IsOpen = !CalendarPopup.IsOpen;
        }

        private void BirthdayCalendar_SelectedDatesChanged(object sender, SelectionChangedEventArgs e)
        {
            if (BirthdayCalendar.SelectedDate.HasValue)
            {
                BirthdayText.Text = BirthdayCalendar.SelectedDate.Value.ToString("yyyy-MM-dd");
                CalendarPopup.IsOpen = false;
            }
        }

        private void SukienHoanThanh(object sender, RoutedEventArgs e)
        {
            if (GenderText.SelectedItem is ComboBoxItem itemgender)
            {
                genderselected = itemgender.Content?.ToString() ?? string.Empty;
            }
            if (TypeText.SelectedItem is ComboBoxItem itemtype)
            {
                typeselected = itemtype.Content?.ToString() ?? string.Empty;
            }

            string cccdInput = CCCDComboBox.Text?.Trim() ?? string.Empty;
            int addaccountstatus = abc.addaccountcontrol(
                cccdInput,
                FullNameText.Text,
                genderselected,
                EmailText.Text,
                BirthdayText.Text,
                PhoneText.Text,
                AddressText.Text,
                typeselected);

            if (addaccountstatus == 1)
            {
                MessageBox.Show("Tài khoản đã nhập không đúng định dạng.\nVui lòng kiểm tra CCCD (12 số), SĐT (10 số), Ngày sinh (yyyy-MM-dd) và Email (@gmail.com).", "Lỗi định dạng", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            else if (addaccountstatus == 3)
            {
                MessageBox.Show("Thông tin vừa nhập không khớp với hồ sơ khách hàng đã lưu theo CCCD này.", "Lỗi đối chiếu", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            else if (addaccountstatus == 4)
            {
                MessageBox.Show("Khách hàng đã sở hữu loại tài khoản này.", "Tài khoản đã tồn tại", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            else if (addaccountstatus == 5)
            {
                MessageBox.Show("Email hoặc Số điện thoại đã được đăng ký cho tài khoản khác.", "Trùng thông tin", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            else if (addaccountstatus == 6)
            {
                MessageBox.Show("Thêm tài khoản thành công!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
                _ownerOverview?.loadAccountDataGrid();
                LoadExistingCccdToComboBox();
            }
        }

        private void SukienLamMoi(object sender, RoutedEventArgs e)
        {
            _isLoadingCccd = true;
            CCCDComboBox.SelectedIndex = -1;
            CCCDComboBox.Text = "";
            _isLoadingCccd = false;

            FullNameText.Text = "";
            EmailText.Text = "";
            BirthdayText.Text = "";
            PhoneText.Text = "";
            AddressText.Text = "";
            GenderText.SelectedIndex = 0;
            TypeText.SelectedIndex = 0;
        }

        private void SukienDong(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void LoadExistingCccdToComboBox()
        {
            _isLoadingCccd = true;
            List<string> cccdList = abc.getallcccdcontrol();
            CCCDComboBox.ItemsSource = cccdList;
            CCCDComboBox.SelectedIndex = -1;
            _isLoadingCccd = false;
        }

        private void CCCDComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_isLoadingCccd) return;

            string? selectedCCCD = CCCDComboBox.SelectedItem?.ToString();
            if (string.IsNullOrWhiteSpace(selectedCCCD)) return;

            AccountBank? info = abc.showaccountbankByCCCD(selectedCCCD);
            if (info != null)
            {
                FullNameText.Text = info.fullname;
                PhoneText.Text = info.phone;
                AddressText.Text = info.address;
                EmailText.Text = info.email;
                BirthdayText.Text = info.birthday == DateOnly.MinValue
                    ? string.Empty
                    : info.birthday.ToString("yyyy-MM-dd");

                // Chọn đúng giới tính trên ComboBox GenderText
                foreach (var item in GenderText.Items)
                {
                    if (item is ComboBoxItem cbi && cbi.Content?.ToString() == info.gender)
                    {
                        GenderText.SelectedItem = cbi;
                        break;
                    }
                }
            }
        }
    }
}
