using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.ComponentModel.DataAnnotations;

namespace librarius_cwa.Models
{
    public class CustomerCard
    {
        public int Id { get; set; }

        [Required]
        public string FullName { get; set; } = string.Empty;

        [RegularExpression(@"^\+380\d{9}$",
            ErrorMessage = "Телефон має бути у форматі +380XXXXXXXXX")]
        public string? Phone { get; set; }

        [EmailAddress(ErrorMessage = "Невірний формат email")]
        public string? Email { get; set; }

        public DateTime RegisteredAt { get; set; } = DateTime.UtcNow;

        public DateTime? LastVisitAt { get; set; }

        // Навігаційна властивість
        public ICollection<CustomerCardItem> CardItems { get; set; } = new List<CustomerCardItem>();
    }
}
