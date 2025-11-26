using ProductSale1.Data;
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace ProductSale1.Pages
{
    public partial class LoginPage : Page
    {
        public LoginPage()
        {
            InitializeComponent();
        }

        private void BtnReg_Click(object sender, RoutedEventArgs e)
        {
            FrameApp.frmObj.Navigate(new PageRegistration());
        }

        private void BtnLogin_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Проверяем заполнение полей
                if (string.IsNullOrEmpty(TxbLogin.Text) || string.IsNullOrEmpty(PsbPassword.Password))
                {
                    MessageBox.Show("Заполните все поля!", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // Получаем пользователя из базы данных
                var userObj = OdbConnectHelper.entObj.Users.FirstOrDefault(
                    x => x.Login == TxbLogin.Text && x.Password == PsbPassword.Password);

                if (userObj == null)
                {
                    MessageBox.Show("Такой пользователь не найден.", "Уведомление",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                // Переход в зависимости от роли
                switch (userObj.RoleId)
                {
                    case 2:
                        FrameApp.frmObj.Navigate(new PageAdmin());
                        break;
                    case 1:
                        FrameApp.frmObj.Navigate(new PageUser());
                        break;
                    default:
                        MessageBox.Show("Роль пользователя не определена.", "Ошибка",
                            MessageBoxButton.OK, MessageBoxImage.Error);
                        break;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Критический сбой в работе приложения: {ex.Message}",
                    "Уведомление", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }
    }
}