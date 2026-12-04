using System;
using System.Collections.Generic;
using System.Data;
using BankingManagesandServicesApp.DBManages;
using static BankingManagesandServicesApp.DBManages.DBConnectandManage;

namespace BankingClientApp.Controls
{
    public class ClientLoginResult
    {
        public bool Success { get; set; }
        public string Message { get; set; } = "";
        public AccountBank? Customer { get; set; }
    }

    public class CashServiceResult
    {
        public bool Success { get; set; }
        public string Message { get; set; } = "";
        public string TransactionId { get; set; } = "";
        public int Amount { get; set; }
        public int NewBalance { get; set; }
        public DateTime TransactionTime { get; set; }
    }

    public class CardRegisterResult
    {
        public bool Success { get; set; }
        public string Message { get; set; } = "";
        public CreditCard? Card { get; set; }
        public string TransactionId { get; set; } = "";
    }

    /// <summary>
    /// Lớp Xử lý dịch vụ dành cho Khách hàng (tương ứng các Sequence Diagram):
    /// - 1.3.6 Đăng nhập
    /// - 1.3.2 Rút tiền
    /// - 1.3.9 Nạp tiền
    /// - 1.3.12 Đăng ký thẻ tín dụng
    /// </summary>
    public class ClientServiceControl
    {
        private readonly AccountBank ab = new AccountBank();
        private readonly TransactionBank tb = new TransactionBank();
        private readonly CreditCard cc = new CreditCard();

        public const int MinRemain = 50_000;
        public const int DefaultMinAmount = 50_000;
        public const int DefaultMaxAmount = 500_000_000;
        public const int WithdrawUnit = 50_000;

        public static readonly Dictionary<string, (int DefaultLimit, int MaxLimit, int MinIncome)> CardTiers = new()
        {
            { "Chuẩn",    (20_000_000,   50_000_000,  7_000_000) },
            { "Vàng",     (80_000_000,  200_000_000, 15_000_000) },
            { "Bạch kim", (200_000_000, 500_000_000, 30_000_000) }
        };

        public static readonly string[] CardColors = { "Xanh dương", "Vàng ánh kim", "Đen", "Bạc", "Đỏ ruby" };
        public static readonly string[] CardStyles = { "Tiêu chuẩn", "Trẻ trung", "Tối giản", "Cao cấp" };

        // ============== Sequence 1.3.6 Đăng nhập ==============

        /// <summary>
        /// [Sequence 1.3.6 - Bước 3, 4.1.1, 4.2.1] Kiểm tra thông tin đăng nhập khách hàng với bảng AccountBank trong CSDL.
        /// Hỗ trợ đăng nhập bằng Số tài khoản (13 chữ số) hoặc Số điện thoại đã đăng ký (đồng bộ Mục 1.6.12).
        /// </summary>
        public ClientLoginResult login(string idacc, string password)
        {
            string id = (idacc ?? "").Trim();
            string pw = password ?? "";

            // [Sequence 4.1.1] Không nhập hoặc bỏ trống tài khoản, mật khẩu
            if (string.IsNullOrEmpty(id) || string.IsNullOrEmpty(pw))
            {
                return new ClientLoginResult
                {
                    Success = false,
                    Message = "Hãy nhập tên đăng nhập và mật khẩu."
                };
            }

            // [Sequence 4.2.1] Kiểm tra thông tin đăng nhập với CSDL (theo STK hoặc SĐT)
            AccountBank? acc = ab.detailaccount(id);
            if (acc == null)
            {
                DataTable dt = ExecuteQuery("SELECT TOP 1 ID FROM dbo.AccountBank WHERE phone = @p ORDER BY providedate ASC", P("@p", id));
                if (dt.Rows.Count > 0)
                    acc = ab.detailaccount(Str(dt.Rows[0], "ID"));
            }

            if (acc != null && acc.passwordacc == pw)
            {
                // [Sequence 4.2.1.1.1 -> 4.2.1.1.2] Thông tin đăng nhập hợp lệ
                return new ClientLoginResult
                {
                    Success = true,
                    Message = "Đăng nhập thành công.",
                    Customer = acc
                };
            }

            // [Sequence 4.2.1.2.1 -> 4.2.1.2.2] Sai tài khoản hoặc mật khẩu
            return new ClientLoginResult
            {
                Success = false,
                Message = "Tên đăng nhập hoặc mật khẩu không đúng."
            };
        }

