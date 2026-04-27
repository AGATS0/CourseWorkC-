using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Threading;
using WorkKurs.Contexts;
using WorkKurs.Models;

namespace WorkKurs
{
    public partial class MainWindow : Window
    {
        private DatabaseContexts _context;
        private DispatcherTimer _timer;

        public MainWindow()
        {
            InitializeComponent();
            _context = new DatabaseContexts();

            // Таймер для проверки каждую минуту
            _timer = new DispatcherTimer();
            _timer.Interval = TimeSpan.FromMinutes(1);
            _timer.Tick += Timer_Tick;
            _timer.Start();

            LoadAllData();
        }

        private void Timer_Tick(object sender, EventArgs e)
        {
            // Проверяем и удаляем прошедшие бронирования
            RemovePastBookings();
            LoadTodayBookings();
            UpdateLastUpdateTime();
        }

        private void LoadAllData()
        {
            try
            {
                Get_data_table();
                Get_data_client();
                Get_data_Booking();
                LoadTodayBookings();
                UpdateLastUpdateTime();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных: {ex.Message}");
            }
        }

        // звгрузка данных
        private void Get_data_Booking()
        {
            try
            {
                using (var context = new DatabaseContexts())
                {
                    DataGridBooking.ItemsSource = context.bookings
                        .OrderBy(b => b.bookingDate)
                        .ThenBy(b => b.bookingTime)
                        .ToList();
                }
            }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }

        private void Get_data_client()
        {
            try
            {
                using (var context = new DatabaseContexts())
                {
                    DataGridClient.ItemsSource = context.clients.ToList();
                }
            }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }

