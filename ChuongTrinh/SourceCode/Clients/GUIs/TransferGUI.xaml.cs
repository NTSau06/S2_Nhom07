using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using BankingClientApp.Controls;
using BankingManagesandServicesApp.DBManages;

namespace BankingClientApp.GUIs
{
    /// <summary>
    /// Giao diện Chuyển khoản dành cho Khách hàng theo phong cách ATM đồng bộ với Rút tiền (Mục 1.6)
    /// và tuân thủ chặt chẽ Sequence Diagram 1.3.7 (Chuyển khoản).
    /// </summary>
    public partial class TransferGUI : Window
    {
        private readonly TransferControl tc = new TransferControl();
        private readonly string senderId;
        private readonly DispatcherTimer otpTimer;
        private readonly DispatcherTimer receiverLookupTimer;
        private readonly DispatcherTimer newBnfLookupTimer;

        private int senderBalance;
        private string senderName = "";
        private string senderPhone = "";
        private string DefaultDescription => string.IsNullOrWhiteSpace(senderName) ? "Chuyển khoản" : $"{senderName} chuyển khoản";
        private string checkedReceiver = "", checkedBank = "", checkedName = "", checkedDescription = "";
        private string lastCompletedIdtrs = "";
        private int checkedAmount, checkedFee;
        private bool loadingBeneficiary;
        private string currentView = "input"; // input | confirm | otp | success | history | beneficiary
        private List<TransactionBank> allHistory = new();

        public TransferGUI(string idacc)
        {
            InitializeComponent();
            senderId = idacc;
            otpTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            otpTimer.Tick += OtpTimer_Tick;

            receiverLookupTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(220) };
            receiverLookupTimer.Tick += (s, e) => { receiverLookupTimer.Stop(); LookupReceiverAccount(); };

            newBnfLookupTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(220) };
            newBnfLookupTimer.Tick += (s, e) => { newBnfLookupTimer.Stop(); LookupNewBeneficiaryAccount(); };