        /// <summary>
        /// Đăng ký tài khoản khách hàng mới (đồng bộ giao diện Đăng ký Mục 1.6.12) và lưu vào bảng dbo.AccountBank.
        /// </summary>
        public ClientLoginResult registerCustomer(string fullName, string cccd, string phone, string email, string password, bool agreedTerms)
        {
            string name = (fullName ?? "").Trim();
            string idCard = (cccd ?? "").Trim();
            string phoneNum = (phone ?? "").Trim();
            string mail = (email ?? "").Trim();
            string pw = password ?? "";

            if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(idCard) ||
                string.IsNullOrEmpty(phoneNum) || string.IsNullOrEmpty(mail) || string.IsNullOrEmpty(pw))
            {
                return new ClientLoginResult { Success = false, Message = "Hãy nhập đầy đủ thông tin." };
            }

            if (idCard.Length != 12 || !System.Linq.Enumerable.All(idCard, char.IsDigit) ||
                phoneNum.Length != 10 || !phoneNum.StartsWith("0") || !System.Linq.Enumerable.All(phoneNum, char.IsDigit) ||
                !mail.Contains("@") || !mail.Contains(".") || pw.Length < 8)
            {
                return new ClientLoginResult { Success = false, Message = "Dữ liệu không hợp lệ. (CCCD 12 số, SĐT 10 số bắt đầu bằng 0, Email hợp lệ, Mật khẩu từ 8 ký tự)." };
            }

            if (!agreedTerms)
            {
                return new ClientLoginResult { Success = false, Message = "Hãy đồng ý với điều khoản sử dụng." };
            }

            object? existingAcc = ExecuteScalar(
                "SELECT TOP 1 ID FROM dbo.AccountBank WHERE CCCD = @cccd OR phone = @phone OR (@email <> '' AND email = @email)",
                P("@cccd", idCard), P("@phone", phoneNum), P("@email", mail));
            if (existingAcc != null)
            {
                return new ClientLoginResult { Success = false, Message = "Thông tin đã được đăng ký." };
            }

            // Tạo số tài khoản 13 chữ số duy nhất
            string newId = idCard + "1";
            if (ab.detailaccount(newId) != null)
                newId = "10" + DateTime.Now.ToString("yyMMddHHmmss").Substring(0, 11);

            var acc = new AccountBank
            {
                idacc = newId,
                passwordacc = pw,
                fullname = name,
                gender = "Khác",
                birthday = new DateTime(2000, 1, 1),
                CCCD = idCard,
                phone = phoneNum,
                address = "Đăng ký trực tuyến",
                email = mail,
                typeacc = "Tài khoản thanh toán",
                provideaccdate = DateTime.Now,
                money = 0
            };

            ab.addaccount(acc);
            return new ClientLoginResult
            {
                Success = true,
                Message = $"Đăng ký tài khoản thành công.\nSố tài khoản của bạn là: {newId}\nBạn có thể đăng nhập bằng SĐT ({phoneNum}) hoặc STK ({newId}).",
                Customer = acc
            };
        }

        public AccountBank? loadaccount(string idacc) => ab.detailaccount(idacc);

        /// <summary>Đọc hạn mức giao dịch hiện hành từ bảng TransactionLimit (nếu đã cấu hình).</summary>
        public (int MinLimit, int MaxLimit) GetTransactionLimits()
        {
            try
            {
                DataTable t = ExecuteQuery(
                    "SELECT TOP 1 minLimit, maxLimit FROM dbo.TransactionLimit WHERE minLimit > 0 AND maxLimit >= minLimit ORDER BY updatedDate DESC, limitId DESC");
                if (t.Rows.Count > 0)
                {
                    int min = (int)Math.Min(int.MaxValue, Math.Round(Dbl(t.Rows[0], "minLimit")));
                    int max = (int)Math.Min(int.MaxValue, Math.Round(Dbl(t.Rows[0], "maxLimit")));
                    if (min > 0 && max >= min) return (min, max);
                }
            }
            catch
            {
            }
            return (DefaultMinAmount, DefaultMaxAmount);
        }

