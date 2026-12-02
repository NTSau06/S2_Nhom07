using BankingManagesandServicesApp.Controls;
using BankingManagesandServicesApp.DBConnectandManages;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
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

        private readonly Dictionary<string, string> _idToCccdMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, string> _idToTypeMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, long> _idToMoneyMap = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);

        private static readonly string[] MoneyPresets =
        {
            "100000 VND",
            "200000 VND",
            "500000 VND",
            "1000000 VND",
            "2000000 VND",
            "3000000 VND",
            "5000000 VND"
        };

        public AccountBankSearchGUI(AccountBankingManageOverviewGUI? ownerOverview = null)
        {
            InitializeComponent();
            abc = new AccountBankingControl();
            _ownerOverview = ownerOverview;

            LoadAccountIdItems();
            LoadMoneyPresets();
        }

        public void showABSearchG()
        {
            LoadAccountIdItems();
            base.Show();
        }

        private void LoadAccountIdItems()
        {
            string currentText = GetComboBoxText(CboSearchId);
            _idToCccdMap.Clear();
            _idToTypeMap.Clear();
            _idToMoneyMap.Clear();

            List<AccountBank> allAccounts = abc.showallaccountbank() ?? new List<AccountBank>();
            List<string> accountIds = new List<string>();

            foreach (AccountBank acc in allAccounts)
            {
                if (!string.IsNullOrWhiteSpace(acc.idacc))
                {
                    string idTrim = acc.idacc.Trim();
                    if (!_idToCccdMap.ContainsKey(idTrim))
                    {
                        _idToCccdMap[idTrim] = acc.CCCD?.Trim() ?? string.Empty;
                        _idToTypeMap[idTrim] = acc.typeacc?.Trim() ?? string.Empty;
                        _idToMoneyMap[idTrim] = Convert.ToInt64(acc.money);
                        accountIds.Add(idTrim);
                    }
                }
            }

            CboSearchId.ItemsSource = accountIds;

            if (!string.IsNullOrEmpty(currentText))
            {
                CboSearchId.Text = currentText;
            }
        }

        private void LoadMoneyPresets()
        {
            CboMinMoney.ItemsSource = MoneyPresets.ToList();
            CboMaxMoney.ItemsSource = MoneyPresets.ToList();
        }

        private void CboSearchId_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            string? selectedId = CboSearchId.SelectedItem as string;
            if (!string.IsNullOrWhiteSpace(selectedId))
            {
                string idTrim = selectedId.Trim();

                if (_idToCccdMap.TryGetValue(idTrim, out string? cccd))
                {
                    TxtSearchCCCD.Text = cccd;
                }

                if (_idToTypeMap.TryGetValue(idTrim, out string? typeAcc))
                {
                    SelectSearchType(typeAcc);
                }

                if (_idToMoneyMap.TryGetValue(idTrim, out long money))
                {
                    ApplyClosestMoneyRange(money);
                }
            }
        }
        private void SelectSearchType(string? typeAcc)
        {
            if (string.IsNullOrWhiteSpace(typeAcc))
            {
                CboSearchType.SelectedIndex = 0;
                return;
            }

            for (int i = 0; i < CboSearchType.Items.Count; i++)
            {
                if (CboSearchType.Items[i] is ComboBoxItem item)
                {
                    string content = item.Content?.ToString()?.Trim() ?? string.Empty;
                    if (string.Equals(content, typeAcc.Trim(), StringComparison.OrdinalIgnoreCase))
                    {
                        CboSearchType.SelectedIndex = i;
                        return;
                    }
                }
            }

            CboSearchType.SelectedIndex = 0;
        }

        private void ApplyClosestMoneyRange(long money)
        {
            var presets = MoneyPresets
                .Select(p => new
                {
                    Text = p,
                    Amount = long.TryParse(ExtractMoneyNumberText(p), out long val) ? val : 0L
                })
                .OrderBy(x => x.Amount)
                .ToList();

            if (presets.Count == 0) return;

            long lowestPresetAmount = presets[0].Amount;   // 100,000
            long highestPresetAmount = presets[^1].Amount; // 5,000,000

            // Trường hợp số dư nhỏ hơn hoặc bằng 50,000 (mức tối thiểu hệ thống)
            if (money <= 50000)
            {
                SetEditableMoneyComboBox(CboMinMoney, "50000");
                SetEditableMoneyComboBox(CboMaxMoney, presets[0].Text); // "100000 VND"
                return;
            }

            // Trường hợp lớn hơn mốc cao nhất (5,000,000 VND): Min = 5000000 VND, Max để trống
            if (money > highestPresetAmount)
            {
                SetEditableMoneyComboBox(CboMinMoney, presets[^1].Text);
                SetEditableMoneyComboBox(CboMaxMoney, null);
                return;
            }

            string minPreset;
            string maxPreset;

            if (presets.Count == 1)
            {
                minPreset = presets[0].Text;
                maxPreset = presets[0].Text;
            }
            else if (money <= lowestPresetAmount)
            {
                minPreset = presets[0].Text;
                maxPreset = presets[1].Text;
            }
            else
            {
                int idx = 0;
                for (int i = 0; i < presets.Count - 1; i++)
                {
                    if (money >= presets[i].Amount && money <= presets[i + 1].Amount)
                    {
                        idx = i;
                        break;
                    }
                }

                minPreset = presets[idx].Text;
                maxPreset = presets[idx + 1].Text;
            }

            SetEditableMoneyComboBox(CboMinMoney, minPreset);
            SetEditableMoneyComboBox(CboMaxMoney, maxPreset);
        }

        private void SetEditableComboBoxValue(ComboBox comboBox, string? presetValue)
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                if (string.IsNullOrWhiteSpace(presetValue))
                {
                    comboBox.SelectedIndex = -1;
                    comboBox.Text = string.Empty;
                }
                else
                {
                    comboBox.SelectedItem = presetValue;
                    comboBox.Text = presetValue;
                }
            }));
        }

        private void SetEditableMoneyComboBox(ComboBox comboBox, string? presetValue)
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                if (string.IsNullOrWhiteSpace(presetValue))
                {
                    comboBox.SelectedItem = null;
                    comboBox.SelectedIndex = -1;
                    comboBox.Text = string.Empty;
                }
                else
                {
                    comboBox.SelectedItem = presetValue;
                    comboBox.Text = presetValue;
                }
            }));
        }

        private static string GetComboBoxText(ComboBox? comboBox)
        {
            if (comboBox == null) return string.Empty;

            if (comboBox.SelectedItem is ComboBoxItem item)
            {
                return item.Content?.ToString()?.Trim() ?? string.Empty;
            }

            if (comboBox.SelectedItem != null)
            {
                return comboBox.SelectedItem.ToString()?.Trim() ?? string.Empty;
            }

            return comboBox.Text?.Trim() ?? string.Empty;
        }

        private static string ExtractMoneyNumberText(string rawInput)
        {
            string trimmed = rawInput?.Trim() ?? string.Empty;
            if (string.IsNullOrEmpty(trimmed))
            {
                return string.Empty;
            }

            // Lấy phần chữ số đầu tiên (ví dụ "100000 VND" -> "100000", "1,000,000 VND" -> "1000000")
            string digitsOnly = Regex.Replace(trimmed, @"[^\d]", "");
            return string.IsNullOrEmpty(digitsOnly) ? trimmed : digitsOnly;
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
            string searchId = GetComboBoxText(CboSearchId);
            string minMoneyClean = ExtractMoneyNumberText(GetComboBoxText(CboMinMoney));
            string maxMoneyClean = ExtractMoneyNumberText(GetComboBoxText(CboMaxMoney));

            string selectedType = CboSearchType.SelectedItem is ComboBoxItem item
                ? item.Content?.ToString() ?? "Tất cả"
                : "Tất cả";

            int isValid = abc.searchaccountscontrol(
                searchId,
                TxtSearchCCCD.Text.Trim(),
                selectedType,
                minMoneyClean,
                maxMoneyClean,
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
            CboSearchId.SelectedIndex = -1;
            CboSearchId.Text = string.Empty;
            TxtSearchCCCD.Text = string.Empty;

            CboMinMoney.SelectedIndex = -1;
            CboMinMoney.Text = string.Empty;

            CboMaxMoney.SelectedIndex = -1;
            CboMaxMoney.Text = string.Empty;

            CboSearchType.SelectedIndex = 0;
        }

        private void SukienDong(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}