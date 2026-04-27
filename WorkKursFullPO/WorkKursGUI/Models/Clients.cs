using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;


namespace WorkKursGUI.Models
{
    public class Clients  
    {
        public int clientId { get; set; }

        public string clientFIO { get; set; } = string.Empty;

        public string phone { get; set; } = string.Empty;

        public string email { get; set; } = string.Empty;
    }
}
