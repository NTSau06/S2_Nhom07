using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace BankingManagesandServicesApp.GUIs
{
    public partial class System_SoftwareSetupsManagesGUI : Window
    {
        public class SystemAccountItem
        {
            public string Code { get; set; } = string.Empty;
            public string Username { get; set; } = string.Empty;
            public string FullName { get; set; } = string.Empty;
            public string Role { get; set; } = string.Empty;
            public string Status { get; set; } = string.Empty;
        }

        private readonly List<SystemAccountItem> _accounts = new List<SystemAccountItem>();
        private SystemAccountItem? _selectedAccount;

        public System_SoftwareSetupsManagesGUI()
        {
            InitializeComponent();
            Loaded += (_, _) => RefreshAccountView();
        }

        private void RefreshAccountView()
        {
            string keyword = TxtSearchUsername.Text.Trim();
            List<SystemAccountItem> filtered = string.IsNullOrEmpty(keyword)
                ? _accounts.ToList()
                : _accounts.Where(a =>
                    a.Username.Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                    a.FullName.Contains(keyword, StringComparison.OrdinalIgnoreCase)).ToList();

            DgSystemAccounts.ItemsSource = null;
            DgSystemAccounts.ItemsSource = filtered;

            TxtTotalAccounts.Text = _accounts.Count.ToString();
            TxtActiveAccounts.Text = _accounts.Count(a => a.Status == "Hoạt động").ToString();
            TxtLockedAccounts.Text = _accounts.Count(a => a.Status == "Bị khóa").ToString();
            if (string.IsNullOrWhiteSpace(TxtLastBackup.Text))
                TxtLastBackup.Text = DateTime.Now.ToString("dd/MM/yyyy HH:mm");
        }

        private void SetActiveTab(Button activeButton)
        {
            Button[] tabs = { TabAccountManagement, TabTransactionLimits, TabExchangeRates, TabDataMonitoring };
            Brush primaryBrush = (Brush)FindResource("BrandPrimaryBrush");
            Brush secondaryBrush = (Brush)FindResource("TextSecondaryBrush");

            foreach (Button tab in tabs)
            {
                bool isActive = ReferenceEquals(tab, activeButton);
                tab.Foreground = isActive ? primaryBrush : secondaryBrush;
                tab.BorderBrush = isActive ? primaryBrush : Brushes.Transparent;
                tab.BorderThickness = isActive ? new Thickness(0, 0, 0, 2) : new Thickness(0);
            }
        }

        private void TabAccountManagement_Click(object sender, RoutedEventArgs e) => SetActiveTab(TabAccountManagement);

        private void TabTransactionLimits_Click(object sender, RoutedEventArgs e)
        {
            SetActiveTab(TabTransactionLimits);
            MessageBox.Show("Chuyển sang mục Hạn mức giao dịch.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void TabExchangeRates_Click(object sender, RoutedEventArgs e)
        {
            SetActiveTab(TabExchangeRates);
            MessageBox.Show("Chuyển sang mục Tỷ giá tiền tệ.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void TabDataMonitoring_Click(object sender, RoutedEventArgs e)
        {
            SetActiveTab(TabDataMonitoring);
            MessageBox.Show("Chuyển sang mục Giám sát dữ liệu.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void TxtSearchUsername_TextChanged(object sender, TextChangedEventArgs e) => RefreshAccountView();

        private void DgSystemAccounts_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (DgSystemAccounts.SelectedItem is not SystemAccountItem item)
            {
                _selectedAccount = null;
                return;
            }

            _selectedAccount = item;
            TxtInputUsername.Text = item.Username;
            SelectComboItem(CboInputRole, item.Role);
            SelectComboItem(CboInputStatus, item.Status);
        }

        private static void SelectComboItem(ComboBox comboBox, string value)
        {
            for (int i = 0; i < comboBox.Items.Count; i++)
            {
                if (comboBox.Items[i] is ComboBoxItem cbi &&
                    string.Equals(cbi.Content?.ToString(), value, StringComparison.OrdinalIgnoreCase))
                {
                    comboBox.SelectedIndex = i;
                    return;
                }
            }
        }

        private void BtnToggleLock_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedAccount == null)
            {
                MessageBox.Show("Vui lòng chọn một tài khoản trong danh sách.", "Chưa chọn tài khoản", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            _selectedAccount.Status = _selectedAccount.Status == "Hoạt động" ? "Bị khóa" : "Hoạt động";
            RefreshAccountView();
        }

        private void BtnPermissions_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedAccount == null)
            {
                MessageBox.Show("Vui lòng chọn một tài khoản để phân quyền.", "Chưa chọn tài khoản", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            MessageBox.Show($"Tài khoản '{_selectedAccount.Username}' hiện có vai trò: {_selectedAccount.Role}.", "Phân quyền", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void BtnAddNew_Click(object sender, RoutedEventArgs e)
        {
            _selectedAccount = null;
            DgSystemAccounts.SelectedItem = null;
            TxtInputUsername.Text = string.Empty;
            CboInputRole.SelectedIndex = 0;
            CboInputStatus.SelectedIndex = 0;
            TxtInputUsername.Focus();
        }

        private void BtnSaveAccount_Click(object sender, RoutedEventArgs e)
        {
            string username = TxtInputUsername.Text.Trim();
            if (string.IsNullOrWhiteSpace(username))
            {
                MessageBox.Show("Vui lòng nhập tên đăng nhập.", "Thiếu thông tin", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string role = (CboInputRole.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Nhân viên";
            string status = (CboInputStatus.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "Hoạt động";

            if (_selectedAccount == null)
            {
                _accounts.Add(new SystemAccountItem
                {
                    Code = $"TK{_accounts.Count + 1:000}",
                    Username = username,
                    FullName = username,
                    Role = role,
                    Status = status
                });
            }
            else
            {
                _selectedAccount.Username = username;
                _selectedAccount.Role = role;
                _selectedAccount.Status = status;
            }

            RefreshAccountView();
        }
    }
}
