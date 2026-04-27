
using Microsoft.EntityFrameworkCore;
using APIWorkKurs.Models;

namespace APIWorkKurs.Contexts
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options) { }

        // Таблицы в базе данных
        public DbSet<Clients> clients { get; set; }        
        public DbSet<Tables> tables { get; set; }           
        public DbSet<Bookings> bookings { get; set; } 
    }
}