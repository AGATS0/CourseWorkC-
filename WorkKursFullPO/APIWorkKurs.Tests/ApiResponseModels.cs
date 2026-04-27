using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace APIWorkKurs.Tests
{
    public class SendCodeResponse
    {
        public string message { get; set; } = string.Empty;
        public string debugCode { get; set; } = string.Empty;
    }

    public class VerifyCodeResponse
    {
        public bool success { get; set; }
        public int clientId { get; set; }
        public string role { get; set; } = string.Empty;
        public string message { get; set; } = string.Empty;
    }

    public class ErrorResponse
    {
        public string message { get; set; } = string.Empty;
        public string error { get; set; } = string.Empty;
    }

    public class AvailableTablesResponse
    {
        public string date { get; set; } = string.Empty;
        public string time { get; set; } = string.Empty;
        public List<TableInfo> availableTables { get; set; } = new();
    }

    public class TableInfo
    {
        public int tableId { get; set; }
        public int numberTable { get; set; }
        public bool isAvailable { get; set; }
    }

    public class CreateBookingResponse
    {
        public bool success { get; set; }
        public string message { get; set; } = string.Empty;
        public BookingDetails? details { get; set; }
    }

    public class BookingDetails
    {
        public string client { get; set; } = string.Empty;
        public string clientPhone { get; set; } = string.Empty;
        public int table { get; set; }
        public string date { get; set; } = string.Empty;
        public string time { get; set; } = string.Empty;
    }
}
