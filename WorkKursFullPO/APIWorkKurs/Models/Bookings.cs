using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace APIWorkKurs.Models
{
    [Table("bookings")]
    public class Bookings
    {
        [Key]
        [Column("id")]
        [Required]
        public int bookingId { get; set; }

        [Column("clients_id")]
        [Required]
        public int clientId { get; set; }

        [Column("tables_id")]
        [Required]
        public int tableId { get; set; }

        [Column("booking_date")]
        [Required]
        public DateTime BookingDate { get; set; } = DateTime.Now;

        [Column("booking_time", TypeName = "time")]
        [Required]
        public TimeSpan BookingTime { get; set; }

        [JsonIgnore]
        //[ValidateNever]
        [ForeignKey("clientId")]
        public virtual Clients? client { get; set; } 

        [JsonIgnore]
        //[ValidateNever]
        [ForeignKey("tableId")]
        public virtual Tables? table { get; set; } 
    }
}
