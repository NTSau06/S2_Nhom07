using System;
using System.Collections.Generic;
using System.Linq;
using BankingManagesandServicesApp.DBManages;

namespace BankingClientApp.Controls
{
    /// <summary>Trạng thái kết quả kiểm tra thông tin chuyển khoản (Sequence Bước 2–4.3.2).</summary>
    public enum TransferCheckStatus
    {
        Valid,
        Locked,
        InvalidFormat,
        InvalidReceiver,
        InsufficientBalance
    }

    /// <summary>Kết quả kiểm tra thông tin giao dịch từ Xử lý chuyển khoản trả về Giao diện.</summary>
    public class TransferCheckResult
    {
        public TransferCheckStatus Status { get; set; }
        public string Message { get; set; } = "";
        public string ReceiverAccount { get; set; } = "";
        public string BankName { get; set; } = "";
        public string ReceiverName { get; set; } = "";
        public int Amount { get; set; }
        public int Fee { get; set; }
        public int CurrentBalance { get; set; }
        public string Description { get; set; } = "";
        public DateTime LockedUntil { get; set; }
        public bool FocusAmount { get; set; }
    }

    /// <summary>Kết quả yêu cầu xác nhận giao dịch và phát hành mã OTP (Sequence Bước 4.3.5–4.3.6).</summary>
    public class OtpRequestResult
    {
        public bool Success { get; set; }
        public bool IsLocked { get; set; }
        public string OtpCode { get; set; } = "";
        public string Message { get; set; } = "";
        public DateTime LockedUntil { get; set; }
    }

    /// <summary>Kết quả kiểm tra mã OTP (Sequence Bước 4.3.9–4.3.10.2.1).</summary>
    public class OtpVerifyResult
    {
        /// <summary>0: Chính xác, 1: Sai dưới 3 lần, 2: Sai đủ 3 lần / đang tạm khóa, 3: Hết hạn OTP.</summary>
        public int Code { get; set; }
        public string Message { get; set; } = "";
        public int RemainingAttempts { get; set; }
        public DateTime LockedUntil { get; set; }
    }

    /// <summary>Kết quả thực hiện chuyển tiền và gợi ý lưu danh bạ (Sequence Bước 4.3.10.3.1–4.3.10.3.5.1).</summary>
    public class TransferExecuteResult
    {
        public string TransactionId { get; set; } = "";
        public DateTime TransactionTime { get; set; }
        public string Message { get; set; } = "";
        public bool SuggestSaveBeneficiary { get; set; }
        public string BeneficiarySuggestionMessage { get; set; } = "";
    }

    /// <summary>
    /// Lớp Xử lý chuyển khoản (Lifeline: "Xử lý chuyển khoản" trong Sequence Diagram Chuyển khoản).
    /// </summary>
    public class TransferControl
    {
        private readonly AccountBank ab = new AccountBank();
        private readonly TransactionBank tb = new TransactionBank();
        private readonly BeneficiaryContact bc = new BeneficiaryContact();

        // ----- Quy định nghiệp vụ -----
        public const string InternalBank = "Ngân hàng Nhóm 07 (nội bộ)";
        public const int MinAmount = 10_000;            // số tiền chuyển tối thiểu
        public const int MaxAmount = 500_000_000;       // số tiền chuyển tối đa / giao dịch
        public const int MinRemain = 50_000;            // số dư tối thiểu phải còn lại (ràng buộc money >= 50000)
        public const int InterbankFee = 5_500;          // phí chuyển liên ngân hàng
        public const int MaxOtpAttempts = 3;            // số lần nhập sai OTP tối đa trước khi tạm khóa
        public static readonly TimeSpan OtpLifetime = TimeSpan.FromMinutes(2);
        public static readonly TimeSpan LockDuration = TimeSpan.FromMinutes(15);

        public static readonly string[] BankList =
        {
            InternalBank, "Vietcombank", "VietinBank", "BIDV", "Techcombank", "MB Bank", "ACB"
        };

