using System.Windows;

namespace BankingClientApp.GUIs
{
    public partial class CreditCardRegistrationGUI : Window
    {
        public CreditCardRegistrationGUI() : this("1000000000001", "Khách hàng xem trước")
        {
        }

        public CreditCardRegistrationGUI(string accountId, string customerName)
        {
            InitializeComponent();
            AccountText.Text = $"STK: {accountId}";
            LinkedAccountText.Text = accountId;
            CustomerNameText.Text = customerName;
        }

        private void Close_Click(object sender, RoutedEventArgs e) => Close();
    }
}
