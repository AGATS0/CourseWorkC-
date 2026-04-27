using APIWorkKurs.Contexts;
using APIWorkKurs.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace APIWorkKurs.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]                     // Все методы требуют авторизации
    public class ClientsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public ClientsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: api/clients  (доступно всем)
        [HttpGet]
        [AllowAnonymous]
        public ActionResult<IEnumerable<Clients>> GetAllClients()
        {
            var clients = _context.clients.ToList();
            return Ok(clients);
        }

        // GET: api/clients/5
        [HttpGet("{id}")]
        [AllowAnonymous]
        public ActionResult<Clients> GetClient(int id)
        {
            var client = _context.clients.Find(id);
            if (client == null) return NotFound();
            return Ok(client);
        }

        // GET: api/clients/search?phone=...
        [HttpGet("search")]
        [AllowAnonymous]
        public async Task<ActionResult<IEnumerable<Clients>>> SearchClients([FromQuery] string phone)
        {
            if (string.IsNullOrEmpty(phone))
                return BadRequest("Номер телефона обязателен");

            var clients = await _context.clients
                .Where(c => c.phone.Contains(phone))
                .ToListAsync();

            return Ok(clients);
        }

        // POST, PUT, DELETE — только Администратор
        [Authorize(Roles = "Administrator")]
        [HttpPost]
        public ActionResult<Clients> CreateClient(Clients client)
        {
            if (_context.clients.Any(c => c.phone == client.phone))
                return BadRequest("Клиент с таким номером телефона уже существует");

            _context.clients.Add(client);
            _context.SaveChanges();

            return CreatedAtAction(nameof(GetClient), new { id = client.clientId }, client);
        }

        [Authorize(Roles = "Administrator")]
        [HttpPut("{id}")]
        public IActionResult UpdateClient(int id, Clients updatedClient)
        {
            if (id != updatedClient.clientId)
                return BadRequest("ID в запросе не совпадает");

            if (_context.clients.Any(c => c.phone == updatedClient.phone && c.clientId != id))
                return BadRequest("Клиент с таким номером телефона уже существует");

            _context.Entry(updatedClient).State = EntityState.Modified;

            try
            {
                _context.SaveChanges();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!_context.clients.Any(e => e.clientId == id))
                    return NotFound();
                throw;
            }

            return NoContent();
        }

        [Authorize(Roles = "Administrator")]
        [HttpDelete("{id}")]
        public IActionResult DeleteClient(int id)
        {
            var client = _context.clients.Find(id);
            if (client == null) return NotFound();

            if (_context.bookings.Any(b => b.clientId == id && b.BookingDate > DateTime.Now))
                return BadRequest("Нельзя удалить клиента с активными бронями");

            _context.clients.Remove(client);
            _context.SaveChanges();

            return NoContent();
        }
    }
}