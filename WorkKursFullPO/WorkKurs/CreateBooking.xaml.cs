using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using WorkKurs.Contexts;
using WorkKurs.Models;

namespace WorkKurs
{
    public partial class CreateBooking : Window
    {
        private List<Clients> _allClients;
        private List<TableAvailability> _allTables;
        private Clients _selectedClient;
        private Tables _selectedTable;
        private DateTime _selectedDate;
        private TimeSpan _selectedTime;

        public CreateBooking()
        {
            InitializeComponent();
            _selectedDate = DateTime.Today;
            dpBookingDate.SelectedDate = _selectedDate;
            dpBookingDate.DisplayDateStart = DateTime.Today;
            LoadAllClients();
        }

        private void LoadAllClients()
        {
            try
            {
                using (var context = new DatabaseContexts())
                {
                    _allClients = context.clients.ToList();
                }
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
                _selectedClient = selected.Client;
                txtSelectedFIO.Text = _selectedClient.clientFIO;
                txtSelectedPhone.Text = _selectedClient.phone;
                txtSelectedEmail.Text = _selectedClient.email;
            }
        }

        private void btnNewClient_Click(object sender, RoutedEventArgs e)
        {
            var createClientWindow = new CreateClient();
            createClientWindow.Owner = this;
            createClientWindow.ShowDialog();

            LoadAllClients();
            txtClientSearch.Text = "";
        }

        private void btnCheckTables_Click(object sender, RoutedEventArgs e)
        {
            if (dpBookingDate.SelectedDate == null)
            {
                MessageBox.Show("Выберите дату бронирования!");
                return;
            }

            if (string.IsNullOrWhiteSpace(cmbBookingTime.Text))
            {
                MessageBox.Show("Выберите время бронирования!");
                return;
            }

            try
            {
                _selectedDate = dpBookingDate.SelectedDate.Value;
                _selectedTime = TimeSpan.Parse(cmbBookingTime.Text);

                CheckAvailableTables();
            }
            catch (FormatException)
            {
                MessageBox.Show("Некорректный формат времени! Используйте формат ЧЧ:ММ (например, 18:00)");
            }
        }

        private void CheckAvailableTables()
        {
            try
            {
                using (var context = new DatabaseContexts())
                {
                    var allTables = context.tables.ToList();
                    var bookings = context.bookings
                        .Where(b => b.bookingDate.Date == _selectedDate.Date)
                        .ToList();

                    var availableTables = new List<TableAvailability>();

                    foreach (var table in allTables)
                    {
                        bool isAvailable = true;
                        string conflictInfo = "";

                        var tableBookings = bookings.Where(b => b.tableId == table.tableId);

                        foreach (var booking in tableBookings)
                        {
                            DateTime bookingStart = booking.bookingDate.Date + booking.bookingTime;
                            DateTime bookingEnd = bookingStart.AddHours(2);
                            DateTime requestedStart = _selectedDate.Date + _selectedTime;
                            DateTime requestedEnd = requestedStart.AddHours(2);

                            if (requestedStart < bookingEnd && requestedEnd > bookingStart)
                            {
                                isAvailable = false;
                                conflictInfo = $" (занят с {booking.bookingTime:hh\\:mm})";
                                break;
                            }
                        }

                        availableTables.Add(new TableAvailability
                        {
                            Table = table,
                            TableNumber = table.numberTable,
                            IsAvailable = isAvailable,
                            AvailabilityText = isAvailable ? "СВОБОДЕН" : $"ЗАНЯТ{conflictInfo}"
                        });
                    }

                    _allTables = availableTables.Where(t => t.IsAvailable).ToList();
                    FilterTables();

                    if (_allTables.Count == 0)
                    {
                        MessageBox.Show("На выбранное время нет свободных столиков!",
                                      "Информация",
                                      MessageBoxButton.OK,
                                      MessageBoxImage.Information);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при проверке доступности: {ex.Message}");
            }
        }

        private void FilterTables()
        {
            if (_allTables == null) return;

            string searchText = txtTableSearch.Text.ToLower();

            var filteredTables = _allTables
                .Where(t => string.IsNullOrWhiteSpace(searchText) ||
                           t.TableNumber.ToString().Contains(searchText))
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
            if (lstTables.SelectedItem is TableAvailability selected)
            {
                _selectedTable = selected.Table;
                txtSelectedTable.Text = $"Выбран столик №{selected.TableNumber}";
            }
        }

        private void btnCreateBooking_Click(object sender, RoutedEventArgs e)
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
                MessageBox.Show("Выберите дату бронирования!");
                return;
            }

            if (string.IsNullOrWhiteSpace(cmbBookingTime.Text))
            {
                MessageBox.Show("Выберите время бронирования!");
                return;
            }

            try
            {
                TimeSpan bookingTime = TimeSpan.Parse(cmbBookingTime.Text);
                DateTime bookingDate = dpBookingDate.SelectedDate.Value;

                using (var context = new DatabaseContexts())
                {
                    var existingBooking = context.bookings
                        .Where(b => b.tableId == _selectedTable.tableId &&
                                   b.bookingDate.Date == bookingDate.Date)
                        .ToList();

                    foreach (var booking in existingBooking)
                    {
                        DateTime existingStart = booking.bookingDate.Date + booking.bookingTime;
                        DateTime existingEnd = existingStart.AddHours(2);
                        DateTime requestedStart = bookingDate.Date + bookingTime;
                        DateTime requestedEnd = requestedStart.AddHours(2);

                        if (requestedStart < existingEnd && requestedEnd > existingStart)
                        {
                            MessageBox.Show($"Этот столик уже занят в выбранное время!\n" +
                                          $"Занят с {booking.bookingTime:hh\\:mm}");
                            return;
                        }
                    }

                    var newBooking = new Bookings
                    {
                        clientId = _selectedClient.clientId,
                        tableId = _selectedTable.tableId,
                        bookingDate = bookingDate,
                        bookingTime = bookingTime
                    };

                    context.bookings.Add(newBooking);
                    context.SaveChanges();

                    MessageBox.Show($"Бронирование успешно создано!\n\n" +
                                  $"Клиент: {_selectedClient.clientFIO}\n" +
                                  $"Столик: №{_selectedTable.numberTable}\n" +
                                  $"Дата: {bookingDate:dd.MM.yyyy}\n" +
                                  $"Время: {bookingTime:hh\\:mm}",
                                  "Успешно", MessageBoxButton.OK, MessageBoxImage.Information);

                    this.DialogResult = true;
                    this.Close();
                }
            }
            catch (FormatException)
            {
                MessageBox.Show("Некорректный формат времени!");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при создании бронирования: {ex.Message}");
            }
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
            this.Close();
        }
    }

    public class ClientDisplay
    {
        public Clients Client { get; set; }
        public string DisplayName { get; set; }
    }

    public class TableAvailability
    {
        public Tables Table { get; set; }
        public int TableNumber { get; set; }
        public bool IsAvailable { get; set; }
        public string AvailabilityText { get; set; }
    }
}