        // ============== Sequence 1.3.2 Rút tiền ==============

        /// <summary>
        /// [Sequence 1.3.2 - Bước 3, 4.1.1–4.1.3, 4.2.1] Kiểm tra số tiền rút, cập nhật số dư bảng AccountBank
        /// và thêm dữ liệu giao dịch mới vào TransactionBank + TransactionLog.
        /// </summary>
        public CashServiceResult withdraw(string idacc, string amountText)
        {
            var (minLimit, maxLimit) = GetTransactionLimits();
            int effectiveMin = Math.Max(WithdrawUnit, minLimit);

            // [Sequence Bước 3] Kiểm tra số tiền đã nhập
            if (!MoneyHelper.TryParseMoney(amountText, out int amount) || amount <= 0)
                return Fail("Số tiền nhập không hợp lệ. Vui lòng nhập số tiền lớn hơn 0.");

            if (amount % WithdrawUnit != 0)
                return Fail($"Số tiền nhập không hợp lệ. Số tiền rút phải là bội số của {WithdrawUnit:N0} VNĐ.");

            if (amount < effectiveMin || amount > maxLimit)
                return Fail($"Số tiền nhập không hợp lệ. Hạn mức rút tiền từ {effectiveMin:N0} đến {maxLimit:N0} VNĐ.");

            int currentMoney = ab.querymoney(idacc);
            if (currentMoney < 0)
                return Fail("Không tìm thấy tài khoản ngân hàng.");

            if ((long)currentMoney - amount < MinRemain)
                return Fail($"Số tiền nhập không hợp lệ. Số dư khả dụng không đủ (phải duy trì tối thiểu {MinRemain:N0} VNĐ sau khi rút).");

            // [Sequence 4.1.1 -> 4.1.2] Số tiền nhập đúng quy định -> Cập nhật số dư & thêm giao dịch mới trong transaction
            string idtrs = TransactionBank.NewId();
            DateTime now = DateTime.Now;
            ExecuteInTransaction((conn, tran) =>
            {
                if (!ab.updatemoney(idacc, -amount, MinRemain, conn, tran))
                    throw new InvalidOperationException("Số dư không đủ để thực hiện rút tiền.");

                new TransactionBank
                {
                    idtrs = idtrs,
                    idacc = idacc,
                    amount = amount,
                    transactionType = "Rút tiền",
                    status = "Thành công",
                    transactionTime = now,
                    description = $"Rút tiền mặt {amount:N0} VNĐ từ tài khoản {idacc}"
                }.addTransaction(conn, tran);

                new TransactionLog
                {
                    idtrs = idtrs,
                    action = "Rút tiền",
                    timestamp = now,
                    result = "Thành công",
                    details = $"Khách hàng {idacc} rút {amount:N0} VNĐ"
                }.writeLog(conn, tran);
            });

            int newBalance = ab.querymoney(idacc);

            // [Sequence 4.1.3] Truyền thông báo số tiền nhập hợp lệ về Giao diện
            return new CashServiceResult
            {
                Success = true,
                Message = "Số tiền nhập hợp lệ",
                TransactionId = idtrs,
                Amount = amount,
                NewBalance = newBalance,
                TransactionTime = now
            };
        }

        /// <summary>
        /// [Sequence 1.3.2 - Bước 4.1.6 -> 4.1.9] Lấy dữ liệu giao dịch từ CSDL để xuất hóa đơn rút tiền.
        /// </summary>
        public (TransactionBank? Transaction, string? ReceiptPath) exportwithdrawreceipt(string idtrs)
        {
            TransactionBank? trs = tb.getDetail(idtrs);
            if (trs == null) return (null, null);
            string path = trs.exportReceipt("txt");
            return (trs, path);
        }

        // ============== Sequence 1.3.9 Nạp tiền ==============

