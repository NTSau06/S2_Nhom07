using System.Windows;

namespace BankingClientApp.GUIs
{
    public partial class DepositGUI : Window
    {
        public DepositGUI() : this("1000000000001", "Khách hàng xem trước", 5000000)
        {
        }

        public DepositGUI(string accountId, string customerName, int balance)
        {
            InitializeComponent();
            AccountText.Text = $"Số tài khoản: {accountId}";
            CustomerNameText.Text = customerName;
            BalanceText.Text = $"{balance:N0} VNĐ";
        }

        private void Close_Click(object sender, RoutedEventArgs e) => Close();
    }
}
