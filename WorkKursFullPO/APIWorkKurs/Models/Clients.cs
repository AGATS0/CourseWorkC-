using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace APIWorkKurs.Models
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
        public String clientFIO { get; set; } = string.Empty;

        [Column("Номер телефона")]
        [MaxLength(15)]
        [Required]
        public String phone { get; set; } = string.Empty;

        [Column("Почта")]
        [MaxLength(100)]
        [Required]
        public String email { get; set; } = string.Empty;
    }
}
