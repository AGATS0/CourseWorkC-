using APIWorkKurs.Contexts;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace APIWorkKurs.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class DashboardController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public DashboardController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /dashboard/stats
        [HttpGet("stats")]
        public ActionResult<object> GetStats()
        {
            var totalClients = _context.clients.Count();
            var totalTables = _context.tables.Count();

          
            var bookedTableIds = _context.bookings
                .Select(b => b.tableId)
                .Distinct()
                .ToList();

            var availableTables = _context.tables.Count(t => !bookedTableIds.Contains(t.tableId));
            var occupiedTables = _context.tables.Count(t => bookedTableIds.Contains(t.tableId));
            var todayBookings = _context.bookings.Count(b => b.BookingDate.Date == DateTime.Today);

            return Ok(new
            {
                totalClients,
                totalTables,
                availableTables,
                occupiedTables,
                todayBookings
            });
        }

        // GET: /dashboard/next-bookings
        [HttpGet("next-bookings")]
        public ActionResult<object> GetRecentBookings()
        {
            var recentBookings = _context.bookings
                .Include(b => b.client)
                .Include(b => b.table)
                .Where(b => b.BookingDate >= DateTime.Today)
                .OrderBy(b => b.BookingDate)
                .ThenBy(b => b.BookingTime)
                .Select(b => new
                {
                    clientId = b.clientId,
                    tableId = b.tableId,
                    clientName = b.client.clientFIO,
                    clientPhone = b.client.phone,
                    tableNumber = b.table.numberTable,
                    bookingDate = b.BookingDate,
                    bookingTime = b.BookingTime
                })
                .Take(10)
                .ToList();

            return Ok(recentBookings);
        }
    }
}