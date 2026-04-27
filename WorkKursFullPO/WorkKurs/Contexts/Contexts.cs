using Microsoft.EntityFrameworkCore;
using Pomelo.EntityFrameworkCore.MySql.Storage;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using WorkKurs.Models;

namespace WorkKurs.Contexts
{
    class DatabaseContexts : DbContext
    {
       

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            string connectionString = "server=127.0.0.1;" +
           "port=3306;" +
           "userid=AGATS;" +
           "password=AGATS2904;" +
           "database=restorankv;" +
           "sslmode=none;";

            optionsBuilder.UseMySql(connectionString + "AllowPublicKeyRetrieval=True;SSL Mode=None;");
        }

        public DbSet<Clients> clients { get; set; }
        public DbSet<Tables> tables { get; set; }
        public DbSet<Bookings> bookings { get; set; }

       
    }

}

