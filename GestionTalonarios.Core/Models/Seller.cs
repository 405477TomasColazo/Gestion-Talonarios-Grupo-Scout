using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GestionTalonarios.Core.Models
{
    public class Seller
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Section { get; set; }
        
        [Column("family_type")]
        public int? FamilyType { get; set; }
    }
}
