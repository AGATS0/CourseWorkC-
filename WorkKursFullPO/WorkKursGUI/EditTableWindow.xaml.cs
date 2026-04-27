using Newtonsoft.Json;
using System;
using System.Net.Http;
using System.Text;
using System.Windows;
using WorkKursGUI.Models;

namespace WorkKursGUI
{
    public partial class EditTableWindow : Window
    {
        private static HttpClient _httpClient => MainWindow.GetHttpClient();
        private Tables _currentTable;

        public EditTableWindow(Tables table)
        {
            InitializeComponent();
            _currentTable = table;
            LoadTableData();
        }

        private void LoadTableData()
        {
            txtTableId.Text = $"Редактирование столика ID: {_currentTable.tableId}";
            txtNumber.Text = _currentTable.numberTable.ToString();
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

                // Обновляем данные
                _currentTable.numberTable = tableNumber;

                var json = JsonConvert.SerializeObject(_currentTable);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await _httpClient.PutAsync($"tables/{_currentTable.tableId}", content);

                if (response.IsSuccessStatusCode)
                {
                    MessageBox.Show("✅ Данные столика обновлены!", "Успех",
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