            Loaded += (s, e) => showTransferG();
            Closed += (s, e) => { otpTimer.Stop(); receiverLookupTimer.Stop(); newBnfLookupTimer.Stop(); };
        }

        /// <summary>Hiển thị giao diện chuyển khoản.</summary>
        public void showTransferG()
        {
            cbBank.ItemsSource = TransferControl.BankList;
            cbBank.SelectedIndex = 0;

            cbNewBnfBank.ItemsSource = TransferControl.BankList;
            cbNewBnfBank.SelectedIndex = 0;

            cbHistoryType.ItemsSource = new[] { "Tất cả loại", "Chuyển khoản", "Nhận chuyển khoản", "Phí giao dịch" };
            cbHistoryType.SelectedIndex = 0;

            LoadSender();
            LoadBeneficiary();
            LoadHistory();
            RefreshLockBanner();
            SwitchView("input");
        }

        /// <summary>Chuyển đổi giữa các màn hình con trong quy trình chuyển khoản / lịch sử / danh bạ.</summary>
        public void SwitchView(string view)
        {
            currentView = view;
            pnlStepInput.Visibility = view == "input" ? Visibility.Visible : Visibility.Collapsed;
            pnlStepConfirm.Visibility = view == "confirm" ? Visibility.Visible : Visibility.Collapsed;
            pnlStepOtp.Visibility = view == "otp" ? Visibility.Visible : Visibility.Collapsed;
            pnlStepSuccess.Visibility = view == "success" ? Visibility.Visible : Visibility.Collapsed;
            pnlHistoryView.Visibility = view == "history" ? Visibility.Visible : Visibility.Collapsed;
            pnlBeneficiaryView.Visibility = view == "beneficiary" ? Visibility.Visible : Visibility.Collapsed;

            bool isTransferMode = view is "input" or "confirm" or "otp" or "success";
            btnNavTransfer.Style = (Style)FindResource(isTransferMode ? "AtmHeaderActivePillButtonStyle" : "AtmHeaderPillButtonStyle");
            btnNavHistory.Style = (Style)FindResource(view == "history" ? "AtmHeaderActivePillButtonStyle" : "AtmHeaderPillButtonStyle");
            btnNavBeneficiary.Style = (Style)FindResource(view == "beneficiary" ? "AtmHeaderActivePillButtonStyle" : "AtmHeaderPillButtonStyle");

            switch (view)
            {
                case "input":
                    lblHeaderTitle.Text = "CHUYỂN KHOẢN - NHẬP THÔNG TIN GIAO DỊCH";
                    lblFooterHint.Text = "NHẬP THÔNG TIN NGƯỜI NHẬN VÀ SỐ TIỀN CHUYỂN, SAU ĐÓ NHẤN \"TIẾP TỤC KIỂM TRA\"";
                    break;
                case "confirm":
                    lblHeaderTitle.Text = "CHUYỂN KHOẢN - XÁC NHẬN THÔNG TIN & PHÍ";
                    lblFooterHint.Text = "KIỂM TRA KỸ THÔNG TIN NGƯỜI NHẬN TRƯỚC KHI NHẤN \"XÁC NHẬN & GỬI MÃ OTP\"";
                    break;
                case "otp":
                    lblHeaderTitle.Text = "CHUYỂN KHOẢN - XÁC THỰC MÃ OTP";
                    lblFooterHint.Text = "NHẬP MÃ OTP 6 CHỮ SỐ ĐỂ HOÀN TẤT GIAO DỊCH (SAI 3 LẦN TẠM KHÓA 15 PHÚT)";
                    break;
                case "success":
                    lblHeaderTitle.Text = "CHUYỂN KHOẢN - KẾT QUẢ & HÓA ĐƠN GIAO DỊCH";
                    lblFooterHint.Text = "CHỌN \"IN HÓA ĐƠN\" HOẶC \"CHUYỂN KHOẢN TIẾP\" ĐỂ TIẾP TỤC";
                    break;
                case "history":
                    lblHeaderTitle.Text = "CHUYỂN KHOẢN - LỊCH SỬ GIAO DỊCH";
                    lblFooterHint.Text = "NHẤP ĐÚP VÀO GIAO DỊCH ĐỂ XUẤT CHỨNG TỪ HOẶC NHẤN \"QUAY LẠI\"";
                    break;
                case "beneficiary":
                    lblHeaderTitle.Text = "CHUYỂN KHOẢN - DANH BẠ THỤ HƯỞNG";
                    lblFooterHint.Text = "CHỌN NGƯỜI THỤ HƯỞNG ĐỂ CHUYỂN TIỀN NHANH HOẶC THÊM LIÊN HỆ MỚI";
                    break;
            }
        }

        private void btnNavTransfer_Click(object sender, RoutedEventArgs e)
        {
            if (currentView is "history" or "beneficiary")
                SwitchView("input");
        }

        private void btnNavHistory_Click(object sender, RoutedEventArgs e)
        {
            otpTimer.Stop();
            LoadHistory();
            SwitchView("history");
        }

        private void btnNavBeneficiary_Click(object sender, RoutedEventArgs e)
        {
            otpTimer.Stop();
            LoadBeneficiary();
            SwitchView("beneficiary");
        }

        private void LoadSender()
        {
            try
            {
                AccountBank? acc = tc.loadsender(senderId);
                if (acc == null)
                {
                    MessageBox.Show("Không tìm thấy tài khoản nguồn.", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                    Close();
                    return;
                }
                senderBalance = acc.money;
                senderName = acc.fullname;
                senderPhone = acc.phone;
                lblSenderSub.Text = $"{acc.fullname}  •  STK: {acc.idacc} ({acc.typeacc})";
                lblBalance.Text = $"{acc.money:N0} VND";
                if (string.IsNullOrWhiteSpace(txtDescription.Text))
                {
                    txtDescription.Text = DefaultDescription;
                    lblDescCount.Text = $"{txtDescription.Text.Length}/150";
                }
            }
            catch (Exception ex)
            {
                ShowDbError(ex);
            }
        }

        private void LoadBeneficiary()
        {
            try
            {
                List<BeneficiaryContact> list = tc.loadbeneficiary(senderId);
                cbBeneficiary.ItemsSource = list;
                dgBeneficiaries.ItemsSource = list;
                lblBeneficiarySummary.Text = list.Count == 0
                    ? "Chưa có người thụ hưởng nào được lưu."
                    : $"Đang lưu {list.Count} người thụ hưởng.";
            }
            catch (Exception ex)
            {
                ShowDbError(ex);
            }
        }

        private void LoadHistory()
        {
            try
            {
                allHistory = tc.loadtransferhistory(senderId);
                ApplyHistoryFilter();
            }
            catch (Exception ex)
            {
                ShowDbError(ex);
            }
        }

        private void ApplyHistoryFilter()
        {
            if (dgHistory == null) return;
            string selected = cbHistoryType.SelectedItem as string ?? "Tất cả loại";
            var filtered = selected == "Tất cả loại"
                ? allHistory
                : allHistory.Where(t => t.transactionType == selected).ToList();
            dgHistory.ItemsSource = filtered;
            lblHistorySummary.Text = $"Hiển thị {filtered.Count} / {allHistory.Count} giao dịch gần nhất";
        }

        private void RefreshLockBanner()
        {
            if (tc.islocked(senderId, out DateTime until))
            {
                pnlLockWarning.Visibility = Visibility.Visible;
                lblLockWarning.Text = $"⚠ Chức năng chuyển khoản đang bị tạm khóa do nhập sai OTP {TransferControl.MaxOtpAttempts} lần liên tiếp. Vui lòng thử lại sau {until:HH:mm:ss}.";
            }
            else
            {
                pnlLockWarning.Visibility = Visibility.Collapsed;
            }
        }

        private void cbBeneficiary_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cbBeneficiary.SelectedItem is BeneficiaryContact b)
            {
                loadingBeneficiary = true;
                cbBank.SelectedItem = b.bankname;
                txtReceiver.Text = b.receiveraccount;
                loadingBeneficiary = false;
                LookupReceiverAccount();
            }
        }

        private void QuickAmount_Click(object sender, RoutedEventArgs e)
        {
            if (!txtAmount.IsEnabled) return;
            if (sender is Button btn && btn.Tag is string raw && int.TryParse(raw, out int val))
            {
                txtAmount.Text = val.ToString("N0");
                txtAmount.CaretIndex = txtAmount.Text.Length;
            }
        }

        private void txtAmount_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!IsLoaded) return;
            if (TransferControl.TryParseMoney(txtAmount.Text, out int val) && val > 0)
                lblAmountWords.Text = $"{val:N0} VND — {TransferControl.MoneyToVietnameseWords(val)}";
            else
                lblAmountWords.Text = "";
        }

        private void txtDescription_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (!IsLoaded) return;
            lblDescCount.Text = $"{txtDescription.Text.Length}/150";
        }

        private void Input_Changed(object sender, RoutedEventArgs e)
        {
            if (!IsLoaded) return;
            if (!loadingBeneficiary && (sender == txtReceiver || sender == cbBank))
                cbBeneficiary.SelectedItem = null;

            if (sender == cbBank)
            {
                receiverLookupTimer.Stop();
                LookupReceiverAccount();
            }
            else if (sender == txtReceiver)
            {
                receiverLookupTimer.Stop();
                receiverLookupTimer.Start();
            }
        }

        private void txtReceiver_LostFocus(object sender, RoutedEventArgs e)
        {
            receiverLookupTimer.Stop();
            LookupReceiverAccount();
        }

        private void LookupReceiverAccount()
        {
            if (pnlReceiverLookup == null) return;
            string acc = txtReceiver.Text.Trim();
            string bank = cbBank.SelectedItem as string ?? "";

            if (string.IsNullOrEmpty(acc))
            {
                pnlReceiverLookup.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FFFDF5"));
                pnlReceiverLookup.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E5C58A"));
                lblReceiverLookup.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#7A4306"));
                lblReceiverLookup.Text = "Chọn ngân hàng và nhập số tài khoản để tự động tra cứu tên chủ tài khoản.";
                return;
            }

            if (bank == TransferControl.InternalBank && acc == senderId)
            {
                pnlReceiverLookup.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FEF3C7"));
                pnlReceiverLookup.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F59E0B"));
                lblReceiverLookup.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#92400E"));
                lblReceiverLookup.Text = "⚠ Không thể chuyển khoản cho chính tài khoản nguồn.";
                return;
            }

            if (acc.Length < 6 || acc.Length > 20 || !acc.All(char.IsDigit) || string.IsNullOrWhiteSpace(bank))
            {
                ShowReceiverNotFound();
                return;
            }

            try
            {
                string? name = tc.checkreceiver(acc, bank);
                if (name != null)
                {
                    pnlReceiverLookup.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#DCFCE7"));
                    pnlReceiverLookup.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#4ADE80"));
                    lblReceiverLookup.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#15803D"));
                    lblReceiverLookup.Text = $"✔ Chủ tài khoản: {name}";
                }
                else
                {
                    ShowReceiverNotFound();
                }
            }
            catch
            {
                ShowReceiverNotFound();
            }
        }

        private void ShowReceiverNotFound()
        {
            pnlReceiverLookup.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FEE2E2"));
            pnlReceiverLookup.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F87171"));
            lblReceiverLookup.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#DC2626"));
            lblReceiverLookup.Text = "✘ Tài khoản không tồn tại";
        }

        private void ResetToInput()
        {
            otpTimer.Stop();
            pnlBeneficiarySuggest.Visibility = Visibility.Collapsed;
            lblBeneficiarySavedStatus.Visibility = Visibility.Collapsed;
            btnCheck.IsEnabled = true;
            RefreshLockBanner();
            SwitchView("input");
        }

        // ============== Sequence Bước 1, 2, 3 & Khối alt 1 (4.1 / 4.2 / 4.3.1–4.3.3) ==============
        private void btnCheck_Click(object sender, RoutedEventArgs e)
        {
            RefreshLockBanner();
            string bank = cbBank.SelectedItem as string ?? "";

            try
            {
                // [Sequence Bước 1 -> Bước 2] Khách hàng nhập thông tin (TK nhận, NH, số tiền, nội dung);
                // Giao diện chuyển khoản truyền toàn bộ thông tin giao dịch sang Xử lý chuyển khoản để kiểm tra.
                TransferCheckResult check = tc.checktransferinfo(
                    senderId, txtReceiver.Text, bank, txtAmount.Text, txtDescription.Text, DefaultDescription);

                switch (check.Status)
                {
                    case TransferCheckStatus.Locked:
                        MessageBox.Show(check.Message, "Tạm khóa", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;

                    // [Sequence 4.1.3] Nhánh alt [[ Người nhận không hợp lệ ]] -> Hiển thị thông báo lỗi và yêu cầu nhập lại
                    case TransferCheckStatus.InvalidReceiver:
                        ShowReceiverNotFound();
                        MessageBox.Show(check.Message, "Người nhận không hợp lệ", MessageBoxButton.OK, MessageBoxImage.Warning);
                        txtReceiver.Focus();
                        return;

                    case TransferCheckStatus.InvalidFormat:
                        MessageBox.Show(check.Message, "Thông tin chưa hợp lệ", MessageBoxButton.OK, MessageBoxImage.Warning);
                        if (check.FocusAmount) txtAmount.Focus();
                        return;

                    // [Sequence 4.2.3] Nhánh alt [[ Số dư không đủ ]] -> Hiển thị cảnh báo và yêu cầu sửa lại số tiền
                    case TransferCheckStatus.InsufficientBalance:
                        if (check.CurrentBalance >= 0)
                        {
                            senderBalance = check.CurrentBalance;
                            lblBalance.Text = $"{senderBalance:N0} VND";
                        }
                        MessageBox.Show(check.Message, "Số dư không đủ", MessageBoxButton.OK, MessageBoxImage.Warning);
                        txtAmount.Focus();
                        return;
                }

                // [Sequence 4.3.3] Nhánh alt [[ Thông tin hợp lệ ]] -> Hiển thị tên người nhận cùng phí giao dịch
                senderBalance = check.CurrentBalance;
                lblBalance.Text = $"{senderBalance:N0} VND";

                checkedReceiver = check.ReceiverAccount;
                checkedBank = check.BankName;
                checkedName = check.ReceiverName;
                checkedAmount = check.Amount;
                checkedFee = check.Fee;
                checkedDescription = check.Description;

                lblReceiverName.Text = checkedName;
                lblReceiverAcc.Text = checkedReceiver;
                lblReceiverBank.Text = checkedBank;
                lblConfirmAmount.Text = $"{checkedAmount:N0} VND";
                lblFee.Text = checkedFee == 0 ? "Miễn phí (0 VND)" : $"{checkedFee:N0} VND";
                lblFee.Foreground = checkedFee == 0
                    ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#15803D"))
                    : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#1E293B"));
                lblConfirmDesc.Text = checkedDescription;
                lblTotal.Text = $"{checkedAmount + checkedFee:N0} VND";
                lblAfterBalance.Text = $"Số dư dự kiến sau giao dịch: {(long)senderBalance - checkedAmount - checkedFee:N0} VND";

                btnConfirm.IsEnabled = true;
                SwitchView("confirm");
            }
            catch (Exception ex)
            {
                ShowDbError(ex);
            }
        }

        private void btnBackToInput_Click(object sender, RoutedEventArgs e) => ResetToInput();

        // ============== Sequence Bước 4.3.4–4.3.7: Xác nhận giao dịch & Yêu cầu OTP ==============
        private void btnConfirm_Click(object sender, RoutedEventArgs e)
        {
            // [Sequence 4.3.4] Khách hàng kiểm tra và xác nhận giao dịch
            SendOtp();
        }

        private void SendOtp()
        {
            // [Sequence 4.3.5 -> 4.3.6] Gửi yêu cầu xác nhận giao dịch sang Xử lý chuyển khoản -> Nhận yêu cầu xác thực OTP
            OtpRequestResult req = tc.confirmtransfer(senderId);
            if (!req.Success)
            {
                RefreshLockBanner();
                MessageBox.Show(req.Message, "Tạm khóa", MessageBoxButton.OK, MessageBoxImage.Warning);
                ResetToInput();
                return;
            }

            // [Sequence 4.3.7] Hiển thị màn hình nhập mã OTP cho Khách hàng
            string masked = senderPhone.Length >= 4 ? "******" + senderPhone.Substring(senderPhone.Length - 4) : senderPhone;
            int remainAttempts = tc.GetRemainingOtpAttempts(senderId);
            lblOtpInfo.Text = $"Mã OTP 6 chữ số đã gửi tới SĐT {masked} (hiệu lực {TransferControl.OtpLifetime.TotalMinutes:0} phút, còn {remainAttempts}/{TransferControl.MaxOtpAttempts} lần nhập).";
            lblOtpError.Text = "";
            txtOtp.Text = "";
            btnVerifyOtp.IsEnabled = btnResendOtp.IsEnabled = true;

            SwitchView("otp");
            UpdateOtpTimerDisplay();
            otpTimer.Start();

            MessageBox.Show($"[SMS mô phỏng]\nMã OTP xác thực giao dịch chuyển khoản của bạn là:\n\n{req.OtpCode}\n\nHiệu lực trong {TransferControl.OtpLifetime.TotalMinutes:0} phút.",
                "Tin nhắn OTP", MessageBoxButton.OK, MessageBoxImage.Information);
            txtOtp.Focus();
        }

        private void OtpTimer_Tick(object? sender, EventArgs e)
        {
            UpdateOtpTimerDisplay();
            if (!tc.HasActiveOtp)
            {
                otpTimer.Stop();
                lblOtpError.Text = "Mã OTP đã hết hạn. Vui lòng bấm \"Gửi lại mã OTP\".";
            }
        }

        private void UpdateOtpTimerDisplay()
        {
            TimeSpan left = tc.RemainingOtpTime;
            if (left <= TimeSpan.Zero)
            {
                lblOtpTimer.Text = "Hết hạn";
                lblOtpTimer.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#DC2626"));
                badgeOtpTimer.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FEE2E2"));
            }
            else
            {
                lblOtpTimer.Text = $"{(int)left.TotalMinutes:00}:{left.Seconds:00}";
                bool low = left.TotalSeconds <= 30;
                lblOtpTimer.Foreground = low
                    ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#DC2626"))
                    : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#B45309"));
                badgeOtpTimer.Background = low
                    ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FEE2E2"))
                    : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#FEF3C7"));
            }
        }

        private void btnResendOtp_Click(object sender, RoutedEventArgs e) => SendOtp();

        private void txtOtp_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter) btnVerifyOtp_Click(sender, e);
        }

        // ============== Sequence Bước 4.3.8–4.3.10.3.5.2: Kiểm tra OTP, Chuyển tiền & Gợi ý danh bạ ==============
        private void btnVerifyOtp_Click(object sender, RoutedEventArgs e)
        {
            // [Sequence 4.3.8 -> 4.3.9] Khách hàng nhập mã OTP -> Giao diện truyền mã OTP sang Xử lý chuyển khoản để kiểm tra
            OtpVerifyResult otpResult = tc.verifyOTP(senderId, txtOtp.Text);
            switch (otpResult.Code)
            {
                // [Sequence 4.3.10.2.2] Nhánh alt [[ Sai OTP dưới 3 lần ]] -> Hiển thị báo lỗi và cho phép nhập lại
                case 1:
                    lblOtpError.Text = otpResult.Message;
                    txtOtp.SelectAll();
                    txtOtp.Focus();
                    return;

                // [Sequence 4.3.10.1.2] Nhánh alt [[ Sai OTP quá 3 lần ]] -> Hiển thị thông báo tạm khóa chức năng
                case 2:
                    otpTimer.Stop();
                    MessageBox.Show(otpResult.Message, "Tạm khóa chức năng", MessageBoxButton.OK, MessageBoxImage.Error);
                    ResetToInput();
                    return;

                // Mã OTP đã hết hiệu lực
                case 3:
                    otpTimer.Stop();
                    lblOtpError.Text = otpResult.Message;
                    return;
            }

            // [Sequence 4.3.10.3] Nhánh alt [[ Mã OTP chính xác ]]
            otpTimer.Stop();
            btnVerifyOtp.IsEnabled = btnResendOtp.IsEnabled = false;
            TransferExecuteResult execResult;
            try
            {
                // [Sequence 4.3.10.3.1 -> 4.3.10.3.3 & 4.3.10.3.5.1]
                execResult = tc.executetransfer(
                    senderId, checkedReceiver, checkedBank, checkedName, checkedAmount, checkedFee, checkedDescription);
            }
            catch (InvalidOperationException ex)
            {
                MessageBox.Show(ex.Message, "Giao dịch thất bại", MessageBoxButton.OK, MessageBoxImage.Warning);
                ResetToInput();
                LoadSender();
                return;
            }
            catch (Exception ex)
            {
                ShowDbError(ex);
                ResetToInput();
                return;
            }

            lastCompletedIdtrs = execResult.TransactionId;
            LoadSender();
            LoadHistory();

            // [Sequence 4.3.10.3.4] Hiển thị thông báo giao dịch thành công cho Khách hàng
            lblSuccessId.Text = execResult.TransactionId;
            lblSuccessReceiver.Text = $"{checkedName} ({checkedReceiver} - {checkedBank})";
            lblSuccessAmount.Text = $"{checkedAmount:N0} VND";
            lblSuccessFee.Text = checkedFee == 0 ? "Miễn phí (0 VND)" : $"{checkedFee:N0} VND";
            lblSuccessDesc.Text = checkedDescription;
            lblSuccessTime.Text = execResult.TransactionTime.ToString("dd/MM/yyyy HH:mm:ss");

            // [Sequence 4.3.10.3.5.2] Khối opt [[ Gợi ý lưu danh bạ thụ hưởng ]]
            if (execResult.SuggestSaveBeneficiary)
            {
                lblBeneficiarySuggest.Text = execResult.BeneficiarySuggestionMessage;
                btnAddToBeneficiary.IsEnabled = true;
                pnlBeneficiarySuggest.Visibility = Visibility.Visible;
                lblBeneficiarySavedStatus.Visibility = Visibility.Collapsed;
            }
            else
            {
                pnlBeneficiarySuggest.Visibility = Visibility.Collapsed;
                lblBeneficiarySavedStatus.Text = "✔ Người nhận đã có trong danh bạ thụ hưởng.";
                lblBeneficiarySavedStatus.Visibility = Visibility.Visible;
            }

            SwitchView("success");
        }

        private void btnSuccessReceipt_Click(object sender, RoutedEventArgs e)
        {
            if (!string.IsNullOrEmpty(lastCompletedIdtrs))
                ExportReceipt(lastCompletedIdtrs);
        }

        // ============== Sequence Bước 4.3.10.3.5.3–4.3.10.3.5.8: Lưu danh bạ thụ hưởng ==============
        private void btnAddToBeneficiary_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (tc.savebeneficiary(senderId, checkedReceiver, checkedName, checkedBank, out string msg))
                {
                    pnlBeneficiarySuggest.Visibility = Visibility.Collapsed;
                    lblBeneficiarySavedStatus.Text = "✔ Đã lưu vào danh bạ thụ hưởng.";
                    lblBeneficiarySavedStatus.Visibility = Visibility.Visible;
                    LoadBeneficiary();
                    MessageBox.Show(msg, "Lưu danh bạ thành công", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    pnlBeneficiarySuggest.Visibility = Visibility.Collapsed;
                    lblBeneficiarySavedStatus.Text = "✔ " + msg;
                    lblBeneficiarySavedStatus.Visibility = Visibility.Visible;
                }
            }
            catch (Exception ex)
            {
                ShowDbError(ex);
            }
        }

        private void btnDismissSuggest_Click(object sender, RoutedEventArgs e) => pnlBeneficiarySuggest.Visibility = Visibility.Collapsed;

        private void btnTransferNext_Click(object sender, RoutedEventArgs e)
        {
            lastCompletedIdtrs = "";
            ClearForm();
            LoadSender();
            LoadBeneficiary();
            LoadHistory();
            SwitchView("input");
            txtReceiver.Focus();
        }

        private void ExportReceipt(string idtrs)
        {
            try
            {
                string? path = tc.exportreceipt(idtrs);
                if (path != null)
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(path) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                MessageBox.Show("Không xuất được chứng từ: " + ex.Message, "Lỗi", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void cbHistoryType_SelectionChanged(object sender, SelectionChangedEventArgs e) => ApplyHistoryFilter();

        private void btnRefreshHistory_Click(object sender, RoutedEventArgs e)
        {
            LoadSender();
            LoadHistory();
        }

        private void btnExportSelected_Click(object sender, RoutedEventArgs e)
        {
            if (dgHistory.SelectedItem is TransactionBank trs)
                ExportReceipt(trs.idtrs);
            else
                MessageBox.Show("Vui lòng chọn một giao dịch để xuất chứng từ.", "Chưa chọn giao dịch", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void dgHistory_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (dgHistory.SelectedItem is TransactionBank trs) ExportReceipt(trs.idtrs);
        }

        // ---------- Danh bạ thụ hưởng ----------
        private void btnToggleAddBnf_Click(object sender, RoutedEventArgs e)
        {
            bool show = pnlAddBnfForm.Visibility != Visibility.Visible;
            pnlAddBnfForm.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
            if (show)
            {
                ResetNewBnfForm();
                txtNewBnfAcc.Focus();
            }
        }

        private void btnCancelNewBnf_Click(object sender, RoutedEventArgs e)
        {
            ResetNewBnfForm();
            pnlAddBnfForm.Visibility = Visibility.Collapsed;
        }

        private void ResetNewBnfForm()
        {
            newBnfLookupTimer.Stop();
            cbNewBnfBank.SelectedIndex = 0;
            txtNewBnfAcc.Text = "";
            txtNewBnfName.Text = "";
            lblNewBnfStatus.Text = "Chọn ngân hàng và nhập số tài khoản để tự động hiện tên chủ tài khoản.";
            lblNewBnfStatus.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#7A4306"));
        }

        private void NewBnfInput_Changed(object sender, RoutedEventArgs e)
        {
            if (!IsLoaded) return;
            if (sender == cbNewBnfBank)
            {
                newBnfLookupTimer.Stop();
                LookupNewBeneficiaryAccount();
            }
            else if (sender == txtNewBnfAcc)
            {
                newBnfLookupTimer.Stop();
                newBnfLookupTimer.Start();
            }
        }

        private void txtNewBnfAcc_LostFocus(object sender, RoutedEventArgs e)
        {
            newBnfLookupTimer.Stop();
            LookupNewBeneficiaryAccount();
        }

        private void LookupNewBeneficiaryAccount()
        {
            string bank = cbNewBnfBank.SelectedItem as string ?? "";
            string acc = txtNewBnfAcc.Text.Trim();
            if (string.IsNullOrEmpty(acc))
            {
                txtNewBnfName.Text = "";
                lblNewBnfStatus.Text = "Chọn ngân hàng và nhập số tài khoản để tự động hiện tên chủ tài khoản.";
                lblNewBnfStatus.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#7A4306"));
                return;
            }
            if (bank == TransferControl.InternalBank && acc == senderId)
            {
                txtNewBnfName.Text = "";
                lblNewBnfStatus.Text = "⚠ Không thể thêm chính tài khoản của bạn vào danh bạ thụ hưởng.";
                lblNewBnfStatus.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#DC2626"));
                return;
            }
            if (acc.Length < 6 || acc.Length > 20 || !acc.All(char.IsDigit) || string.IsNullOrWhiteSpace(bank))
            {
                txtNewBnfName.Text = "";
                lblNewBnfStatus.Text = "✘ Tài khoản không tồn tại";
                lblNewBnfStatus.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#DC2626"));
                return;
            }
            try
            {
                string? found = tc.checkreceiver(acc, bank);
                if (found != null)
                {
                    txtNewBnfName.Text = found;
                    lblNewBnfStatus.Text = $"✔ Chủ tài khoản: {found}";
                    lblNewBnfStatus.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#15803D"));
                }
                else
                {
                    txtNewBnfName.Text = "";
                    lblNewBnfStatus.Text = "✘ Tài khoản không tồn tại";
                    lblNewBnfStatus.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#DC2626"));
                }
            }
            catch (Exception ex)
            {
                ShowDbError(ex);
            }
        }

        private void btnAddNewBnf_Click(object sender, RoutedEventArgs e)
        {
            string bank = cbNewBnfBank.SelectedItem as string ?? "";
            string acc = txtNewBnfAcc.Text.Trim();
            string name = txtNewBnfName.Text.Trim();

            if (string.IsNullOrWhiteSpace(bank))
            {
                MessageBox.Show("Vui lòng chọn ngân hàng.", "Thiếu thông tin", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (acc.Length < 6 || acc.Length > 20 || !acc.All(char.IsDigit))
            {
                MessageBox.Show("Tài khoản không tồn tại. Số tài khoản phải gồm 6–20 chữ số.", "Tài khoản không tồn tại", MessageBoxButton.OK, MessageBoxImage.Warning);
                txtNewBnfAcc.Focus();
                return;
            }
            if (bank == TransferControl.InternalBank && acc == senderId)
            {
                MessageBox.Show("Không thể thêm chính tài khoản nguồn vào danh bạ thụ hưởng.", "Không hợp lệ", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                string? found = tc.checkreceiver(acc, bank);
                if (found == null)
                {
                    lblNewBnfStatus.Text = "✘ Tài khoản không tồn tại";
                    lblNewBnfStatus.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#DC2626"));
                    MessageBox.Show("Tài khoản không tồn tại tại ngân hàng đã chọn.", "Tài khoản không tồn tại", MessageBoxButton.OK, MessageBoxImage.Warning);
                    txtNewBnfAcc.Focus();
                    return;
                }
                if (string.IsNullOrWhiteSpace(name))
                    name = found;

                if (tc.checkbeneficiaryexists(senderId, acc, bank))
                {
                    MessageBox.Show("Người thụ hưởng này đã tồn tại trong danh bạ.", "Đã tồn tại", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                if (tc.savebeneficiary(senderId, acc, name, bank))
                {
                    LoadBeneficiary();
                    ResetNewBnfForm();
                    pnlAddBnfForm.Visibility = Visibility.Collapsed;
                    MessageBox.Show($"Đã thêm {name} ({acc} - {bank}) vào danh bạ thụ hưởng.", "Thành công", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                ShowDbError(ex);
            }
        }

        private void UseBeneficiary(BeneficiaryContact b)
        {
            ClearForm();
            loadingBeneficiary = true;
            cbBank.SelectedItem = b.bankname;
            txtReceiver.Text = b.receiveraccount;
            cbBeneficiary.SelectedItem = b;
            loadingBeneficiary = false;
            SwitchView("input");
            LookupReceiverAccount();
            txtAmount.Focus();
        }

        private void btnUseBeneficiary_Click(object sender, RoutedEventArgs e)
        {
            if (dgBeneficiaries.SelectedItem is BeneficiaryContact b)
                UseBeneficiary(b);
            else
                MessageBox.Show("Vui lòng chọn một người thụ hưởng trong danh bạ.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void dgBeneficiaries_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (dgBeneficiaries.SelectedItem is BeneficiaryContact b) UseBeneficiary(b);
        }

        private void btnDeleteBeneficiary_Click(object sender, RoutedEventArgs e)
        {
            if (dgBeneficiaries.SelectedItem is not BeneficiaryContact b)
            {
                MessageBox.Show("Vui lòng chọn người thụ hưởng cần xóa.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            if (MessageBox.Show($"Xóa \"{b.receivername}\" ({b.receiveraccount} - {b.bankname}) khỏi danh bạ thụ hưởng?",
                    "Xác nhận xóa", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                try
                {
                    tc.deletebeneficiary(b.idbnf);
                    LoadBeneficiary();
                }
                catch (Exception ex)
                {
                    ShowDbError(ex);
                }
            }
        }

        private void ClearForm()
        {
            receiverLookupTimer.Stop();
            loadingBeneficiary = true;
            cbBeneficiary.SelectedItem = null;
            cbBank.SelectedIndex = 0;
            txtReceiver.Text = "";
            txtAmount.Text = "";
            lblAmountWords.Text = "";
            txtDescription.Text = DefaultDescription;
            lblDescCount.Text = $"{txtDescription.Text.Length}/150";
            loadingBeneficiary = false;
            LookupReceiverAccount();
            ResetToInput();
        }

        private void btnReset_Click(object sender, RoutedEventArgs e) => ClearForm();

        private void btnBack_Click(object sender, RoutedEventArgs e)
        {
            if (currentView is "confirm" or "otp")
            {
                ResetToInput();
                return;
            }
            if (currentView is "history" or "beneficiary")
            {
                SwitchView("input");
                return;
            }
            Close();
        }

        private static void ShowDbError(Exception ex)
            => MessageBox.Show("Lỗi kết nối/thao tác cơ sở dữ liệu:\n" + ex.Message, "Lỗi CSDL", MessageBoxButton.OK, MessageBoxImage.Error);
    }
}
