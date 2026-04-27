using APIWorkKurs.Contexts;
using APIWorkKurs.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;

namespace APIWorkKurs.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class TablesController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public TablesController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        [AllowAnonymous]
        public ActionResult<IEnumerable<Tables>> GetAllTables()
        {
            var tables = _context.tables.ToList();
            return Ok(tables);
        }

        [HttpGet("{id}")]
        [AllowAnonymous]
        public ActionResult<Tables> GetTable(int id)
        {
            var table = _context.tables.Find(id);
            if (table == null) return NotFound();
            return Ok(table);
        }

        [Authorize(Roles = "Administrator")]
        [HttpPost]
        public ActionResult<Tables> CreateTable(Tables table)
        {
            if (_context.tables.Any(t => t.numberTable == table.numberTable))
                return BadRequest("Столик с таким номером уже существует");

            _context.tables.Add(table);
            _context.SaveChanges();

            return CreatedAtAction(nameof(GetTable), new { id = table.tableId }, table);
        }

        [Authorize(Roles = "Administrator")]
        [HttpPut("{id}")]
        public IActionResult UpdateTable(int id, Tables updatedTable)
        {
            if (id != updatedTable.tableId)
                return BadRequest("ID в запросе не совпадает");

            if (_context.tables.Any(t => t.numberTable == updatedTable.numberTable && t.tableId != id))
                return BadRequest("Столик с таким номером уже существует");

            _context.Entry(updatedTable).State = EntityState.Modified;

            try
            {
                _context.SaveChanges();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!_context.tables.Any(e => e.tableId == id))
                    return NotFound();
                throw;
            }

            return NoContent();
        }

        [Authorize(Roles = "Administrator")]
        [HttpDelete("{id}")]
        public IActionResult DeleteTable(int id)
        {
            var table = _context.tables.Find(id);
            if (table == null) return NotFound();

            if (_context.bookings.Any(b => b.tableId == id && b.BookingDate > DateTime.Now))
                return BadRequest("Нельзя удалить столик с активными бронями");

            _context.tables.Remove(table);
            _context.SaveChanges();

            return NoContent();
        }
    }
}