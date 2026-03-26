using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.ComponentModel.DataAnnotations;

namespace librarius_cwa.Models
{
    public class CustomerCardItem
    {
        public int Id { get; set; }

        // FK → CustomerCard
        public int CustomerCardId { get; set; }
        public CustomerCard CustomerCard { get; set; } = null!;

        // FK → Book
        public int BookId { get; set; }
        public Book Book { get; set; } = null!;

        public DateTime TakenAt { get; set; } = DateTime.UtcNow;

        [Required]
        public DateTime ReturnDue { get; set; }

        // null = ще не повернуто
        public DateTime? ReturnedAt { get; set; }

        // Обчислювані властивості (не зберігаються в БД)
        public bool IsReturned => ReturnedAt.HasValue;
        public bool IsOverdue => !IsReturned && DateTime.UtcNow > ReturnDue;
    }
}
