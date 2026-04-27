using APIWorkKurs.Controllers;
using APIWorkKurs.Contexts;
using APIWorkKurs.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Text.Json;
using Xunit;

namespace APIWorkKurs.Tests
{
    public class BookingsControllerTests
    {
        private readonly ApplicationDbContext _context;
        private readonly BookingsController _controller;

        public BookingsControllerTests()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: "TestBookingDb_" + Guid.NewGuid())
                .Options;
            _context = new ApplicationDbContext(options);

            _context.tables.Add(new Tables { tableId = 1, numberTable = 1 });
            _context.tables.Add(new Tables { tableId = 2, numberTable = 2 });
            _context.clients.Add(new Clients { clientId = 1, clientFIO = "Тест", phone = "+79990001122", email = "test@mail.ru" });
            _context.SaveChanges();

            var user = new ClaimsPrincipal(new ClaimsIdentity(new Claim[]
            {
                new Claim("ClientId", "1"),
                new Claim(ClaimTypes.Role, "Client")
            }, "mock"));

            _controller = new BookingsController(_context);
            _controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = user }
            };
        }

        // Вспомогательный метод: конвертирует анонимный объект в типизированный через JSON
        private static T Deserialize<T>(object obj)
        {
            var json = JsonSerializer.Serialize(obj);
            return JsonSerializer.Deserialize<T>(json)!;
        }

        [Fact]
        public async Task GetAvailableTables_NoBookings_ReturnsAllTables()
        {
            var result = await _controller.GetAvailableTables(DateTime.Today, "18:00");

            var okResult = Assert.IsType<OkObjectResult>(result.Result);
            var response = Deserialize<AvailableTablesResponse>(okResult.Value!);
            Assert.Equal(2, response.availableTables.Count);
        }

        [Fact]
        public async Task CreateBooking_ValidData_ReturnsSuccess()
        {
            var booking = new Bookings
            {
                tableId = 1,
                BookingDate = DateTime.Today.AddDays(1),
                BookingTime = new TimeSpan(19, 0, 0)
            };

            var result = await _controller.CreateBooking(booking);

            var okResult = Assert.IsType<OkObjectResult>(result);
            var response = Deserialize<CreateBookingResponse>(okResult.Value!);
            Assert.True(response.success);
            Assert.Equal(1, await _context.bookings.CountAsync());
        }

        [Fact]
        public async Task CreateBooking_OverlappingTime_ReturnsBadRequest()
        {
            _context.bookings.Add(new Bookings
            {
                tableId = 1,
                clientId = 1,
                BookingDate = DateTime.Today,
                BookingTime = new TimeSpan(18, 0, 0)
            });
            await _context.SaveChangesAsync();

            var conflicting = new Bookings
            {
                tableId = 1,
                BookingDate = DateTime.Today,
                BookingTime = new TimeSpan(19, 0, 0)
            };

            var result = await _controller.CreateBooking(conflicting);

            var badRequestResult = Assert.IsType<BadRequestObjectResult>(result);
            var response = Deserialize<ErrorResponse>(badRequestResult.Value!);
            Assert.Contains("уже занят", response.error);
        }

        [Fact]
        public async Task DeleteBooking_NotOwner_ReturnsForbid()
        {
            _context.bookings.Add(new Bookings
            {
                bookingId = 100,
                clientId = 999,
                tableId = 1,
                BookingDate = DateTime.Today,
                BookingTime = new TimeSpan(10, 0, 0)
            });
            await _context.SaveChangesAsync();

            var result = await _controller.DeleteBooking(100);

            Assert.IsType<ForbidResult>(result);
        }

        [Fact]
        public async Task GetMyBookings_ReturnsOnlyCurrentClientBookings()
        {
            _context.bookings.Add(new Bookings { clientId = 1, tableId = 1, BookingDate = DateTime.Today.AddDays(2), BookingTime = new TimeSpan(14, 0, 0) });
            _context.bookings.Add(new Bookings { clientId = 2, tableId = 2, BookingDate = DateTime.Today.AddDays(2), BookingTime = new TimeSpan(15, 0, 0) });
            await _context.SaveChangesAsync();

            var result = await _controller.GetMyBookings();

            var okResult = Assert.IsType<OkObjectResult>(result.Result);
            var bookings = Assert.IsAssignableFrom<IEnumerable<Bookings>>(okResult.Value);
            Assert.Single(bookings);
            Assert.Equal(1, bookings.First().clientId);
        }
    }
}