        /// <summary>
        /// Danh bạ mô phỏng tra cứu tài khoản ngân hàng khác (thay cho cổng liên ngân hàng NAPAS thật).
        /// Khóa: "Ngân hàng|Số tài khoản".
        /// </summary>
        private static readonly Dictionary<string, string> ExternalDirectory = new Dictionary<string, string>
        {
            { "Vietcombank|0071001234567", "NGUYEN THI HOA" },
            { "Vietcombank|0071009876543", "TRAN MINH KHOA" },
            { "VietinBank|101867543210", "LE THANH TUNG" },
            { "BIDV|31410001234567", "PHAM QUOC VIET" },
            { "Techcombank|19033456789012", "DO THU TRANG" },
            { "MB Bank|0987654321", "VU DUC ANH" },
            { "ACB|123456789", "NGO BAO NGOC" }
        };

        // ----- Trạng thái OTP (mô phỏng gửi SMS) -----
        // Lưu số lần sai OTP và thời điểm tạm khóa theo từng tài khoản để tránh lách khóa khi gửi lại/nhập lại
        private string? currentOtp;
        private DateTime otpExpire;
        private string activeSenderId = "";
        private static readonly Dictionary<string, int> wrongOtpCounts = new Dictionary<string, int>();
        private static readonly Dictionary<string, DateTime> lockedUntil = new Dictionary<string, DateTime>();

        public int RemainingOtpAttempts => GetRemainingOtpAttempts(activeSenderId);
        public TimeSpan RemainingOtpTime => currentOtp == null ? TimeSpan.Zero : (otpExpire > DateTime.Now ? otpExpire - DateTime.Now : TimeSpan.Zero);
        public bool HasActiveOtp => currentOtp != null && DateTime.Now <= otpExpire;

        private static int GetWrongOtpCount(string senderId)
        {
            return !string.IsNullOrEmpty(senderId) && wrongOtpCounts.TryGetValue(senderId, out int count) ? count : 0;
        }

        public int GetRemainingOtpAttempts(string senderId)
        {
            return Math.Max(0, MaxOtpAttempts - GetWrongOtpCount(senderId));
        }

        // ============== Đăng nhập khách hàng & tải thông tin tài khoản nguồn ==============

        public AccountBank? checkcustomerlogin(string idacc, string password)
        {
            AccountBank? acc = ab.detailaccount(idacc);
            return acc != null && acc.passwordacc == password ? acc : null;
        }

        public List<AccountBank> loadallaccounts() => ab.queryaccount("");

        public AccountBank? loadsender(string idacc) => ab.detailaccount(idacc);

        public List<BeneficiaryContact> loadbeneficiary(string idacc) => bc.querybeneficiary(idacc);

        // ============== Sequence Bước 2, 3 & Khối alt 1 (4.1 / 4.2 / 4.3.1–4.3.2) ==============

