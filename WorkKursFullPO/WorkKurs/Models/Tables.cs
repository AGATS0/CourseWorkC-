using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WorkKurs.Models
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
