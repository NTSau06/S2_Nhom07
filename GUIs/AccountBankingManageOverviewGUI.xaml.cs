using BankingManagesandServicesApp.Controls;
using BankingManagesandServicesApp.DBConnectandManages;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace BankingManagesandServicesApp.GUIs
{
    /// <summary>
    /// Interaction logic for AccountBankingManageOverviewGUI.xaml
    /// </summary>
    public partial class AccountBankingManageOverviewGUI : Window
    {
        private AccountBankingControl abc = null!;
        private string selectedAccountID = "";
        private string selectedAccountCCCD = "";
        private AccountBankSearchGUI? _searchWindow;
        private List<AccountBank> _baseAccounts = new List<AccountBank>();
        private bool _isAdvancedFilterActive = false;

        public AccountBankingManageOverviewGUI()
        {
            Show();
        }

        public new void Show()
        {
            InitializeComponent();
            abc = new AccountBankingControl();
            loadAccountDataGrid();
        }

        private void SukienThemTaiKhoan(object sender, RoutedEventArgs e)
        {
            AccountBankAddGUI accaddGUI = new AccountBankAddGUI(this)
            {
                Owner = this
            };
            accaddGUI.showABAddG();
        }

        private void SukienTimKiemTaiKhoan(object sender, RoutedEventArgs e)
        {
            if (_searchWindow == null || !_searchWindow.IsLoaded)
            {
                _searchWindow = new AccountBankSearchGUI(this)
                {
                    Owner = this
                };
                _searchWindow.Closed += (_, _) => _searchWindow = null;
            }

            _searchWindow.showABSearchG();
            _searchWindow.Focus();
        }

        private void SukienTaiLai(object sender, RoutedEventArgs e)
        {
            _isAdvancedFilterActive = false;
            if (TxtQuickFilter != null)
            {
                TxtQuickFilter.Text = string.Empty;
            }
            loadAccountDataGrid();
        }

        private void SukienXemChiTietTaiKhoan(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is string idacc && !string.IsNullOrWhiteSpace(idacc))
            {
                OpenAccountDetail(idacc);
            }
        }

        private void AccountDataGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (AccountDataGrid.SelectedItem is AccountBank selected && !string.IsNullOrWhiteSpace(selected.idacc))
            {
                OpenAccountDetail(selected.idacc);
            }
        }

        private void OpenAccountDetail(string idacc)
        {
            selectedAccountID = idacc;
            AccountBank? detailAccount = abc.showDetailAccountbyID(selectedAccountID);
            if (detailAccount == null)
            {
                MessageBox.Show("Không thể tải thông tin chi tiết của tài khoản này.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            AccountBankSeeDetailGUI accseedetailGUI = new AccountBankSeeDetailGUI(detailAccount)
            {
                Owner = this
            };
            accseedetailGUI.showABSDG();
        }

        private void SukienChinhSuaTaiKhoan(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.DataContext is AccountBank rowAccount)
            {
                selectedAccountID = rowAccount.idacc;
                selectedAccountCCCD = rowAccount.CCCD;

                // Lấy bản mới nhất từ DB theo ID để đảm bảo dữ liệu gốc chính xác
                AccountBank freshAccount = abc.showDetailAccountbyID(selectedAccountID) ?? rowAccount;

                AccountBankFixGUI editWindow = new AccountBankFixGUI(freshAccount)
                {
                    Owner = this
                };

                if (editWindow.ShowDialog() == true)
                {
                    // Tải lại danh sách trên DataGrid sau khi cập nhật thành công
                    loadAccountDataGrid();
                }
            }
        }

        public void loadAccountDataGrid()
        {
            _isAdvancedFilterActive = false;
            _baseAccounts = abc.showallaccountbank() ?? new List<AccountBank>();
            ApplyQuickFilterAndRender();
        }

        public void ApplySearchResults(List<AccountBank> results)
        {
            _isAdvancedFilterActive = true;
            _baseAccounts = results ?? new List<AccountBank>();
            if (TxtQuickFilter != null && !string.IsNullOrEmpty(TxtQuickFilter.Text))
            {
                TxtQuickFilter.Text = string.Empty;
            }
            ApplyQuickFilterAndRender();
        }

        private void TxtQuickFilter_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_baseAccounts == null) return;
            ApplyQuickFilterAndRender();
        }

        private void ApplyQuickFilterAndRender()
        {
            string keyword = TxtQuickFilter?.Text?.Trim() ?? string.Empty;
            List<AccountBank> displayed;

            if (string.IsNullOrEmpty(keyword))
            {
                displayed = _baseAccounts;
            }
            else
            {
                displayed = _baseAccounts.Where(a =>
                    (!string.IsNullOrEmpty(a.idacc) && a.idacc.Contains(keyword, StringComparison.OrdinalIgnoreCase)) ||
                    (!string.IsNullOrEmpty(a.fullname) && a.fullname.Contains(keyword, StringComparison.OrdinalIgnoreCase)) ||
                    (!string.IsNullOrEmpty(a.CCCD) && a.CCCD.Contains(keyword, StringComparison.OrdinalIgnoreCase)) ||
                    (!string.IsNullOrEmpty(a.typeacc) && a.typeacc.Contains(keyword, StringComparison.OrdinalIgnoreCase))
                ).ToList();
            }

            AccountDataGrid.ItemsSource = displayed;
            UpdateSummaryMetrics(displayed);
        }

        private void UpdateSummaryMetrics(List<AccountBank> list)
        {
            int total = list.Count;
            int paymentCount = list.Count(a => a.typeacc == "Tài khoản thanh toán");
            int savingCount = list.Count(a => a.typeacc == "Tài khoản tiết kiệm");
            int loanCount = list.Count(a => a.typeacc == "Tài khoản vay");
            long totalBalance = list.Sum(a => (long)a.money);

            TxtTotalAccounts.Text = total.ToString("N0");
            TxtPaymentAccounts.Text = paymentCount.ToString("N0");
            TxtSavingAccounts.Text = savingCount.ToString("N0");
            TxtLoanAccounts.Text = loanCount.ToString("N0");
            TxtTotalBalance.Text = $"{totalBalance:N0} VNĐ";

            EmptyStatePanel.Visibility = total == 0 ? Visibility.Visible : Visibility.Collapsed;

            if (_isAdvancedFilterActive)
            {
                FilterBadge.Visibility = Visibility.Visible;
                TxtFilterInfo.Text = $"Đang lọc: {total} kết quả";
            }
            else
            {
                FilterBadge.Visibility = Visibility.Collapsed;
            }

            TxtFooterStatus.Text = $"Hiển thị {total:N0} tài khoản  ·  Rê chuột vào dòng để thao tác hoặc nhấp đúp để xem chi tiết";
        }
    }
}
