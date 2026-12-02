using BankingManagesandServicesApp.Controls;
using BankingManagesandServicesApp.DBConnectandManages;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace BankingManagesandServicesApp.GUIs
{
    /// <summary>
    /// Interaction logic for AccountBankSearchGUI.xaml
    /// </summary>
    public partial class AccountBankSearchGUI : Window
    {
        private readonly AccountBankingControl abc;
        public List<AccountBank> SearchResults { get; private set; } = new List<AccountBank>();
        public bool IsSearchConfirmed { get; private set; } = false;
        private readonly AccountBankingManageOverviewGUI? _ownerOverview;

        public AccountBankSearchGUI(AccountBankingManageOverviewGUI? ownerOverview = null)
        {
            InitializeComponent();
            abc = new AccountBankingControl();
            _ownerOverview = ownerOverview;
        }

        public void showABSearchG()
        {
            base.Show();
        }

        // Logic lọc nhanh cho thanh tìm kiếm ở giao diện tổng quan
        public static List<AccountBank> FilterQuickAccounts(IEnumerable<AccountBank> sourceAccounts, string? keywordText)
        {
            List<AccountBank> baseList = sourceAccounts?.ToList() ?? new List<AccountBank>();
            string keyword = keywordText?.Trim() ?? string.Empty;

            if (string.IsNullOrEmpty(keyword))
            {
                return baseList;
            }

            bool isMoneyKeyword = long.TryParse(keyword, out long searchMoney);
            bool isBirthdayKeyword = DateOnly.TryParseExact(
                keyword,
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out DateOnly searchBirthday
            );

            return baseList.Where(a =>
                (!string.IsNullOrEmpty(a.idacc) && a.idacc.Contains(keyword, StringComparison.OrdinalIgnoreCase)) ||
                (!string.IsNullOrEmpty(a.fullname) && a.fullname.Contains(keyword, StringComparison.OrdinalIgnoreCase)) ||
                (!string.IsNullOrEmpty(a.CCCD) && a.CCCD.Contains(keyword, StringComparison.OrdinalIgnoreCase)) ||
                (!string.IsNullOrEmpty(a.typeacc) && a.typeacc.Contains(keyword, StringComparison.OrdinalIgnoreCase)) ||
                (!string.IsNullOrEmpty(a.gender) && a.gender.Contains(keyword, StringComparison.OrdinalIgnoreCase)) ||
                (isMoneyKeyword && a.money == searchMoney) ||
                (isBirthdayKeyword && a.birthday == searchBirthday)
            ).ToList();
        }

        private void SukienTimKiem(object sender, RoutedEventArgs e)
        {
            string selectedType = CboSearchType.SelectedItem is ComboBoxItem item
                ? item.Content?.ToString() ?? "Tất cả"
                : "Tất cả";

            int isValid = abc.searchaccountscontrol(
                TxtSearchId.Text,
                TxtSearchCCCD.Text,
                selectedType,
                TxtMinMoney.Text,
                TxtMaxMoney.Text,
                out List<AccountBank> results
            );

            if (isValid == 1)
            {
                MessageBox.Show("Thông tin tìm kiếm không đúng định dạng.\nLưu ý: Mã TK gồm 13 số, CCCD gồm 12 số, số dư tối thiểu >= 50,000 và tối đa > 50,000.", "Lỗi định dạng", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            else if (isValid == 3)
            {
                MessageBox.Show("Không tìm thấy tài khoản nào phù hợp với điều kiện đã nhập.", "Không có kết quả", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            else if (isValid == 4)
            {
                SearchResults = results;
                IsSearchConfirmed = true;
                if (_ownerOverview != null)
                {
                    _ownerOverview.ApplySearchResults(results);
                }
                MessageBox.Show($"Đã tìm thấy {results.Count} tài khoản phù hợp.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void SukienLamMoi(object sender, RoutedEventArgs e)
        {
            TxtSearchId.Text = "";
            TxtSearchCCCD.Text = "";
            TxtMinMoney.Text = "";
            TxtMaxMoney.Text = "";
            CboSearchType.SelectedIndex = 0;
        }

        private void SukienDong(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}