        /// <summary>
        /// [Sequence Bước 2] Tiếp nhận thông tin giao dịch từ Giao diện chuyển khoản để kiểm tra tập trung.
        /// [Sequence Bước 3] Yêu cầu CSDL truy vấn thông tin người nhận và số dư tài khoản nguồn.
        /// Trả về kết quả tương ứng 3 nhánh alt:
        /// - 4.1.1–4.1.2: Người nhận không hợp lệ
        /// - 4.2.1–4.2.2: Số dư không đủ
        /// - 4.3.1–4.3.2: Thông tin hợp lệ (kèm tên người nhận, phí giao dịch và số dư hiện tại)
        /// </summary>
        public TransferCheckResult checktransferinfo(string senderId, string receiver, string bank, string amountText, string description, string defaultDescription)
        {
            // Kiểm tra chức năng chuyển khoản có đang bị tạm khóa do sai OTP không
            if (islocked(senderId, out DateTime until))
            {
                return new TransferCheckResult
                {
                    Status = TransferCheckStatus.Locked,
                    LockedUntil = until,
                    Message = $"Chức năng chuyển khoản đang tạm khóa do nhập sai OTP {MaxOtpAttempts} lần liên tiếp.\nVui lòng thử lại sau {until:HH:mm:ss}."
                };
            }

            // Kiểm tra định dạng dữ liệu đầu vào
            int code = checkformattransfer(senderId, receiver, bank, amountText, description, out int amount);
            if (code != 0)
            {
                bool isReceiverIssue = code == 1 || code == 2 || code == 7;
                return new TransferCheckResult
                {
                    Status = isReceiverIssue ? TransferCheckStatus.InvalidReceiver : TransferCheckStatus.InvalidFormat,
                    Message = formatmessage(code),
                    FocusAmount = code == 3 || code == 4 || code == 5
                };
            }

            string trimmedReceiver = receiver.Trim();

            // [Sequence Bước 3] Yêu cầu truy vấn thông tin người nhận từ CSDL (hoặc danh bạ liên ngân hàng)
            string? receiverName = checkreceiver(trimmedReceiver, bank);

            // [Sequence 4.1.1 - 4.1.2] Nhánh alt [[ Người nhận không hợp lệ ]]
            if (receiverName == null)
            {
                return new TransferCheckResult
                {
                    Status = TransferCheckStatus.InvalidReceiver,
                    Message = "Tài khoản không tồn tại tại ngân hàng đã chọn. Vui lòng kiểm tra lại."
                };
            }

            // Tính phí giao dịch và [Sequence Bước 3] truy vấn số dư tài khoản nguồn từ CSDL
            int fee = calculatefee(bank, amount);
            int currentBalance = ab.querymoney(senderId);

            // [Sequence 4.2.1 - 4.2.2] Nhánh alt [[ Số dư không đủ ]]
            if (currentBalance < 0 || (long)currentBalance - amount - fee < MinRemain)
            {
                return new TransferCheckResult
                {
                    Status = TransferCheckStatus.InsufficientBalance,
                    CurrentBalance = currentBalance,
                    Fee = fee,
                    Amount = amount,
                    Message = $"Số dư không đủ. Sau giao dịch tài khoản phải còn tối thiểu {MinRemain:N0} VNĐ.\nVui lòng sửa lại số tiền.",
                    FocusAmount = true
                };
            }

            // [Sequence 4.3.1 - 4.3.2] Nhánh alt [[ Thông tin hợp lệ ]] -> Truyền tên người nhận cùng phí giao dịch về Giao diện
            string finalDesc = string.IsNullOrWhiteSpace(description) ? defaultDescription : description.Trim();
            return new TransferCheckResult
            {
                Status = TransferCheckStatus.Valid,
                ReceiverAccount = trimmedReceiver,
                BankName = bank,
                ReceiverName = receiverName,
                Amount = amount,
                Fee = fee,
                CurrentBalance = currentBalance,
                Description = finalDesc
            };
        }

        public (int MinLimit, int MaxLimit) GetEffectiveLimits()
        {
            try
            {
                var dt = DBConnectandManage.ExecuteQuery(
                    "SELECT TOP 1 minLimit, maxLimit FROM dbo.TransactionLimit WHERE minLimit > 0 AND maxLimit >= minLimit ORDER BY updatedDate DESC, limitId DESC");
                if (dt.Rows.Count > 0)
                {
                    int min = (int)Math.Min(int.MaxValue, Math.Round(DBConnectandManage.Dbl(dt.Rows[0], "minLimit")));
                    int max = (int)Math.Min(int.MaxValue, Math.Round(DBConnectandManage.Dbl(dt.Rows[0], "maxLimit")));
                    if (min > 0 && max >= min) return (min, max);
                }
            }
            catch
            {
            }
            return (MinAmount, MaxAmount);
        }

        public int checkformattransfer(string senderId, string receiver, string bank, string amountText, string description, out int amount)
        {
            amount = 0;
            receiver = (receiver ?? "").Trim();
            if (receiver.Length < 6 || receiver.Length > 20 || !receiver.All(char.IsDigit)) return 1;
            if (string.IsNullOrWhiteSpace(bank)) return 2;
            if (!TryParseMoney(amountText, out amount)) return 3;
            var (minLimit, maxLimit) = GetEffectiveLimits();
            if (amount < minLimit) return 4;
            if (amount > maxLimit) return 5;
            if ((description ?? "").Length > 150) return 6;
            if (bank == InternalBank && receiver == senderId) return 7;
            return 0;
        }

        public static string formatmessage(int code)
        {
            return code switch
            {
                1 => "Số tài khoản nhận phải gồm 6-20 chữ số.",
                2 => "Vui lòng chọn ngân hàng nhận.",
                3 => "Số tiền không hợp lệ.",
                4 => $"Số tiền chuyển tối thiểu là {MinAmount:N0} VNĐ.",
                5 => $"Số tiền chuyển tối đa mỗi giao dịch là {MaxAmount:N0} VNĐ.",
                6 => "Nội dung chuyển khoản tối đa 150 ký tự.",
                7 => "Không thể chuyển khoản cho chính tài khoản nguồn.",
                _ => ""
            };
        }

