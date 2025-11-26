using ProductSale1.Data;
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace ProductSale1.Pages
{
    public partial class PageRegistration : Page
    {
        public PageRegistration()
        {
            InitializeComponent();
        }

        private void BtnBack_Click(object sender, RoutedEventArgs e)
        {
            FrameApp.frmObj.GoBack();
        }

        private void PsbPassword_PasswordChanged(object sender, RoutedEventArgs e)
        {
            // Активируем кнопку создания, если пароль не пустой
            BtnCreate.IsEnabled = !string.IsNullOrEmpty(PsbPassword.Password) &&
                                 !string.IsNullOrEmpty(TxbLogin.Text);
        }
        private void TxbLogin_TextChanged(object sender, TextChangedEventArgs e)
        {
            // Активируем кнопку создания, если логин и пароль не пустые
            BtnCreate.IsEnabled = !string.IsNullOrEmpty(TxbLogin.Text) &&
                                 !string.IsNullOrEmpty(PsbPassword.Password);
        }
        private void BtnCreate_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Проверяем, не существует ли уже пользователь с таким логином
                var existingUser = OdbConnectHelper.entObj.Users
                    .FirstOrDefault(x => x.Login == TxbLogin.Text);

                if (existingUser != null)
                {
                    MessageBox.Show("Пользователь с таким логином уже существует!",
                        "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // Создаем нового пользователя (по умолчанию роль 2 - обычный пользователь)
                Users newUser = new Users()
                {
                    Login = TxbLogin.Text,
                    Password = PsbPassword.Password,
                    RoleId = 2 // Роль обычного пользователя
                };

                // Добавляем пользователя в базу данных
                OdbConnectHelper.entObj.Users.Add(newUser);
                OdbConnectHelper.entObj.SaveChanges();

                MessageBox.Show("Пользователь успешно создан!", "Успех",
                    MessageBoxButton.OK, MessageBoxImage.Information);

                // Возвращаемся на страницу логина
                FrameApp.frmObj.Navigate(new LoginPage());
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при создании пользователя: {ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}