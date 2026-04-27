using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using WorkKursGUI.Models;

namespace WorkKursGUI
{
    public partial class EditBookingWindow : Window
    {
        private static HttpClient _httpClient => MainWindow.GetHttpClient();
        private Bookings _currentBooking;
        private List<Clients> _allClients;
        private List<Tables> _allTables;
        private Clients _selectedNewClient;
        private Tables _selectedNewTable;
        private DateTime? _newDate;
        private TimeSpan? _newTime;
        private List<AvailableTable> _availableTables;

        public EditBookingWindow(Bookings booking)
        {
            InitializeComponent();
            _currentBooking = booking;
            LoadDataAsync();
            LoadBookingData();
        }

        private async void LoadDataAsync()
        {
            await LoadAllClientsAsync();
            LoadBookingData();
        }

        private async Task LoadAllClientsAsync()
        {
            try
            {
                var response = await _httpClient.GetStringAsync("clients");
                _allClients = JsonConvert.DeserializeObject<List<Clients>>(response);

                var response2 = await _httpClient.GetStringAsync("tables");
                _allTables = JsonConvert.DeserializeObject<List<Tables>>(response2);

            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных: {ex.Message}");
                _allClients = new List<Clients>();   
                _allTables = new List<Tables>();
            }
        }

        private void LoadBookingData()
        {
            
            var client = _allClients?.FirstOrDefault(c => c.clientId == _currentBooking.clientId);
            txtCurrentClient.Text = (client != null)
                ? client.clientFIO
                : $"ID: {_currentBooking.clientId}";

            var table = _allTables?.FirstOrDefault(t => t.tableId == _currentBooking.tableId);
            txtCurrentTable.Text = (table != null)
                ? table.numberTable.ToString() 
                : $"ID: {_currentBooking.tableId}";




            //txtCurrentTable.Text = $"ID: {_currentBooking.tableId}";
            txtCurrentDateTime.Text = $"{_currentBooking.BookingDate:dd.MM.yyyy} {_currentBooking.BookingTime:hh\\:mm}";

            dpNewBookingDate.SelectedDate = _currentBooking.BookingDate;
            cmbNewBookingTime.Text = _currentBooking.BookingTime.ToString(@"hh\:mm");
        }

        private void txtClientSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            string searchText = txtClientSearch.Text.ToLower();

            if (string.IsNullOrWhiteSpace(searchText))
            {
                lstClients.ItemsSource = null;
                return;
            }

            var filteredClients = _allClients
                .Where(c => c.clientFIO.ToLower().Contains(searchText) ||
                           c.phone.Contains(searchText))
                .Select(c => new ClientDisplay
                {
                    Client = c,
                    DisplayName = $"{c.clientFIO} (тел: {c.phone})"
                })
                .ToList();

            lstClients.ItemsSource = filteredClients;
        }

        private void lstClients_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (lstClients.SelectedItem is ClientDisplay selected)
            {
                _selectedNewClient = selected.Client;
                txtNewClient.Text = selected.DisplayName;
            }
        }

        private async void btnCheckTables_Click(object sender, RoutedEventArgs e)
        {
            if (dpNewBookingDate.SelectedDate == null)
            {
                MessageBox.Show("Выберите новую дату!");
                return;
            }

            if (string.IsNullOrWhiteSpace(cmbNewBookingTime.Text))
            {
                MessageBox.Show("Выберите новое время!");
                return;
            }

            try
            {
                _newDate = dpNewBookingDate.SelectedDate.Value;
                _newTime = TimeSpan.Parse(cmbNewBookingTime.Text);

                string date = _newDate.Value.ToString("yyyy-MM-dd");
                string time = cmbNewBookingTime.Text;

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
            catch (FormatException)
            {
                MessageBox.Show("Некорректный формат времени!");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}");
            }
        }

        private void FilterTables()
        {
            if (_availableTables == null) return;

            string searchText = txtTableSearch.Text.ToLower();

            var filteredTables = _availableTables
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

            lstTables.ItemsSource = filteredTables;
        }

        private void txtTableSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            FilterTables();
        }

        private void lstTables_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (lstTables.SelectedItem is TableDisplay selected)
            {
                _selectedNewTable = new Tables { tableId = selected.TableId, numberTable = selected.TableNumber };
                txtNewTable.Text = selected.DisplayText;
            }
        }

        private async void btnUpdateBooking_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                int newClientId = _selectedNewClient?.clientId ?? _currentBooking.clientId;
                int newTableId = _selectedNewTable?.tableId ?? _currentBooking.tableId;
                DateTime newDate = _newDate ?? _currentBooking.BookingDate;
                TimeSpan newTime = _newTime ?? _currentBooking.BookingTime;

                // Проверяем, есть ли изменения
                if (newClientId == _currentBooking.clientId &&
                    newTableId == _currentBooking.tableId &&
                    newDate == _currentBooking.BookingDate &&
                    newTime == _currentBooking.BookingTime)
                {
                    MessageBox.Show("Нет изменений для сохранения!");
                    return;
                }

                var updatedBooking = new
                {
                    bookingId = _currentBooking.bookingId,
                    clientId = newClientId,
                    tableId = newTableId,
                    BookingDate = newDate,
                    BookingTime = newTime
                };

                string json = JsonConvert.SerializeObject(updatedBooking);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await _httpClient.PutAsync($"bookings/{_currentBooking.bookingId}", content);

                if (response.IsSuccessStatusCode)
                {
                    MessageBox.Show("Бронирование успешно обновлено!", "Успех");
                    DialogResult = true;
                    Close();
                }
                else
                {
                    string error = await response.Content.ReadAsStringAsync();
                    MessageBox.Show($"Ошибка: {error}");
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

    // Вспомогательные классы
    public class ClientDisplay
    {
        public Clients Client { get; set; }
        public string DisplayName { get; set; }
    }

    public class TableDisplay
    {
        public int TableId { get; set; }
        public int TableNumber { get; set; }
        public string DisplayText { get; set; }
    }

    public class AvailableTablesResponse
    {
        public string date { get; set; }
        public string time { get; set; }
        public List<AvailableTable> availableTables { get; set; }
    }

    public class AvailableTable
    {
        public int tableId { get; set; }
        public int numberTable { get; set; }
        public bool isAvailable { get; set; }
    }
}