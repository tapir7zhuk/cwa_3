using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
// ReportsPage.xaml.cs
using librarius_cwa.Data;
using librarius_cwa.Models;
using Microsoft.EntityFrameworkCore;
using System.Windows;
using System.Windows.Controls;

namespace librarius_cwa.Views
{
    // Допоміжні класи для відображення у таблицях
    public class OverdueItem
    {
        public CustomerCard CustomerCard { get; set; } = null!;
        public Book Book { get; set; } = null!;
        public DateTime ReturnDue { get; set; }
        public int DaysOverdue => (int)(DateTime.UtcNow - ReturnDue).TotalDays;
    }

    public class InactiveCustomer
    {
        public string FullName { get; set; } = "";
        public string? Phone { get; set; }
        public string? Email { get; set; }
        public string LastVisitDisplay { get; set; } = "";
    }

    public class TopReader
    {
        public int Rank { get; set; }
        public string FullName { get; set; } = "";
        public string? Phone { get; set; }
        public int Count { get; set; }
    }

    public partial class ReportsPage : Page
    {
        private readonly AppDbContext _db;

        public ReportsPage(AppDbContext db)
        {
            _db = db;
            InitializeComponent();
            LoadAll();
        }

        private async void LoadAll()
        {
            await LoadOverdue();
            await LoadInactive();
            await LoadTopReaders();
            await LoadStats();
        }

        private async Task LoadOverdue()
        {
            var items = await _db.CustomerCardItems
                .Include(i => i.CustomerCard)
                .Include(i => i.Book)
                .Where(i => !i.ReturnedAt.HasValue && i.ReturnDue < DateTime.UtcNow)
                .ToListAsync();

            OverdueGrid.ItemsSource = items.Select(i => new OverdueItem
            {
                CustomerCard = i.CustomerCard,
                Book = i.Book,
                ReturnDue = i.ReturnDue.ToLocalTime()
            }).ToList();
        }

        private async Task LoadInactive(int days = 90)
        {
            var cutoff = DateTime.UtcNow.AddDays(-days);
            var customers = await _db.CustomerCards
                .Where(c => c.LastVisitAt == null || c.LastVisitAt < cutoff)
                .ToListAsync();

            InactiveGrid.ItemsSource = customers.Select(c => new InactiveCustomer
            {
                FullName = c.FullName,
                Phone = c.Phone,
                Email = c.Email,
                LastVisitDisplay = c.LastVisitAt.HasValue
                    ? c.LastVisitAt.Value.ToLocalTime().ToString("dd.MM.yyyy")
                    : "Ніколи"
            }).ToList();
        }

        private async Task LoadTopReaders()
        {
            var yearAgo = DateTime.UtcNow.AddYears(-1);

            var results = await _db.CustomerCardItems
                .Include(i => i.CustomerCard)
                .Where(i => i.ReturnedAt.HasValue && i.TakenAt >= yearAgo)
                .GroupBy(i => i.CustomerCard)
                .Select(g => new { Card = g.Key, Count = g.Count() })
                .OrderByDescending(x => x.Count)
                .Take(10)
                .ToListAsync();

            TopReadersGrid.ItemsSource = results.Select((x, index) => new TopReader
            {
                Rank = index + 1,
                FullName = x.Card.FullName,
                Phone = x.Card.Phone,
                Count = x.Count
            }).ToList();
        }

        private async Task LoadStats()
        {
            var totalBooks = await _db.Books.SumAsync(b => b.TotalCopies);
            var availableBooks = await _db.Books.SumAsync(b => b.AvailableCopies);
            var issuedBooks = totalBooks - availableBooks;
            var totalCustomers = await _db.CustomerCards.CountAsync();

            TxtTotalBooks.Text = totalBooks.ToString();
            TxtAvailableBooks.Text = availableBooks.ToString();
            TxtIssuedBooks.Text = issuedBooks.ToString();
            TxtTotalCustomers.Text = totalCustomers.ToString();
        }

        private async void BtnRefreshInactive_Click(object sender, RoutedEventArgs e)
        {
            if (!int.TryParse(TxtInactiveDays.Text, out int days) || days < 1)
            {
                MessageBox.Show("Введіть коректну кількість днів.");
                return;
            }
            await LoadInactive(days);
        }
    }
}