        /// <summary>
        /// [Sequence 1.3.9 - Bước 3, 4.1.1–4.1.5, 4.2.1] Kiểm tra số tiền nạp, cập nhật số dư AccountBank
        /// và thêm dữ liệu giao dịch mới vào TransactionBank + TransactionLog.
        /// </summary>
        public CashServiceResult deposit(string idacc, string amountText, string note)
        {
            var (minLimit, maxLimit) = GetTransactionLimits();
            int effectiveMin = Math.Min(minLimit, 10_000);
            if (effectiveMin <= 0) effectiveMin = 10_000;

            // [Sequence Bước 3] Kiểm tra số tiền đã nhập
            if (!MoneyHelper.TryParseMoney(amountText, out int amount) || amount <= 0)
                return Fail("Số tiền nhập không hợp lệ. Vui lòng nhập số tiền lớn hơn 0.");

            if (amount < effectiveMin || amount > maxLimit)
                return Fail($"Số tiền nhập không hợp lệ. Hạn mức nạp từ {effectiveMin:N0} đến {maxLimit:N0} VNĐ.");

            int currentMoney = ab.querymoney(idacc);
            if (currentMoney < 0)
                return Fail("Không tìm thấy tài khoản ngân hàng.");

            if ((long)currentMoney + amount > int.MaxValue)
                return Fail("Số tiền nhập không hợp lệ. Tổng số dư sau khi nạp vượt quá giới hạn hệ thống.");

            string idtrs = TransactionBank.NewId();
            DateTime now = DateTime.Now;
            string desc = string.IsNullOrWhiteSpace(note)
                ? $"Nạp tiền vào tài khoản {idacc}"
                : $"Nạp tiền: {note.Trim()}";
            if (desc.Length > 255) desc = desc.Substring(0, 255);

            // [Sequence 4.1.1 -> 4.1.4] Cập nhật số dư & lưu giao dịch mới trong cùng 1 transaction
            ExecuteInTransaction((conn, tran) =>
            {
                if (!ab.updatemoney(idacc, amount, 0, conn, tran))
                    throw new InvalidOperationException("Không cập nhật được số dư tài khoản.");

                new TransactionBank
                {
                    idtrs = idtrs,
                    idacc = idacc,
                    amount = amount,
                    transactionType = "Nạp tiền",
                    status = "Thành công",
                    transactionTime = now,
                    description = desc
                }.addTransaction(conn, tran);

                new TransactionLog
                {
                    idtrs = idtrs,
                    action = "Nạp tiền",
                    timestamp = now,
                    result = "Thành công",
                    details = $"Khách hàng {idacc} nạp {amount:N0} VNĐ"
                }.writeLog(conn, tran);
            });

            int newBalance = ab.querymoney(idacc);

            // [Sequence 4.1.5] Truyền thông báo nạp tiền thành công
            return new CashServiceResult
            {
                Success = true,
                Message = "Nạp tiền thành công!",
                TransactionId = idtrs,
                Amount = amount,
                NewBalance = newBalance,
                TransactionTime = now
            };
        }

        // ============== Sequence 1.3.12 Đăng ký thẻ tín dụng ==============

        public List<CreditCard> loadcustomercards(string idacc) => cc.querycardlist(idacc);

        /// <summary>
        /// [Sequence 1.3.12 - Bước 4, 4.1.1, 4.2.1] Kiểm tra thông tin đăng ký thẻ tín dụng.
        /// </summary>
        public (bool Valid, string Message, int RequestedLimit, int MaxLimit) validatecardregistration(
            string idacc, string cardType, string incomeText, string requestedLimitText)
        {
            if (ab.detailaccount(idacc) == null)
                return (false, "Không tìm thấy tài khoản ngân hàng của khách hàng.", 0, 0);

            if (string.IsNullOrWhiteSpace(cardType) || !CardTiers.TryGetValue(cardType, out var tier))
                return (false, "Vui lòng chọn hạng thẻ tín dụng hợp lệ (Chuẩn / Vàng / Bạch kim).", 0, 0);

            if (!MoneyHelper.TryParseMoney(incomeText, out int income) || income <= 0)
                return (false, "Thu nhập hàng tháng không hợp lệ. Vui lòng nhập số tiền lớn hơn 0.", 0, 0);

            if (income < tier.MinIncome)
                return (false, $"Thu nhập chưa đạt điều kiện mở thẻ hạng \"{cardType}\" (yêu cầu tối thiểu {tier.MinIncome:N0} VNĐ/tháng).", 0, 0);

            int reqLimit;
            if (string.IsNullOrWhiteSpace(requestedLimitText))
            {
                reqLimit = tier.DefaultLimit;
            }
            else if (!MoneyHelper.TryParseMoney(requestedLimitText, out reqLimit) || reqLimit < 5_000_000 || reqLimit > tier.MaxLimit)
            {
                return (false, $"Hạn mức đề nghị cho thẻ hạng \"{cardType}\" phải từ 5.000.000 đến {tier.MaxLimit:N0} VNĐ.", 0, 0);
            }

            return (true, "Thông tin đăng ký hợp lệ. Vui lòng chọn màu sắc và kiểu dáng thẻ.", reqLimit, tier.MaxLimit);
        }

