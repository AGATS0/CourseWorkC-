using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using WorkKursGUI.Models;

namespace WorkKursGUI
{
    public partial class AddBookingWindow : Window
    {
        private static HttpClient _httpClient => MainWindow.GetHttpClient();
        private List<Clients> _allClients;
        private Clients _selectedClient;
        private Tables _selectedTable;
        private List<AvailableTable> _availableTables;

        public AddBookingWindow()
        {
            InitializeComponent();
            LoadAllClients();
            dpBookingDate.SelectedDate = DateTime.Today;
        }

        private async void LoadAllClients()
        {
            try
            {
                var response = await _httpClient.GetStringAsync("clients");
                _allClients = JsonConvert.DeserializeObject<List<Clients>>(response);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки клиентов: {ex.Message}");
                _allClients = new List<Clients>();
            }
        }

        private void txtClientSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            string searchText = txtClientSearch.Text.ToLower();

            if (string.IsNullOrWhiteSpace(searchText))
            {
                lstClients.ItemsSource = null;
                return;
            }

            var filtered = _allClients
                .Where(c => c.clientFIO.ToLower().Contains(searchText) ||
                           c.phone.Contains(searchText))
                .Select(c => new ClientDisplay
                {
                    Client = c,
                    DisplayName = $"{c.clientFIO} (тел: {c.phone})"
                })
                .ToList();

            lstClients.ItemsSource = filtered;
        }

        private void lstClients_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (lstClients.SelectedItem is ClientDisplay selected)
            {
                _selectedClient = selected.Client;
                txtSelectedFIO.Text = _selectedClient.clientFIO;
                txtSelectedPhone.Text = _selectedClient.phone;
                txtSelectedEmail.Text = _selectedClient.email;
            }
        }

        private void btnNewClient_Click(object sender, RoutedEventArgs e)
        {
            var addClientWindow = new AddClientWindow();
            if (addClientWindow.ShowDialog() == true)
            {
                LoadAllClients();
                txtClientSearch.Text = "";
            }
        }

        private async void btnCheckTables_Click(object sender, RoutedEventArgs e)
        {
            if (dpBookingDate.SelectedDate == null)
            {
                MessageBox.Show("Выберите дату!");
                return;
            }

            if (string.IsNullOrWhiteSpace(cmbBookingTime.Text))
            {
                MessageBox.Show("Выберите время!");
                return;
            }

            if (_selectedClient == null)
            {
                MessageBox.Show("Выберите клиента!");
                return;
            }

            try
            {
                string date = dpBookingDate.SelectedDate.Value.ToString("yyyy-MM-dd");
                string time = cmbBookingTime.Text + ":00";   // <-- Важно: добавляем :00

                var response = await _httpClient.GetAsync($"bookings/available-tables?date={date}&time={time}");

                if (!response.IsSuccessStatusCode)
                {
                    string error = await response.Content.ReadAsStringAsync();
                    MessageBox.Show($"Ошибка: {error}");
                    return;
                }

                string json = await response.Content.ReadAsStringAsync();
                var result = JsonConvert.DeserializeObject<AvailableTablesResponse>(json);

                _availableTables = result.availableTables;

                if (_availableTables != null && _availableTables.Any())
                {
                    var tableList = _availableTables.Select(t => new TableDisplay
                    {
                        TableId = t.tableId,
                        TableNumber = t.numberTable,
                        DisplayText = $"Столик №{t.numberTable}"
                    }).ToList();

                    lstTables.ItemsSource = tableList;
                    grpTables.Visibility = Visibility.Visible;
                }
                else
                {
                    lstTables.ItemsSource = null;
                    grpTables.Visibility = Visibility.Collapsed;
                    MessageBox.Show("Нет свободных столиков на это время");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}");
            }
        }

        private void txtTableSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            FilterTables();
        }

        private void FilterTables()
        {
            if (_availableTables == null) return;

            string searchText = txtTableSearch.Text.ToLower();

            var filtered = _availableTables
                .Where(t => string.IsNullOrWhiteSpace(searchText) ||
                           t.numberTable.ToString().Contains(searchText))
                .Select(t => new TableDisplay
                {
                    TableId = t.tableId,
                    TableNumber = t.numberTable,
                    DisplayText = $"Столик №{t.numberTable}"
                })
                .OrderBy(t => t.TableNumber)
                .ToList();

            lstTables.ItemsSource = filtered;
        }

        private void lstTables_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (lstTables.SelectedItem is TableDisplay selected)
            {
                _selectedTable = new Tables
                {
                    tableId = selected.TableId,
                    numberTable = selected.TableNumber
                };
                txtSelectedTable.Text = $"Выбран столик №{selected.TableNumber}";
            }
        }

        private async void btnSave_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedClient == null)
            {
                MessageBox.Show("Выберите клиента!");
                return;
            }

            if (_selectedTable == null)
            {
                MessageBox.Show("Выберите столик!");
                return;
            }

            if (dpBookingDate.SelectedDate == null)
            {
                MessageBox.Show("Выберите дату!");
                return;
            }

            if (!TimeSpan.TryParse(cmbBookingTime.Text, out TimeSpan bookingTime))
            {
                MessageBox.Show("Некорректный формат времени!");
                return;
            }

            try
            {
                var booking = new
                {
                    clientId = _selectedClient.clientId,
                    tableId = _selectedTable.tableId,
                    bookingDate = dpBookingDate.SelectedDate.Value,
                    bookingTime = bookingTime.ToString(@"hh\:mm\:ss")   // <-- Правильный формат
                };

                string json = JsonConvert.SerializeObject(booking);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await _httpClient.PostAsync("bookings", content);

                if (response.IsSuccessStatusCode)
                {
                    MessageBox.Show("✅ Бронирование успешно создано!", "Успех");
                    DialogResult = true;
                    Close();
                }
                else
                {
                    string error = await response.Content.ReadAsStringAsync();
                    MessageBox.Show($"❌ Ошибка: {error}");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}");
            }
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }

}