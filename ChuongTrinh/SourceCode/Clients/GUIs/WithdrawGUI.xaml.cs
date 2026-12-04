using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using BankingClientApp.Controls;
using BankingManagesandServicesApp.DBManages;

namespace BankingClientApp.GUIs
{
    /// <summary>
    /// Giao diện Rút tiền mặt 3 bước đồng bộ Mục 1.6 (Chọn mệnh giá → Nhập số khác → Lựa chọn xuất hóa đơn)
    /// và Sequence Diagram 1.3.2 (UC1.2.2 Rút tiền).
    /// </summary>
    public partial class WithdrawGUI : Window
    {
        private readonly ClientServiceControl ctrl = new ClientServiceControl();
        private readonly string accountId;
        private CashServiceResult? lastResult;

        public WithdrawGUI(string idacc)
        {
            InitializeComponent();
            accountId = idacc;
            Loaded += (_, _) => LoadInfo();
        }

        // [Sequence 1.3.2 - Bước 1] Mở giao diện dịch vụ rút tiền
        private void LoadInfo()
        {
            try
            {
                AccountBank? acc = ctrl.loadaccount(accountId);
                if (acc == null)
                {
                    MessageBox.Show("Không tìm thấy tài khoản.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                    Close();
                    return;
                }
                lblBalance.Text = $"{acc.money:N0} VND";

                var (minLimit, maxLimit) = ctrl.GetTransactionLimits();
                int effMin = Math.Max(ClientServiceControl.WithdrawUnit, minLimit);
                lblLimits.Text = $"Số tiền phải là bội số của 50,000 VND (từ {effMin:N0} đến {maxLimit:N0} VND) và không vượt quá số dư khả dụng";
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi kết nối CSDL:\n" + ex.Message, "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ShowStep(string step)
        {
            pnlSelectAmount.Visibility = step == "select" ? Visibility.Visible : Visibility.Collapsed;
            pnlCustomAmount.Visibility = step == "custom" ? Visibility.Visible : Visibility.Collapsed;
            pnlReceiptChoice.Visibility = step == "receipt" ? Visibility.Visible : Visibility.Collapsed;
            pnlDone.Visibility = step == "done" ? Visibility.Visible : Visibility.Collapsed;

            switch (step)
            {
                case "select":
                    lblHeaderTitle.Text = "RÚT TIỀN MẶT - CHỌN SỐ TIỀN CẦN RÚT";
                    lblFooterHint.Text = "CHỌN MỆNH GIÁ HOẶC NHẤN \"SỐ KHÁC\" ĐỂ NHẬP TÙY Ý";
                    break;
                case "custom":
                    lblHeaderTitle.Text = "RÚT TIỀN MẶT - NHẬP SỐ TIỀN CẦN RÚT";
                    lblFooterHint.Text = "NHẤN \"QUAY LẠI\" ĐỂ CHỌN LẠI MỆNH GIÁ CÓ SẴN";
                    txtAmount.Focus();
                    break;
                case "receipt":
                    lblHeaderTitle.Text = "LỰA CHỌN XUẤT HÓA ĐƠN GIAO DỊCH";
                    lblFooterHint.Text = "VUI LÒNG LỰA CHỌN ĐỂ HOÀN TẤT PHIÊN GIAO DỊCH";
                    break;
                case "done":
                    lblHeaderTitle.Text = "RÚT TIỀN MẶT - HOÀN TẤT GIAO DỊCH";
                    lblFooterHint.Text = "CẢM ƠN QUÝ KHÁCH ĐÃ SỬ DỤNG DỊCH VỤ NGÂN HÀNG NHÓM 07";
                    break;
            }
        }

        // Bấm chọn mệnh giá có sẵn (200k, 500k, 1M, 2M, 3M, 5M)
        private void PresetWithdraw_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button btn && btn.Tag is string raw)
                ExecuteWithdraw(raw);
        }

        // Bấm nút SỐ KHÁC -> chuyển sang giao diện Nhập số tiền cần rút (image27.png)
        private void btnOtherAmount_Click(object sender, RoutedEventArgs e)
        {
            txtAmount.Text = "";
            lblAmountWords.Text = "";
            ShowStep("custom");
        }

        private void btnClearAmount_Click(object sender, RoutedEventArgs e)
        {
            txtAmount.Text = "";
            lblAmountWords.Text = "";
            txtAmount.Focus();
        }

        private void txtAmount_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (MoneyHelper.TryParseMoney(txtAmount.Text, out int val) && val > 0)
                lblAmountWords.Text = $"{val:N0} VND — {MoneyHelper.MoneyToVietnameseWords(val)}";
            else
                lblAmountWords.Text = "";
        }