        /// <summary>
        /// [Sequence 1.3.12 - Bước 4.1.4 -> 4.1.9] Cập nhật thông tin đăng ký thẻ vào bảng Creditcard
        /// và lưu thông tin đăng ký vào TransactionBank + TransactionLog.
        /// </summary>
        public CardRegisterResult registercreditcard(
            string idacc, string cardType, string cardColor, string cardStyle, int requestedLimit, int maxLimit)
        {
            if (string.IsNullOrWhiteSpace(cardColor) || string.IsNullOrWhiteSpace(cardStyle))
                return new CardRegisterResult { Success = false, Message = "Vui lòng chọn đầy đủ màu sắc và kiểu dáng thẻ." };

            string idcard = "CC" + DateTime.Now.ToString("yyMMddHHmmss");
            string idtrs = TransactionBank.NewId();
            DateTime now = DateTime.Now;

            var newCard = new CreditCard
            {
                idcard = idcard,
                idacc = idacc,
                cardtype = cardType,
                cardcolor = cardColor,
                cardstyle = cardStyle,
                currentlimit = requestedLimit,
                maxlimit = maxLimit,
                status = CreditCard.StatusActive
            };

            ExecuteInTransaction((conn, tran) =>
            {
                // [Sequence 4.1.5 -> 4.1.6] Cập nhật thông tin đăng ký thẻ vào bảng Creditcard
                const string cardSql = @"INSERT INTO dbo.Creditcard(idcard,ID,cardtype,cardcolor,cardstyle,currentlimit,maxlimit,status)
                                         VALUES(@id,@acc,@type,@color,@style,@cur,@max,@st)";
                using (var cmd = CreateCommand(conn, tran, cardSql,
                    P("@id", newCard.idcard), P("@acc", newCard.idacc), P("@type", newCard.cardtype),
                    P("@color", newCard.cardcolor), P("@style", newCard.cardstyle),
                    P("@cur", newCard.currentlimit), P("@max", newCard.maxlimit), P("@st", newCard.status)))
                {
                    cmd.ExecuteNonQuery();
                }

                // [Sequence 4.1.7 -> 4.1.8] Lưu thông tin đăng ký vào bảng TransactionBank & TransactionLog
                new TransactionBank
                {
                    idtrs = idtrs,
                    idacc = idacc,
                    amount = 0,
                    transactionType = "Đăng ký thẻ tín dụng",
                    status = "Thành công",
                    transactionTime = now,
                    description = $"Đăng ký thẻ tín dụng {idcard} - Hạng {cardType} ({cardColor}, {cardStyle}), hạn mức {requestedLimit:N0} VNĐ"
                }.addTransaction(conn, tran);

                new TransactionLog
                {
                    idtrs = idtrs,
                    action = "Đăng ký thẻ tín dụng",
                    timestamp = now,
                    result = "Thành công",
                    details = $"Cấp thẻ {idcard} ({cardType} / {cardColor} / {cardStyle}) cho tài khoản {idacc}"
                }.writeLog(conn, tran);
            });

            return new CardRegisterResult
            {
                Success = true,
                Message = $"Đăng ký thẻ tín dụng thành công!\nMã thẻ: {idcard}\nHạng thẻ: {cardType} • Màu: {cardColor} • Kiểu dáng: {cardStyle}\nHạn mức: {requestedLimit:N0} VNĐ",
                Card = newCard,
                TransactionId = idtrs
            };
        }

        private static CashServiceResult Fail(string msg) => new CashServiceResult { Success = false, Message = msg };
    }
}
