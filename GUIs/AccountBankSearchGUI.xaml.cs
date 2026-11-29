using BankingManagesandServicesApp.Controls;
using BankingManagesandServicesApp.DBConnectandManages;
using System.Collections.Generic;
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
