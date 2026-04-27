using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace APIWorkKurs.Models
{
    [Table("tables")]
    public class Tables
    {
        [Key]
        [Column("id")]
        public Int32 tableId { get; set; }

        [Column("Номер столика")]
        [Required]
        public Int32 numberTable { get; set; }

        

    }
}
