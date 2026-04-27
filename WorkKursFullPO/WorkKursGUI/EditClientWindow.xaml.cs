using Newtonsoft.Json;
using System;
using System.Net.Http;
using System.Text;
using System.Windows;
using WorkKursGUI.Models;

namespace WorkKursGUI
{
    public partial class EditClientWindow : Window
    {
        private static HttpClient _httpClient => MainWindow.GetHttpClient();
        private Clients _currentClient;

        public EditClientWindow(Clients client)
        {
            InitializeComponent();
            _currentClient = client;
            LoadClientData();
        }

        private void LoadClientData()
        {
            txtClientId.Text = $"Редактирование клиента ID: {_currentClient.clientId}";
            txtFIO.Text = _currentClient.clientFIO;
            txtPhone.Text = _currentClient.phone;
            txtEmail.Text = _currentClient.email;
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

                // Обновляем данные
                _currentClient.clientFIO = txtFIO.Text;
                _currentClient.phone = txtPhone.Text;
                _currentClient.email = txtEmail.Text;

                var json = JsonConvert.SerializeObject(_currentClient);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await _httpClient.PutAsync($"clients/{_currentClient.clientId}", content);

                if (response.IsSuccessStatusCode)
                {
                    MessageBox.Show("✅ Данные клиента обновлены!", "Успех",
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