        // [Sequence 1.3.2 - Bước 2 -> 4.1.4 & 4.2.2] Nhập số tiền rút -> Kiểm tra & xử lý
        private void btnWithdraw_Click(object sender, RoutedEventArgs e) => ExecuteWithdraw(txtAmount.Text);

        private void ExecuteWithdraw(string amountText)
        {
            try
            {
                CashServiceResult res = ctrl.withdraw(accountId, amountText);

                // [Sequence 4.2.2] Số tiền nhập không đúng quy định -> Hiển thị thông báo lỗi
                if (!res.Success)
                {
                    MessageBox.Show(res.Message, "Số tiền nhập không hợp lệ", MessageBoxButton.OK, MessageBoxImage.Warning);
                    if (pnlCustomAmount.Visibility == Visibility.Visible)
                    {
                        txtAmount.Focus();
                        txtAmount.SelectAll();
                    }
                    return;
                }

                // [Sequence 4.1.4] Hiển thị thông báo "Số tiền nhập hợp lệ" và chuyển sang giao diện lựa chọn xuất hóa đơn
                lastResult = res;
                lblBalance.Text = $"{res.NewBalance:N0} VND";
                lblChoiceSummary.Text =
                    $"✔ Số tiền nhập hợp lệ — Mã GD: {res.TransactionId}  •  Rút: {res.Amount:N0} VND  •  Số dư mới: {res.NewBalance:N0} VND";

                ShowStep("receipt");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi thực hiện rút tiền:\n" + ex.Message, "Lỗi CSDL", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // [Sequence 1.3.2 - Bước 4.1.5 -> 4.1.10] Khách hàng chọn xuất hóa đơn
        private void btnExportReceipt_Click(object sender, RoutedEventArgs e)
        {
            if (lastResult == null) return;
            try
            {
                var (trs, path) = ctrl.exportwithdrawreceipt(lastResult.TransactionId);
                ShowFinalSuccess(withReceipt: true, trs, path);
                if (!string.IsNullOrEmpty(path))
                {
                    Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Không xuất được hóa đơn:\n" + ex.Message, "Cảnh báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                ShowFinalSuccess(withReceipt: false, null, null);
            }
        }

        private void btnSkipReceipt_Click(object sender, RoutedEventArgs e) => ShowFinalSuccess(withReceipt: false, null, null);

        // [Sequence 1.3.2 - Bước 4.1.10] Hiển thị "Giao dịch thành công" và hướng dẫn lấy tiền, hóa đơn
        private void ShowFinalSuccess(bool withReceipt, TransactionBank? trs, string? receiptPath)
        {
            if (lastResult == null) return;
            lblDoneDetails.Text =
                $"Mã GD      : {trs?.idtrs ?? lastResult.TransactionId}\n" +
                $"Tài khoản  : {accountId}\n" +
                $"Loại GD    : Rút tiền mặt\n" +
                $"Số tiền rút: {lastResult.Amount:N0} VND\n" +
                $"Số dư mới  : {lastResult.NewBalance:N0} VND\n" +
                $"Thời gian  : {(trs?.transactionTime ?? lastResult.TransactionTime):dd/MM/yyyy HH:mm:ss}";

            lblGuidance.Text = withReceipt
                ? $"Hướng dẫn ATM: Vui lòng nhận lại thẻ, nhận tiền mặt tại khe trả tiền và nhận hóa đơn giao dịch.\nTệp hóa đơn: {receiptPath}"
                : "Hướng dẫn ATM: Vui lòng nhận lại thẻ và nhận tiền mặt tại khe trả tiền. Cảm ơn quý khách đã sử dụng dịch vụ!";

            ShowStep("done");
        }

        private void btnNewWithdraw_Click(object sender, RoutedEventArgs e)
        {
            lastResult = null;
            txtAmount.Text = "";
            lblAmountWords.Text = "";
            LoadInfo();
            ShowStep("select");
        }

        private void btnBack_Click(object sender, RoutedEventArgs e)
        {
            if (pnlCustomAmount.Visibility == Visibility.Visible || pnlReceiptChoice.Visibility == Visibility.Visible)
            {
                LoadInfo();
                ShowStep("select");
                return;
            }
            Close();
        }

        private void btnHome_Click(object sender, RoutedEventArgs e) => Close();
    }
}
