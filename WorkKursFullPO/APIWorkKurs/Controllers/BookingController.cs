using APIWorkKurs.Contexts;
using APIWorkKurs.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace APIWorkKurs.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class BookingsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public BookingsController(ApplicationDbContext context)
        {
            _context = context;
        }

        private int? GetCurrentClientId()
        {
            var clientIdClaim = User.FindFirst("ClientId")?.Value;
            return int.TryParse(clientIdClaim, out int id) ? id : null;
        }

        [HttpGet("available-tables")]
        [AllowAnonymous]
        public async Task<ActionResult<object>> GetAvailableTables([FromQuery] DateTime date, [FromQuery] string time)
        {
            try
            {
                TimeSpan requestedTime = TimeSpan.Parse(time);
                DateTime requestedStart = date.Date + requestedTime;
                DateTime requestedEnd = requestedStart.AddHours(2);

                var allTables = await _context.tables.ToListAsync();
                var bookings = await _context.bookings
                    .Where(b => b.BookingDate.Date == date.Date)
                    .ToListAsync();

                var availableTables = new List<object>();

                foreach (var table in allTables)
                {
                    bool isAvailable = true;
                    var tableBookings = bookings.Where(b => b.tableId == table.tableId);

                    foreach (var booking in tableBookings)
                    {
                        DateTime bookingStart = booking.BookingDate.Date + booking.BookingTime;
                        DateTime bookingEnd = bookingStart.AddHours(2);

                        if (requestedStart < bookingEnd && requestedEnd > bookingStart)
                        {
                            isAvailable = false;
                            break;
                        }
                    }

                    if (isAvailable)
                    {
                        availableTables.Add(new
                        {
                            tableId = table.tableId,
                            numberTable = table.numberTable,
                            isAvailable = true
                        });
                    }
                }

                return Ok(new
                {
                    date = date.ToString("dd.MM.yyyy"),
                    time = time,
                    availableTables = availableTables
                });
            }
            catch (FormatException)
            {
                return BadRequest("Некорректный формат времени. Используйте ЧЧ:ММ");
            }
        }

        [HttpGet("{tableId}/available-times")]
        [AllowAnonymous]
        public async Task<ActionResult<IEnumerable<string>>> GetAvailableTimesForTable(int tableId, [FromQuery] DateTime date)
        {
            try
            {
                var allTimes = new List<TimeSpan>();
                for (int hour = 9; hour <= 23; hour++)
                {
                    allTimes.Add(new TimeSpan(hour, 0, 0));
                    if (hour < 23)
                        allTimes.Add(new TimeSpan(hour, 30, 0));
                }

                var bookings = await _context.bookings
                    .Where(b => b.tableId == tableId && b.BookingDate.Date == date.Date)
                    .ToListAsync();

                var bookedTimes = bookings.Select(b => b.BookingTime).ToList();

                var availableTimes = allTimes
                    .Where(t => !bookedTimes.Contains(t))
                    .Select(t => t.ToString(@"hh\:mm"))
                    .ToList();

                return Ok(availableTimes);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Ошибка: {ex.Message}");
            }
        }

        [HttpGet("my")]
        [Authorize]
        public async Task<ActionResult<IEnumerable<Bookings>>> GetMyBookings()
        {
            var clientId = GetCurrentClientId();
            if (clientId == null)
                return Unauthorized(new { message = "Не авторизован" });

            var bookings = await _context.bookings
                .Include(b => b.client)
                .Include(b => b.table)
                .Where(b => b.clientId == clientId && b.BookingDate >= DateTime.Today)
                .OrderBy(b => b.BookingDate)
                .ThenBy(b => b.BookingTime)
                .ToListAsync();

            return Ok(bookings);
        }

        [HttpPost]
        [Authorize]
        public async Task<ActionResult> CreateBooking(Bookings booking)
        {
            try
            {
                var currentClientId = GetCurrentClientId();

                if (currentClientId == null)
                    return Unauthorized(new { message = "Не авторизован" });

                if (!User.IsInRole("Administrator"))
                {
                    booking.clientId = currentClientId.Value;
                }
                else if (booking.clientId == 0)
                {
                    booking.clientId = currentClientId.Value;
                }

                var client = await _context.clients.FindAsync(booking.clientId);
                if (client == null)
                    return BadRequest($"Клиент с ID {booking.clientId} не найден");

                var table = await _context.tables.FindAsync(booking.tableId);
                if (table == null)
                    return BadRequest($"Столик с ID {booking.tableId} не найден");

                DateTime requestedStart = booking.BookingDate.Date + booking.BookingTime;
                DateTime requestedEnd = requestedStart.AddHours(2);

                var existingBookings = await _context.bookings
                    .Where(b => b.tableId == booking.tableId &&
                               b.BookingDate.Date == booking.BookingDate.Date)
                    .ToListAsync();

                foreach (var existing in existingBookings)
                {
                    DateTime existingStart = existing.BookingDate.Date + existing.BookingTime;
                    DateTime existingEnd = existingStart.AddHours(2);

                    if (requestedStart < existingEnd && requestedEnd > existingStart)
                    {
                        return BadRequest(new
                        {
                            error = $"Столик №{table.numberTable} уже занят в выбранное время!",
                            conflictTime = existing.BookingTime.ToString(@"hh\:mm")
                        });
                    }
                }

                _context.bookings.Add(booking);
                await _context.SaveChangesAsync();

                return Ok(new
                {
                    success = true,
                    message = "Бронирование создано успешно!",
                    details = new
                    {
                        client = client.clientFIO,
                        clientPhone = client.phone,
                        table = table.numberTable,
                        date = booking.BookingDate.ToString("dd.MM.yyyy"),
                        time = booking.BookingTime.ToString(@"hh\:mm")
                    }
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Ошибка: {ex.Message}");
            }
        }

        [HttpDelete("{bookingId}")]
        [Authorize]
        public async Task<IActionResult> DeleteBooking(int bookingId)
        {
            try
            {

                var booking = await _context.bookings.FindAsync(bookingId);
                if (booking == null)
                    return NotFound("Бронирование не найдено");

                var currentClientId = GetCurrentClientId();
                if (currentClientId == null)
                    return Unauthorized("Не авторизован");

                if (!User.IsInRole("Administrator") && booking.clientId != currentClientId)
                    return Forbid("Вы можете удалять только свои бронирования");

                _context.bookings.Remove(booking);
                await _context.SaveChangesAsync();

                return Ok(new { success = true, message = "Бронирование удалено" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Ошибка: {ex.Message}");
            }
        }

        [Authorize(Roles = "Administrator")]
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Bookings>>> GetBookings()
        {
            return await _context.bookings
                .Include(b => b.client)
                .Include(b => b.table)
                .OrderBy(b => b.BookingDate)
                .ThenBy(b => b.BookingTime)
                .ToListAsync();
        }

        [Authorize(Roles = "Administrator")]
        [HttpGet("date/{date}")]
        public async Task<ActionResult<IEnumerable<Bookings>>> GetBookingsByDate(DateTime date)
        {
            var bookings = await _context.bookings
                .Include(b => b.client)
                .Include(b => b.table)
                .Where(b => b.BookingDate.Date == date.Date)
                .OrderBy(b => b.BookingTime)
                .ToListAsync();

            return Ok(bookings);
        }

        [Authorize(Roles = "Administrator")]
        [HttpPut("{bookingId}")]
        public async Task<IActionResult> UpdateBooking(int bookingId, Bookings updatedBooking)
        {
            try
            {
                var booking = await _context.bookings.FirstOrDefaultAsync(b => b.bookingId == bookingId);
                if (booking == null)
                    return NotFound("Бронирование не найдено");

                if (updatedBooking.clientId != booking.clientId)
                {
                    var newClient = await _context.clients.FindAsync(updatedBooking.clientId);
                    if (newClient == null)
                        return BadRequest($"Клиент с ID {updatedBooking.clientId} не найден");
                }

                if (updatedBooking.tableId != booking.tableId)
                {
                    var newTable = await _context.tables.FindAsync(updatedBooking.tableId);
                    if (newTable == null)
                        return BadRequest($"Столик с ID {updatedBooking.tableId} не найден");
                }

                DateTime requestedStart = updatedBooking.BookingDate.Date + updatedBooking.BookingTime;
                DateTime requestedEnd = requestedStart.AddHours(2);

                var existingBookings = await _context.bookings
                    .Where(b => b.tableId == updatedBooking.tableId &&
                               b.BookingDate.Date == updatedBooking.BookingDate.Date &&
                               b.bookingId != bookingId)
                    .ToListAsync();

                foreach (var existing in existingBookings)
                {
                    DateTime existingStart = existing.BookingDate.Date + existing.BookingTime;
                    DateTime existingEnd = existingStart.AddHours(2);

                    if (requestedStart < existingEnd && requestedEnd > existingStart)
                    {
                        return BadRequest(new
                        {
                            error = "Столик уже занят в выбранное время!",
                            conflictTime = existing.BookingTime.ToString(@"hh\:mm")
                        });
                    }
                }

                booking.clientId = updatedBooking.clientId;
                booking.tableId = updatedBooking.tableId;
                booking.BookingDate = updatedBooking.BookingDate.Date;
                booking.BookingTime = updatedBooking.BookingTime;

                await _context.SaveChangesAsync();

                var table = await _context.tables.FindAsync(booking.tableId);
                var client = await _context.clients.FindAsync(booking.clientId);

                return Ok(new
                {
                    success = true,
                    message = "Бронирование обновлено успешно!",
                    details = new
                    {
                        client = client?.clientFIO ?? "Неизвестный клиент",
                        table = table?.numberTable ?? 0,
                        date = booking.BookingDate.ToString("dd.MM.yyyy"),
                        time = booking.BookingTime.ToString(@"hh\:mm")
                    }
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Ошибка: {ex.Message}");
            }
        }

        [HttpGet("check-client")]
        [Authorize(Roles = "Administrator")]
        public async Task<ActionResult<CheckClientResponse>> CheckClientByPhone([FromQuery] string phone)
        {
            var client = await _context.clients.FirstOrDefaultAsync(c => c.phone == phone);

            if (client == null)
                return Ok(new CheckClientResponse { exists = false });

            return Ok(new CheckClientResponse
            {
                exists = true,
                clientId = client.clientId,
                clientName = client.clientFIO
            });
        }

        [HttpPost("client")]
        [Authorize(Roles = "Administrator")]
        public async Task<ActionResult> CreateClientQuick([FromBody] QuickClientDto client)
        {
            var existingClient = await _context.clients.FirstOrDefaultAsync(c => c.phone == client.phone);
            if (existingClient != null)
                return Ok(new { clientId = existingClient.clientId });

            var newClient = new Clients
            {
                clientFIO = client.clientFIO,
                phone = client.phone,
                email = client.email ?? ""
            };

            _context.clients.Add(newClient);
            await _context.SaveChangesAsync();

            return Ok(new { clientId = newClient.clientId });
        }
    }

    // DTO-классы
    public class QuickClientDto
    {
        public string clientFIO { get; set; } = string.Empty;
        public string phone { get; set; } = string.Empty;
        public string email { get; set; } = string.Empty;
    }

    public class CheckClientResponse
    {
        public bool exists { get; set; }
        public int? clientId { get; set; }
        public string clientName { get; set; } = string.Empty;
    }
}