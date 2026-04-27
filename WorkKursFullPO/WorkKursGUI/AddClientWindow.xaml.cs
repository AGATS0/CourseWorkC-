using Newtonsoft.Json;
using System;
using System.Net.Http;
using System.Text;
using System.Windows;
using WorkKursGUI.Models;

namespace WorkKursGUI
{
    public partial class AddClientWindow : Window
    {
        private static HttpClient _httpClient => MainWindow.GetHttpClient();

        public AddClientWindow()
        {
            InitializeComponent();
           
        }

        private async void btnSave_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Валидация
                if (string.IsNullOrWhiteSpace(txtFIO.Text))
                {
                    MessageBox.Show("Введите ФИО клиента!", "Внимание",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                if (string.IsNullOrWhiteSpace(txtPhone.Text))
                {
                    MessageBox.Show("Введите номер телефона!", "Внимание",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var client = new Clients
                {
                    clientFIO = txtFIO.Text,
                    phone = txtPhone.Text,
                    email = txtEmail.Text
                };

                var json = JsonConvert.SerializeObject(client);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await _httpClient.PostAsync("clients", content);

                if (response.IsSuccessStatusCode)
                {
                    MessageBox.Show("✅ Клиент успешно добавлен!", "Успех",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                    DialogResult = true;
                    Close();
                }
                else
                {
                    var error = await response.Content.ReadAsStringAsync();
                    MessageBox.Show($"❌ Ошибка: {error}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}