        public static bool TryParseMoney(string text, out int value) => MoneyHelper.TryParseMoney(text, out value);

        public static string MoneyToVietnameseWords(long number) => MoneyHelper.MoneyToVietnameseWords(number);

        /// <summary>[Sequence Bước 3] Truy vấn thông tin người nhận từ CSDL (nội bộ) hoặc danh bạ liên ngân hàng.</summary>
        public string? checkreceiver(string receiver, string bank)
        {
            receiver = (receiver ?? "").Trim();
            if (bank == InternalBank)
                return ab.detailaccount(receiver)?.fullname;
            return ExternalDirectory.TryGetValue(bank + "|" + receiver, out string? name) ? name : null;
        }

        public int calculatefee(string bank, int amount)
        {
            return bank == InternalBank ? 0 : InterbankFee;
        }

        /// <summary>[Sequence Bước 3] Kiểm tra số dư tài khoản nguồn trong CSDL có đủ cho số tiền + phí + số dư tối thiểu không.</summary>
        public bool checkbalance(string senderId, int amount, int fee)
        {
            int money = ab.querymoney(senderId);
            return money >= 0 && (long)money - amount - fee >= MinRemain;
        }

        // ============== Sequence Bước 4.3.5–4.3.6 & 4.3.9–4.3.10.2: Xác nhận & Xác thực OTP ==============

        public bool islocked(string senderId, out DateTime until)
        {
            if (lockedUntil.TryGetValue(senderId, out until))
            {
                if (until > DateTime.Now) return true;
                lockedUntil.Remove(senderId);
                wrongOtpCounts.Remove(senderId);
            }
            return false;
        }

        /// <summary>
        /// [Sequence Bước 4.3.5] Tiếp nhận yêu cầu xác nhận giao dịch từ Giao diện chuyển khoản.
        /// [Sequence Bước 4.3.6] Sinh mã OTP và trả yêu cầu xác thực OTP về Giao diện.
        /// Lưu ý: Không reset số lần nhập sai OTP của tài khoản để tránh lách khóa khi bấm Gửi lại/Nhập lại.
        /// </summary>
        public OtpRequestResult confirmtransfer(string senderId)
        {
            activeSenderId = senderId;
            if (islocked(senderId, out DateTime until))
            {
                return new OtpRequestResult
                {
                    Success = false,
                    IsLocked = true,
                    LockedUntil = until,
                    Message = $"Chức năng chuyển khoản đang tạm khóa do nhập sai OTP {MaxOtpAttempts} lần liên tiếp.\nVui lòng thử lại sau {until:HH:mm:ss}."
                };
            }

            string otp = generateOTP();
            return new OtpRequestResult
            {
                Success = true,
                OtpCode = otp,
                Message = "Yêu cầu xác thực mã OTP."
            };
        }

        /// <summary>Sinh mã OTP 6 chữ số có hiệu lực theo OtpLifetime (không reset bộ đếm sai OTP).</summary>
        public string generateOTP()
        {
            currentOtp = Random.Shared.Next(0, 1_000_000).ToString("D6");
            otpExpire = DateTime.Now.Add(OtpLifetime);
            return currentOtp;
        }

