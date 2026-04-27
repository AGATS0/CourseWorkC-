using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using WorkKurs.Contexts;
using WorkKurs.Models;

namespace WorkKurs
{
    /// <summary>
    /// Логика взаимодействия для UpdateClient.xaml
    /// </summary>
    public partial class UpdateClient : Window
    {
        private Clients _currentClient;

        public UpdateClient(int clientId)
        {
            InitializeComponent();
            LoadClientData(clientId);
        }

        private void LoadClientData(int clientId)
        {
            DatabaseContexts context = null;

            try
            {
                context = new DatabaseContexts();

                _currentClient = context.clients.FirstOrDefault(c => c.clientId == clientId);

                if (_currentClient != null)
                {
                    boxForIdClient.Text = _currentClient.clientId.ToString();
                    boxForFio.Text = _currentClient.clientFIO;
                    boxForPhone.Text = _currentClient.phone;
                    boxForEmail.Text = _currentClient.email;
                }
                else
                {
                    MessageBox.Show("Клиент не найден!");
                    this.Close();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных: {ex.Message}");
                this.Close();
            }
            finally
            {
                context?.Dispose();
            }
        }

        private void Button_Update_Client_Click(object sender, RoutedEventArgs e)
        {
            DatabaseContexts context = null;

            try
            {
                // Проверка на пустые поля
                if (string.IsNullOrWhiteSpace(boxForFio.Text))
                {
                    MessageBox.Show("Введите ФИО клиента!");
                    return;
                }

                if (string.IsNullOrWhiteSpace(boxForPhone.Text))
                {
                    MessageBox.Show("Введите номер телефона клиента!");
                    return;
                }

                if (string.IsNullOrWhiteSpace(boxForEmail.Text))
                {
                    MessageBox.Show("Введите электронную почту клиента!");
                    return;
                }

                context = new DatabaseContexts();

                // Проверяем, не занят ли новый email другим клиентом
                var existingByEmail = context.clients
                    .FirstOrDefault(c => c.email == boxForEmail.Text && c.clientId != _currentClient.clientId);

                if (existingByEmail != null)
                {
                    MessageBox.Show("Клиент с такой электронной почтой уже существует!");
                    return;
                }

                // Проверяем, не занят ли новый телефон другим клиентом
                var existingByPhone = context.clients
                    .FirstOrDefault(c => c.phone == boxForPhone.Text && c.clientId != _currentClient.clientId);

                if (existingByPhone != null)
                {
                    MessageBox.Show("Клиент с таким номером телефона уже существует!");
                    return;
                }

                // Обновляем данные клиента
                _currentClient.clientFIO = boxForFio.Text;
                _currentClient.phone = boxForPhone.Text;
                _currentClient.email = boxForEmail.Text;

                context.clients.Update(_currentClient);
                context.SaveChanges();

                MessageBox.Show("Данные клиента успешно изменены!");
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}");
            }
            finally
            {
                context?.Dispose();
            }
        }

        private void boxForPhone_TextChanged(object sender, TextChangedEventArgs e)
        {
            string checkedNumber = "";

            for (int i = 0; i < boxForPhone.Text.Length; i++)
            {
                if (Int32.TryParse(boxForPhone.Text[i].ToString(), out int num))
                    checkedNumber += boxForPhone.Text[i];
            }

            
            int caretIndex = boxForPhone.CaretIndex;
            boxForPhone.Text = checkedNumber;

            if (string.IsNullOrEmpty(boxForPhone.Text))
                boxForPhone.Text = "";

            boxForPhone.CaretIndex = Math.Min(caretIndex, boxForPhone.Text.Length);
        }
    }
}