        private void Get_data_table()
        {
            try
            {
                using (var context = new DatabaseContexts())
                {
                    dataGridTable.ItemsSource = context.tables.ToList();
                }
            }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }

        
        private void LoadTodayBookings()
        {
            try
            {
                using (var context = new DatabaseContexts())
                {
                    var today = DateTime.Today;
                    var now = DateTime.Now;

                    var todayBookings = context.bookings
                        .Where(b => b.bookingDate.Date == today)
                        .OrderBy(b => b.bookingTime)
                        .ToList();
             
                    var displayList = new List<TodayBookingItem>();

                    foreach (var booking in todayBookings)
                    {
                        var client = context.clients.Find(booking.clientId);
                        var table = context.tables.Find(booking.tableId);

                        string status = booking.bookingTime < now.TimeOfDay ? "Прошло" : "Активно";

                        displayList.Add(new TodayBookingItem
                        {
                            BookingId = booking.bookingId,
                            Time = booking.bookingTime.ToString(@"hh\:mm"),
                            Client = client?.clientFIO ?? "Неизвестный",
                            Phone = client?.phone ?? "-",
                            Table = table?.numberTable.ToString() ?? "-",
                            Status = status
                        });
                    }

                    dgTodayBookings.ItemsSource = displayList;

                    int activeCount = displayList.Count(b => b.Status == "Активно");
                    txtStatus.Text = $"Активных бронирований на сегодня: {activeCount}";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки сегодняшних бронирований: {ex.Message}");
            }
        }


        private void RemovePastBookings()
        {
            try
            {
                using (var context = new DatabaseContexts())
                {
                    var today = DateTime.Today;
                    var currentTime = DateTime.Now.TimeOfDay;

                    var pastBookings = context.bookings
                        .Where(b => b.bookingDate.Date == today &&
                                   b.bookingTime < currentTime)
                        .ToList();

                    if (pastBookings.Any())
                    {
                        context.bookings.RemoveRange(pastBookings);
                        context.SaveChanges();

                        LoadTodayBookings();
                        Get_data_Booking();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при удалении прошедших бронирований: {ex.Message}");
            }
        }

        private void UpdateLastUpdateTime()
        {
            txtLastUpdate.Text = $"Последнее обновление: {DateTime.Now:HH:mm:ss}";
        }

        private void ButtonForCreateTable_Click(object sender, RoutedEventArgs e)
        {
            new CreateTable().ShowDialog();
            Get_data_table();
        }

        private void ButtonForCreateClient_Click(object sender, RoutedEventArgs e)
        {
            new CreateClient().ShowDialog();
            Get_data_client();
        }

        private void ButtonForCreateBooking_Click(object sender, RoutedEventArgs e)
        {
            new CreateBooking().ShowDialog();
            Get_data_Booking();
            LoadTodayBookings();
        }

        // Изменения
        private void Button_Update_Table_Click(object sender, RoutedEventArgs e)
        {
            if (dataGridTable.SelectedItem is Tables selectedTable)
            {
                new UpdateTable(selectedTable.tableId).ShowDialog();
                Get_data_table();
            }
            else
            {
                MessageBox.Show("Выберите стол для редактирования!");
            }
        }

        private void ButtonForUpdateClient_Click(object sender, RoutedEventArgs e)
        {
            if (DataGridClient.SelectedItem is Clients selectedClient)
            {
                new UpdateClient(selectedClient.clientId).ShowDialog();
                Get_data_client();
            }
            else
            {
                MessageBox.Show("Выберите клиента для редактирования!");
            }
        }

        private void ButtonForUpdateBooking_Click(object sender, RoutedEventArgs e)
        {
            if (DataGridBooking.SelectedItem is Bookings selectedBooking)
            {
                new UpdateBooking(selectedBooking.bookingId).ShowDialog();
                Get_data_Booking();
                LoadTodayBookings(); 
            }
            else
            {
                MessageBox.Show("Выберите бронирование для редактирования!");
            }
        }

        // Удаления
        private void ButtonForDeleteTable_Click(object sender, RoutedEventArgs e)
        {
            if (dataGridTable.SelectedItem is Tables selectedTable)
            {
                try
                {
                    using (var context = new DatabaseContexts())
                    {
                        var tableToDelete = context.tables.FirstOrDefault(t => t.tableId == selectedTable.tableId);
                        if (tableToDelete != null)
                        {
                            context.tables.Remove(tableToDelete);
                            context.SaveChanges();
                            MessageBox.Show("Стол успешно удален!");
                            Get_data_table();
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка удаления: {ex.Message}");
                }
            }
            else
            {
                MessageBox.Show("Выберите стол для удаления!");
            }
        }

        private void ButtonForDeleteClient_Click(object sender, RoutedEventArgs e)
        {
            if (DataGridClient.SelectedItem is Clients selectedClient)
            {
                try
                {
                    using (var context = new DatabaseContexts())
                    {
                        var clientToDelete = context.clients.FirstOrDefault(c => c.clientId == selectedClient.clientId);
                        if (clientToDelete != null)
                        {
                            context.clients.Remove(clientToDelete);
                            context.SaveChanges();
                            MessageBox.Show("Клиент успешно удален!");
                            Get_data_client();
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка удаления: {ex.Message}");
                }
            }
            else
            {
                MessageBox.Show("Выберите клиента для удаления!");
            }
        }

        private void ButtonForDeleteBooking_Click(object sender, RoutedEventArgs e)
        {
            if (DataGridBooking.SelectedItem is Bookings selectedBooking)
            {
                try
                {
                    using (var context = new DatabaseContexts())
                    {
                        var bookingToDelete = context.bookings.FirstOrDefault(b => b.bookingId == selectedBooking.bookingId);
                        if (bookingToDelete != null)
                        {
                            context.bookings.Remove(bookingToDelete);
                            context.SaveChanges();
                            MessageBox.Show("Бронирование успешно удалено!");
                            Get_data_Booking();
                            LoadTodayBookings(); 
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка удаления: {ex.Message}");
                }
            }
            else
            {
                MessageBox.Show("Выберите бронирование для удаления!");
            }
        }

        // Очистка ресурсов при закрытии
        protected override void OnClosed(EventArgs e)
        {
            _timer?.Stop();
            _context?.Dispose();
            base.OnClosed(e);
        }
    }

    public class TodayBookingItem
    {
        public int BookingId { get; set; }
        public string Time { get; set; }
        public string Client { get; set; }
        public string Phone { get; set; }
        public string Table { get; set; }
        public string Status { get; set; }
    }
}