using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WorkKurs.Models
{
    [Table("clients")]
    public class Clients
    {
        [Key]
        [Column("idclient")]
        public Int32 clientId { get; set; }

        [Column("ФИО")]
        [MaxLength(150)]
        [Required]
        public String clientFIO { get; set; }

        [Column("Номер телефона")]
        [MaxLength(15)]
        [Required]
        public String phone { get; set; }

        [Column("Почта")]
        [MaxLength(100)]
        [Required]
        public String email { get; set; }

    }
}