        /// <summary>
        /// [Sequence Bước 4.3.9] Kiểm tra mã OTP do khách hàng nhập.
        /// - [4.3.10.1.1] Nhánh [[ Sai OTP quá 3 lần ]] (đạt tối đa 3 lần sai): tạm khóa chức năng và trả thông báo khóa (Code = 2).
        /// - [4.3.10.2.1] Nhánh [[ Sai OTP dưới 3 lần ]]: trả thông báo sai OTP kèm số lần còn lại (Code = 1).
        /// - Nhánh [[ Mã OTP chính xác ]]: xóa OTP hiện tại, reset bộ đếm sai và trả Code = 0.
        /// </summary>
        public OtpVerifyResult verifyOTP(string senderId, string otp)
        {
            activeSenderId = senderId;

            if (islocked(senderId, out DateTime lockedTime))
            {
                return new OtpVerifyResult
                {
                    Code = 2,
                    LockedUntil = lockedTime,
                    RemainingAttempts = 0,
                    Message = $"Chức năng chuyển khoản đang tạm khóa do nhập sai OTP {MaxOtpAttempts} lần liên tiếp.\nVui lòng thử lại sau {lockedTime:HH:mm:ss}."
                };
            }

            if (currentOtp == null || DateTime.Now > otpExpire)
            {
                return new OtpVerifyResult
                {
                    Code = 3,
                    RemainingAttempts = GetRemainingOtpAttempts(senderId),
                    Message = "Mã OTP đã hết hạn. Vui lòng bấm \"Gửi lại\"."
                };
            }

            // [Sequence 4.3.10.3] Mã OTP chính xác
            if ((otp ?? "").Trim() == currentOtp)
            {
                currentOtp = null;
                wrongOtpCounts.Remove(senderId);
                return new OtpVerifyResult
                {
                    Code = 0,
                    RemainingAttempts = MaxOtpAttempts,
                    Message = "Xác thực OTP thành công."
                };
            }

            int wrongCount = GetWrongOtpCount(senderId) + 1;
            wrongOtpCounts[senderId] = wrongCount;

            // [Sequence 4.3.10.1.1] Sai đủ 3 lần (đạt tối đa 3 lần nhập) -> Truyền thông báo tạm khóa chức năng
            if (wrongCount >= MaxOtpAttempts)
            {
                currentOtp = null;
                wrongOtpCounts.Remove(senderId);
                DateTime until = DateTime.Now.Add(LockDuration);
                lockedUntil[senderId] = until;
                return new OtpVerifyResult
                {
                    Code = 2,
                    LockedUntil = until,
                    RemainingAttempts = 0,
                    Message = $"Bạn đã nhập sai OTP {MaxOtpAttempts} lần liên tiếp. Chức năng chuyển khoản bị tạm khóa {LockDuration.TotalMinutes:0} phút (đến {until:HH:mm:ss})."
                };
            }

            // [Sequence 4.3.10.2.1] Sai OTP dưới 3 lần -> Truyền thông báo sai OTP
            int remaining = MaxOtpAttempts - wrongCount;
            return new OtpVerifyResult
            {
                Code = 1,
                RemainingAttempts = remaining,
                Message = $"Mã OTP không đúng. Còn {remaining} lần nhập."
            };
        }

        // ============== Sequence Bước 4.3.10.3.1–4.3.10.3.3 & 4.3.10.3.5.1: Chuyển tiền & Gợi ý danh bạ ==============

