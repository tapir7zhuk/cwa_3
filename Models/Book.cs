using Microsoft.EntityFrameworkCore.Migrations;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace librarius_cwa.Models
{
    public class Book
    {
        public int Id { get; set; }

        [Required]
        public string Name { get; set; } = string.Empty;

        [Required]
        public string Author { get; set; } = string.Empty;

        [RegularExpression(@"^\d{3}-\d{10}$",
            ErrorMessage = "ISBN має бути у форматі XXX-XXXXXXXXXX")]
        public string? ISBN { get; set; }

        public int Year { get; set; }

        public int TotalCopies { get; set; } = 1;
        public int AvailableCopies { get; set; } = 1;

        // Обчислюване — не зберігається в БД
        public bool IsAvailable => AvailableCopies > 0;

        public string? ImageUrl { get; set; }

        public ICollection<CustomerCardItem> CardItems { get; set; } = new List<CustomerCardItem>();
    }
}
