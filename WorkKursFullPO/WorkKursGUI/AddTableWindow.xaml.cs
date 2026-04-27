using Newtonsoft.Json;
using System;
using System.Net.Http;
using System.Text;
using System.Windows;
using WorkKursGUI.Models;

namespace WorkKursGUI
{
    public partial class AddTableWindow : Window
    {
        private static HttpClient _httpClient => MainWindow.GetHttpClient();

        public AddTableWindow()
        {
            InitializeComponent();
        }

        private async void btnSave_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                // Валидация
                if (string.IsNullOrWhiteSpace(txtNumber.Text))
                {
                    MessageBox.Show("Введите номер столика!", "Внимание",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                // Проверка на цифры
                foreach (char c in txtNumber.Text)
                {
                    if (!char.IsDigit(c))
                    {
                        MessageBox.Show("Номер столика должен содержать только цифры!", "Внимание",
                            MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }
                }

                if (!int.TryParse(txtNumber.Text, out int tableNumber) || tableNumber <= 0)
                {
                    MessageBox.Show("Номер столика должен быть положительным числом!", "Внимание",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var table = new Tables
                {
                    numberTable = tableNumber
                };

                var json = JsonConvert.SerializeObject(table);
                Console.WriteLine($"POST Tables: {json}");
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await _httpClient.PostAsync("tables", content);
                Console.WriteLine($" респонз : {response}");
                if (response.IsSuccessStatusCode)
                {
                    MessageBox.Show("✅ Столик успешно добавлен!", "Успех",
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