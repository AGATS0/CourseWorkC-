using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using WorkKurs.Contexts;
using WorkKurs.Models;

namespace WorkKurs
{
    public partial class UpdateBooking : Window
    {
        private Bookings _currentBooking;
        private Clients _currentClient;
        private Tables _currentTable;
        private Clients _selectedNewClient;
        private Tables _selectedNewTable;
        private DateTime? _newDate;
        private TimeSpan? _newTime;
        private List<Clients> _allClients;
        private List<TableAvailability> _allTables;

        public UpdateBooking(int bookingId)
        {
            InitializeComponent();
            LoadBookingData(bookingId);
            LoadAllClients();
        }

        private void LoadBookingData(int bookingId)
        {
            try
            {
                using (var context = new DatabaseContexts())
                {
                    _currentBooking = context.bookings
                        .FirstOrDefault(b => b.bookingId == bookingId);

                    if (_currentBooking != null)
                    {
                        _currentClient = context.clients.FirstOrDefault(c => c.clientId == _currentBooking.clientId);
                        _currentTable = context.tables.FirstOrDefault(t => t.tableId == _currentBooking.tableId);

                        txtCurrentClient.Text = _currentClient?.clientFIO ?? "Неизвестный клиент";
                        txtCurrentTable.Text = $"Столик №{_currentTable?.numberTable}";
                        txtCurrentDate.Text = _currentBooking.bookingDate.ToString("dd.MM.yyyy");
                        txtCurrentTime.Text = _currentBooking.bookingTime.ToString(@"hh\:mm");

                        dpNewBookingDate.SelectedDate = _currentBooking.bookingDate;
                        cmbNewBookingTime.Text = _currentBooking.bookingTime.ToString(@"hh\:mm");
                    }
                    else
                    {
                        MessageBox.Show("Бронирование не найдено!");
                        Close();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных: {ex.Message}");
                Close();
            }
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
                _selectedNewClient = selected.Client;
                txtNewClient.Text = selected.DisplayName;
            }
        }

        private void btnCheckTables_Click(object sender, RoutedEventArgs e)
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

                CheckAvailableTables();

                txtNewDateTime.Text = $"{_newDate:dd.MM.yyyy} в {_newTime:hh\\:mm}";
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
                        .Where(b => b.bookingDate.Date == _newDate.Value.Date)
                        .ToList();

                    var availableTables = new List<TableAvailability>();

                    foreach (var table in allTables)
                    {
                        bool isAvailable = true;
                        string conflictInfo = "";

                        var tableBookings = bookings.Where(b => b.tableId == table.tableId);

                        foreach (var booking in tableBookings)
                        {
                            if (booking.bookingId == _currentBooking.bookingId)
                                continue;

                            DateTime bookingStart = booking.bookingDate.Date + booking.bookingTime;
                            DateTime bookingEnd = bookingStart.AddHours(2);
                            DateTime requestedStart = _newDate.Value.Date + _newTime.Value;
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
                _selectedNewTable = selected.Table;
                txtNewTable.Text = $"Столик №{selected.TableNumber}";
            }
        }

        private void btnUpdateBooking_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                int newClientId = _selectedNewClient?.clientId ?? _currentBooking.clientId;
                int newTableId = _selectedNewTable?.tableId ?? _currentBooking.tableId;
                DateTime newDate = _newDate ?? _currentBooking.bookingDate;
                TimeSpan newTime = _newTime ?? _currentBooking.bookingTime;

                if (newClientId == _currentBooking.clientId &&
                    newTableId == _currentBooking.tableId &&
                    newDate == _currentBooking.bookingDate &&
                    newTime == _currentBooking.bookingTime)
                {
                    MessageBox.Show("Нет изменений для сохранения!");
                    return;
                }

                using (var context = new DatabaseContexts())
                {
                    var bookingToUpdate = context.bookings
                        .FirstOrDefault(b => b.bookingId == _currentBooking.bookingId);

                    if (bookingToUpdate == null)
                    {
                        MessageBox.Show("Бронирование не найдено в базе данных!");
                        return;
                    }

                    if (newDate != bookingToUpdate.bookingDate ||
                        newTime != bookingToUpdate.bookingTime ||
                        newTableId != bookingToUpdate.tableId)
                    {
                        var existingBooking = context.bookings
                            .Where(b => b.tableId == newTableId &&
                                       b.bookingDate.Date == newDate.Date)
                            .ToList();

                        foreach (var booking in existingBooking)
                        {
                            if (booking.bookingId == _currentBooking.bookingId)
                                continue;

                            DateTime existingStart = booking.bookingDate.Date + booking.bookingTime;
                            DateTime existingEnd = existingStart.AddHours(2);
                            DateTime requestedStart = newDate.Date + newTime;
                            DateTime requestedEnd = requestedStart.AddHours(2);

                            if (requestedStart < existingEnd && requestedEnd > existingStart)
                            {
                                MessageBox.Show($"Этот столик уже занят в выбранное время!\n" +
                                              $"Занят с {booking.bookingTime:hh\\:mm}");
                                return;
                            }
                        }
                    }

                    bookingToUpdate.clientId = newClientId;
                    bookingToUpdate.tableId = newTableId;
                    bookingToUpdate.bookingDate = newDate;
                    bookingToUpdate.bookingTime = newTime;

                    context.bookings.Update(bookingToUpdate);
                    context.SaveChanges();

                    var client = context.clients.FirstOrDefault(c => c.clientId == newClientId);
                    var table = context.tables.FirstOrDefault(t => t.tableId == newTableId);

                    MessageBox.Show($"Бронирование успешно изменено!\n\n" +
                                  $"Клиент: {client?.clientFIO}\n" +
                                  $"Столик: №{table?.numberTable}\n" +
                                  $"Дата: {newDate:dd.MM.yyyy}\n" +
                                  $"Время: {newTime:hh\\:mm}",
                                  "Успешно", MessageBoxButton.OK, MessageBoxImage.Information);

                    DialogResult = true;
                    Close();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при изменении бронирования: {ex.Message}");
            }
        }

        private void btnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}