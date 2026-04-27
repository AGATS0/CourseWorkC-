using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;



namespace WorkKursGUI.Models
{
    public class Bookings
    {
        public int bookingId { get; set; }

        public int clientId { get; set; }

        public int tableId { get; set; }

        public DateTime BookingDate { get; set; } 
        public TimeSpan BookingTime { get; set; } 
       
    }
}
