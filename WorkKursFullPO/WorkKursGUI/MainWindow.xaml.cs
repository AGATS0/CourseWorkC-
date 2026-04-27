using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Threading;
using WorkKursGUI.Models;

namespace WorkKursGUI
{
    public partial class MainWindow : Window
    {
        private static readonly HttpClient _httpClient;
        public static HttpClient GetHttpClient() => _httpClient;

        private DispatcherTimer _timer;
        private List<Clients> _allClients;
        private List<Tables> _allTables;

        static MainWindow()
        {
            var handler = new HttpClientHandler
            {
                CookieContainer = new CookieContainer(),
                UseCookies = true
            };

            _httpClient = new HttpClient(handler)
            {
                BaseAddress = new Uri("http://localhost:5245/api/")
            };
        }

        public MainWindow()
        {
            InitializeComponent();

            _timer = new DispatcherTimer();
            _timer.Interval = TimeSpan.FromMinutes(1);
            _timer.Tick += Timer_Tick;
            _timer.Start();
        }

        private async void Window_Loaded(object sender, RoutedEventArgs e)
        {
            await AutoLoginAsAdmin();
            await LoadAllData();
        }

        private async Task AutoLoginAsAdmin()
        {
            try
            {
                // Отправляем код на тестовый номер администратора
                var sendResponse = await _httpClient.PostAsync("auth/send-code",
                    new StringContent(JsonConvert.SerializeObject(new { phone = "+79999999999" }), Encoding.UTF8, "application/json"));

                // Верифицируем код (123456)
                var verifyResponse = await _httpClient.PostAsync("auth/verify-code",
                    new StringContent(JsonConvert.SerializeObject(new
                    {
                        phone = "+79999999999",
                        code = "123456"
                    }), Encoding.UTF8, "application/json"));

                if (verifyResponse.IsSuccessStatusCode)
                {
                    // Логин прошёл успешно
                   
                    Console.WriteLine("GUI: Автоматический вход как Администратор выполнен");
                }
                else
                {
                    MessageBox.Show("Не удалось автоматически войти как администратор", "Ошибка авторизации",
                        MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка автоматического входа: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async Task LoadAllData()
        {
            await LoadReferenceData();
            await LoadTodayBookings();
            await LoadCurrentTable();
            UpdateTodayDate();
        }

        private async Task LoadReferenceData()
        {
            try
            {
                var clientsJson = await _httpClient.GetStringAsync("clients");
                _allClients = JsonConvert.DeserializeObject<List<Clients>>(clientsJson);

                var tablesJson = await _httpClient.GetStringAsync("tables");
                _allTables = JsonConvert.DeserializeObject<List<Tables>>(tablesJson);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки справочных данных: {ex.Message}");
            }
        }

        private async Task LoadTodayBookings()
        {
            try
            {
                string today = DateTime.Now.ToString("yyyy-MM-dd");
                var response = await _httpClient.GetAsync($"bookings/date/{today}");

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    var bookings = JsonConvert.DeserializeObject<List<Bookings>>(json);

                    var currentTime = DateTime.Now.TimeOfDay;
                    var displayList = new List<TodayBookingItem>();

                    foreach (var booking in bookings)
                    {
                        var client = _allClients?.FirstOrDefault(c => c.clientId == booking.clientId);
                        var table = _allTables?.FirstOrDefault(t => t.tableId == booking.tableId);

                        string status = booking.BookingTime < currentTime ? "Прошло" : "Активно";

                        displayList.Add(new TodayBookingItem
                        {
                            BookingId = booking.bookingId,
                            TimeDisplay = booking.BookingTime.ToString(@"hh\:mm"),
                            ClientName = client?.clientFIO ?? $"ID: {booking.clientId}",
                            ClientPhone = client?.phone ?? "-",
                            TableNumber = table?.numberTable ?? 0,
                            Status = status,
                            BookingTime = booking.BookingTime
                        });
                    }

                    displayList = displayList.OrderBy(b => b.BookingTime).ToList();
                    dgTodayBookings.ItemsSource = displayList;

                    txtTotalToday.Text = displayList.Count.ToString();
                    txtActiveToday.Text = displayList.Count(b => b.Status == "Активно").ToString();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки сегодняшних бронирований: {ex.Message}");
            }
        }

        private async Task LoadCurrentTable()
        {
            try
            {
                string endpoint;

                switch (cmbEntity.SelectedIndex)
                {
                    case 0:
                        endpoint = "bookings";
                        break;
                    case 1:
                        endpoint = "tables";
                        break;
                    case 2:
                        endpoint = "clients";
                        break;
                    default:
                        endpoint = "bookings";
                        break;
                }

                var json = await _httpClient.GetStringAsync(endpoint);

                if (endpoint == "bookings")
                    dataGrid.ItemsSource = JsonConvert.DeserializeObject<List<Bookings>>(json);
                else if (endpoint == "tables")
                    dataGrid.ItemsSource = JsonConvert.DeserializeObject<List<Tables>>(json);
                else if (endpoint == "clients")
                    dataGrid.ItemsSource = JsonConvert.DeserializeObject<List<Clients>>(json);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки: {ex.Message}");
            }
        }

        private void UpdateTodayDate()
        {
            txtTodayDate.Text = DateTime.Now.ToString("dd MMMM yyyy");
        }

        private async void Timer_Tick(object sender, EventArgs e)
        {
            await LoadTodayBookings();
            await LoadCurrentTable();
        }

        private async void Load_Click(object sender, RoutedEventArgs e)
        {
            await LoadCurrentTable();
        }

        private void Add_Click(object sender, RoutedEventArgs e)
        {
            Window window= null;

            switch (cmbEntity.SelectedIndex)
            {
                case 0:
                    window = new AddBookingWindow();
                    break;
                case 1:
                    window = new AddTableWindow();
                    break;
                case 2:
                    window = new AddClientWindow();
                    break;
                default:
                    return;
            }

            if (window != null && window.ShowDialog() == true)
            {
                LoadAllData();
            }
        }

        private void Edit_Click(object sender, RoutedEventArgs e)
        {
            var selected = dataGrid.SelectedItem;
            if (selected == null)
            {
                MessageBox.Show("Выберите запись для редактирования");
                return;
            }

            Window window = null;
            switch (cmbEntity.SelectedIndex)
            {
                case 0:
                    if (selected is Bookings b)
                        window = new EditBookingWindow(b);
                    break;
                case 1:
                    if (selected is Tables t)
                        window = new EditTableWindow(t);
                    break;
                case 2:
                    if (selected is Clients c)
                        window = new EditClientWindow(c);
                    break;
            }

            if (window?.ShowDialog() == true)
            {
                LoadAllData();
            }
        }

        private async Task RemovePastBookings()
        {
            try
            {
                string today = DateTime.Now.ToString("yyyy-MM-dd");
                var currentTime = DateTime.Now.TimeOfDay;

                // Получаем все бронирования на сегодня
                var response = await _httpClient.GetAsync($"bookings/date/{today}");

                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync();
                    var bookings = JsonConvert.DeserializeObject<List<Bookings>>(json);

                    foreach (var booking in bookings)
                    {
                        // Если время бронирования уже прошло — удаляем
                        if (booking.BookingTime < currentTime)
                        {
                            await _httpClient.DeleteAsync($"bookings/{booking.bookingId}");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка при удалении прошедших бронирований: {ex.Message}");
                // Можно показать пользователю, но не обязательно
            }
        }

        private async void btnClearPast_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show(
                "Удалить все прошедшие бронирования на сегодня?\n\nЭто действие нельзя отменить.",
                "Подтверждение",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes) return;

            try
            {
                await RemovePastBookings();
                await LoadAllData();
                MessageBox.Show("Прошедшие бронирования успешно удалены!", "Готово");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при очистке: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async void Delete_Click(object sender, RoutedEventArgs e)
        {
            var selectedItem = dataGrid.SelectedItem;
            if (selectedItem == null)
            {
                MessageBox.Show("Выберите запись для удаления", "Внимание",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                bool deleted = false;

                switch (cmbEntity.SelectedIndex)
                {
                    case 0: // Бронирования
                        if (selectedItem is Bookings booking)
                        {
                            deleted = await DeleteBookingAsync(booking);
                        }
                        break;

                    case 1: // Столики
                        if (selectedItem is Tables table)
                        {
                            deleted = await DeleteTableAsync(table);
                        }
                        break;

                    case 2: // Клиенты
                        if (selectedItem is Clients client)
                        {
                            deleted = await DeleteClientAsync(client);
                        }
                        break;
                }

                if (deleted)
                {
                    await LoadAllData();   // обновляем таблицу
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при удалении: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private async Task<bool> DeleteBookingAsync(Bookings booking)
        {
            var result = MessageBox.Show(
                $"Удалить бронирование?\nКлиент: {booking.clientId}\nСтолик: {booking.tableId}\nДата: {booking.BookingDate:dd.MM.yyyy} {booking.BookingTime:hh\\:mm}",
                "Подтверждение удаления",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes) return false;

            var response = await _httpClient.DeleteAsync($"bookings/{booking.bookingId}");
            return response.IsSuccessStatusCode;
        }

        private async Task<bool> DeleteTableAsync(Tables table)
        {
            var result = MessageBox.Show(
                $"Удалить столик №{table.numberTable}?",
                "Подтверждение",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes) return false;

            var response = await _httpClient.DeleteAsync($"tables/{table.tableId}");
            return response.IsSuccessStatusCode;
        }

        private async Task<bool> DeleteClientAsync(Clients client)
        {
            var result = MessageBox.Show(
                $"Удалить клиента {client.clientFIO}?",
                "Подтверждение",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes) return false;

            var response = await _httpClient.DeleteAsync($"clients/{client.clientId}");
            return response.IsSuccessStatusCode;
        }

        private async void btnRefreshToday_Click(object sender, RoutedEventArgs e)
        {
            await LoadTodayBookings();
        }


        protected override void OnClosed(EventArgs e)
        {
            _timer?.Stop();
            base.OnClosed(e);
        }
    }


    // Вспомогательный класс для сегодняшних бронирований
    public class TodayBookingItem
    {
        public int BookingId { get; set; }
        public string TimeDisplay { get; set; }
        public string ClientName { get; set; }
        public string ClientPhone { get; set; }
        public int TableNumber { get; set; }
        public string Status { get; set; }
        public TimeSpan BookingTime { get; set; }
    }
}