using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;



namespace WorkKurs.Models
{
    [Table("bookings")]   
    public class Bookings
    {
        [Key]
        [Column("id")]
        public int bookingId { get; set; }

        [ForeignKey("fk_booking_has_client")]
        [Column("clients_id")]
        public int clientId { get; set; }

        [ForeignKey("fk_booking_has_table")]
        [Column("tables_id")]
        public int tableId { get; set; }

        [Column("booking_date")]
        [Required]
        public DateTime bookingDate { get; set; } = DateTime.Now;

        [Column("booking_time", TypeName = "time")]
        [Required]
        public TimeSpan bookingTime { get; set; }

    }
}