        /// <summary>
        /// [Sequence 4.3.10.3.1] Yêu cầu CSDL cập nhật số dư (tài khoản nguồn, tài khoản nhận nếu nội bộ) và ghi nhận lịch sử giao dịch.
        /// [Sequence 4.3.10.3.2] Nhận kết quả cập nhật thành công từ CSDL (commit SQL Transaction).
        /// [Sequence 4.3.10.3.3] Truyền thông báo giao dịch thành công về Giao diện.
        /// [Sequence 4.3.10.3.5.1] Kiểm tra và truyền thông tin gợi ý lưu danh bạ thụ hưởng (opt) về Giao diện.
        /// </summary>
        public TransferExecuteResult executetransfer(string senderId, string receiver, string bank, string receivername, int amount, int fee, string description)
        {
            string trimmedReceiver = receiver.Trim();
            string idtrs = TransactionBank.NewId();
            DateTime now = DateTime.Now;
            string content = string.IsNullOrWhiteSpace(description) ? "Chuyen khoan" : description.Trim();

            // [Sequence 4.3.10.3.1 -> 4.3.10.3.2] Thực thi cập nhật số dư & ghi lịch sử giao dịch trong cùng 1 transaction CSDL
            DBConnectandManage.ExecuteInTransaction((conn, tran) =>
            {
                if (!ab.updatemoney(senderId, -(amount + fee), MinRemain, conn, tran))
                    throw new InvalidOperationException("Số dư không đủ để thực hiện giao dịch.");

                if (bank == InternalBank && !ab.updatemoney(trimmedReceiver, amount, 0, conn, tran))
                    throw new InvalidOperationException("Không tìm thấy tài khoản nhận.");

                new TransactionBank
                {
                    idtrs = idtrs, idacc = senderId, amount = amount, transactionType = "Chuyển khoản",
                    status = "Thành công", transactionTime = now,
                    description = Cut($"CK đến {trimmedReceiver} - {receivername} ({bank}): {content}", 255)
                }.addTransaction(conn, tran);

                if (fee > 0)
                {
                    new TransactionBank
                    {
                        idtrs = idtrs + "F", idacc = senderId, amount = fee, transactionType = "Phí giao dịch",
                        status = "Thành công", transactionTime = now,
                        description = "Phí chuyển khoản liên ngân hàng cho giao dịch " + idtrs
                    }.addTransaction(conn, tran);
                }

                if (bank == InternalBank)
                {
                    new TransactionBank
                    {
                        idtrs = idtrs + "R", idacc = trimmedReceiver, amount = amount, transactionType = "Nhận chuyển khoản",
                        status = "Thành công", transactionTime = now,
                        description = Cut($"Nhận từ {senderId}: {content}", 255)
                    }.addTransaction(conn, tran);
                }

                new TransactionLog
                {
                    idtrs = idtrs, action = "Chuyển khoản", timestamp = now, result = "Thành công",
                    details = $"{senderId} chuyển {amount:N0} VNĐ (phí {fee:N0}) đến {trimmedReceiver} - {receivername} - {bank}"
                }.writeLog(conn, tran);
            });

            // [Sequence 4.3.10.3.5.1] Kiểm tra người nhận đã có trong danh bạ chưa để truyền thông tin gợi ý lưu danh bạ
            bool suggestSave = false;
            try
            {
                suggestSave = !bc.checkexists(senderId, trimmedReceiver, bank);
            }
            catch
            {
                suggestSave = false;
            }

            // [Sequence 4.3.10.3.3 & 4.3.10.3.5.1] Truyền kết quả giao dịch thành công kèm thông tin gợi ý lưu danh bạ về Giao diện
            return new TransferExecuteResult
            {
                TransactionId = idtrs,
                TransactionTime = now,
                Message = $"Chuyển khoản thành công! Mã giao dịch: {idtrs}",
                SuggestSaveBeneficiary = suggestSave,
                BeneficiarySuggestionMessage = suggestSave
                    ? $"Người nhận {receivername} ({trimmedReceiver} - {bank}) chưa có trong danh bạ thụ hưởng. Bạn có muốn lưu lại để chuyển nhanh lần sau không?"
                    : ""
            };
        }

        // ============== Sequence Bước 4.3.10.3.5.4–4.3.10.3.5.7: Lưu danh bạ thụ hưởng & lịch sử ==============

        public bool checkbeneficiaryexists(string senderId, string receiver, string bank)
        {
            return bc.checkexists(senderId, receiver.Trim(), bank);
        }

        public bool savebeneficiary(string senderId, string receiver, string receivername, string bank)
        {
            return savebeneficiary(senderId, receiver, receivername, bank, out _);
        }

        /// <summary>
        /// [Sequence 4.3.10.3.5.4] Tiếp nhận yêu cầu lưu danh bạ thụ hưởng từ Giao diện.
        /// [Sequence 4.3.10.3.5.5] Cập nhật danh bạ thụ hưởng vào CSDL (bảng BeneficiaryContact).
        /// [Sequence 4.3.10.3.5.6 - 4.3.10.3.5.7] Nhận kết quả từ CSDL và truyền thông báo lưu thành công về Giao diện.
        /// </summary>
        public bool savebeneficiary(string senderId, string receiver, string receivername, string bank, out string message)
        {
            string trimmedReceiver = receiver.Trim();
            if (bc.checkexists(senderId, trimmedReceiver, bank))
            {
                message = "Người thụ hưởng này đã tồn tại trong danh bạ.";
                return false;
            }

            bool ok = new BeneficiaryContact
            {
                idacc = senderId, receiveraccount = trimmedReceiver, receivername = receivername, bankname = bank
            }.addbeneficiary();

            message = ok
                ? $"Đã lưu {receivername} ({trimmedReceiver} - {bank}) vào danh bạ thụ hưởng thành công."
                : "Không thể lưu người thụ hưởng vào danh bạ.";
            return ok;
        }

        public string? exportreceipt(string idtrs) => tb.getDetail(idtrs)?.exportReceipt("txt");

        public List<TransactionBank> loadtransferhistory(string senderId) => tb.queryTransactions(senderId);

        public bool deletebeneficiary(int idbnf) => bc.deletebeneficiary(idbnf);

        private static string Cut(string s, int max) => s.Length <= max ? s : s.Substring(0, max);
    }
}
