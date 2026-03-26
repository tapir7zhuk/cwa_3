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
// CustomersPage.xaml.cs
using librarius_cwa.Data;
using librarius_cwa.Models;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Windows;
using System.Windows.Controls;

namespace librarius_cwa.Views
{
    public partial class CustomersPage : Page
    {
        private readonly AppDbContext _db;
        private List<CustomerCard> _allCustomers = new();
        private CustomerCard? _selectedCustomer = null;
        private CustomerCard? _editingCustomer = null;

        public CustomersPage(AppDbContext db)
        {
            _db = db;
            InitializeComponent();
            LoadCustomers();
        }

        private async void LoadCustomers()
        {
            _allCustomers = await _db.CustomerCards
                .Include(c => c.CardItems)
                .ThenInclude(i => i.Book)
                .ToListAsync();
            ApplySearch();
        }

        private void ApplySearch()
        {
            var query = TxtSearch.Text.ToLower();
            CustomersListBox.ItemsSource = string.IsNullOrWhiteSpace(query)
                ? _allCustomers
                : _allCustomers.Where(c =>
                    c.FullName.ToLower().Contains(query) ||
                    (c.Phone ?? "").ToLower().Contains(query) ||
                    (c.Email ?? "").ToLower().Contains(query)).ToList();
        }

        private void TxtSearch_TextChanged(object sender, TextChangedEventArgs e)
            => ApplySearch();

        private void CustomersListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (CustomersListBox.SelectedItem is not CustomerCard customer) return;
            _selectedCustomer = customer;
            ShowDetails(customer);
        }

        private void ShowDetails(CustomerCard customer)
        {
            DetailsPanel.Visibility = Visibility.Visible;
            FormPanel.Visibility = Visibility.Collapsed;
            IssuePanel.Visibility = Visibility.Collapsed;

            TxtName.Text = customer.FullName;
            TxtPhone.Text = customer.Phone ?? "—";
            TxtEmail.Text = customer.Email ?? "—";
            TxtRegistered.Text = customer.RegisteredAt.ToLocalTime().ToString("dd.MM.yyyy");
            TxtLastVisit.Text = customer.LastVisitAt.HasValue
                ? customer.LastVisitAt.Value.ToLocalTime().ToString("dd.MM.yyyy")
                : "—";

            // Книги що зараз на руках
            ActiveBooksControl.ItemsSource = customer.CardItems
                .Where(i => !i.IsReturned).ToList();
        }

        private void ShowForm(CustomerCard? customer = null)
        {
            _editingCustomer = customer;
            DetailsPanel.Visibility = Visibility.Collapsed;
            FormPanel.Visibility = Visibility.Visible;
            IssuePanel.Visibility = Visibility.Collapsed;
            TxtFormError.Visibility = Visibility.Collapsed;

            if (customer == null)
            {
                TxtFormTitle.Text = "Додати клієнта";
                FormName.Text = FormPhone.Text = FormEmail.Text = "";
            }
            else
            {
                TxtFormTitle.Text = "Редагувати клієнта";
                FormName.Text = customer.FullName;
                FormPhone.Text = customer.Phone ?? "";
                FormEmail.Text = customer.Email ?? "";
            }
        }

        private void BtnAdd_Click(object sender, RoutedEventArgs e)
            => ShowForm();

        private void BtnEdit_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedCustomer == null)
            {
                MessageBox.Show("Оберіть клієнта для редагування.");
                return;
            }
            ShowForm(_selectedCustomer);
        }

        private async void BtnDelete_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedCustomer == null)
            {
                MessageBox.Show("Оберіть клієнта для видалення.");
                return;
            }

            var result = MessageBox.Show(
                $"Видалити клієнта \"{_selectedCustomer.FullName}\"?",
                "Підтвердження",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                _db.CustomerCards.Remove(_selectedCustomer);
                await _db.SaveChangesAsync();
                _selectedCustomer = null;
                DetailsPanel.Visibility = Visibility.Visible;
                TxtName.Text = TxtPhone.Text = TxtEmail.Text =
                TxtRegistered.Text = TxtLastVisit.Text = "";
                ActiveBooksControl.ItemsSource = null;
                LoadCustomers();
            }
        }

        private async void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            TxtFormError.Visibility = Visibility.Collapsed;

            if (string.IsNullOrWhiteSpace(FormName.Text))
            {
                TxtFormError.Text = "ПІБ обов'язкове.";
                TxtFormError.Visibility = Visibility.Visible;
                return;
            }

            var phone = string.IsNullOrWhiteSpace(FormPhone.Text) ? null : FormPhone.Text.Trim();
            var email = string.IsNullOrWhiteSpace(FormEmail.Text) ? null : FormEmail.Text.Trim();

            if (phone == null && email == null)
            {
                TxtFormError.Text = "Вкажіть хоча б телефон або email.";
                TxtFormError.Visibility = Visibility.Visible;
                return;
            }

            if (phone != null && !System.Text.RegularExpressions.Regex.IsMatch(phone, @"^\+380\d{9}$"))
            {
                TxtFormError.Text = "Телефон має бути у форматі +380XXXXXXXXX.";
                TxtFormError.Visibility = Visibility.Visible;
                return;
            }

            if (email != null && !new EmailAddressAttribute().IsValid(email))
            {
                TxtFormError.Text = "Невірний формат email.";
                TxtFormError.Visibility = Visibility.Visible;
                return;
            }

            if (_editingCustomer == null)
            {
                var card = new CustomerCard
                {
                    FullName = FormName.Text.Trim(),
                    Phone = phone,
                    Email = email,
                    RegisteredAt = DateTime.UtcNow
                };
                _db.CustomerCards.Add(card);
            }
            else
            {
                _editingCustomer.FullName = FormName.Text.Trim();
                _editingCustomer.Phone = phone;
                _editingCustomer.Email = email;
                _db.CustomerCards.Update(_editingCustomer);
            }

            await _db.SaveChangesAsync();
            LoadCustomers();
            DetailsPanel.Visibility = Visibility.Visible;
            FormPanel.Visibility = Visibility.Collapsed;
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            FormPanel.Visibility = Visibility.Collapsed;
            DetailsPanel.Visibility = Visibility.Visible;
        }

        private async void BtnIssue_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedCustomer == null) return;

            var availableBooks = await _db.Books
                .Where(b => b.AvailableCopies > 0)
                .ToListAsync();

            IssueBookCombo.ItemsSource = availableBooks;
            IssueReturnDate.SelectedDate = DateTime.Today.AddDays(14);

            DetailsPanel.Visibility = Visibility.Collapsed;
            IssuePanel.Visibility = Visibility.Visible;
        }

        private async void BtnIssueSave_Click(object sender, RoutedEventArgs e)
        {
            if (IssueBookCombo.SelectedItem is not Book book)
            {
                MessageBox.Show("Оберіть книгу.");
                return;
            }

            if (IssueReturnDate.SelectedDate == null)
            {
                MessageBox.Show("Вкажіть дату повернення.");
                return;
            }

            var item = new CustomerCardItem
            {
                CustomerCardId = _selectedCustomer!.Id,
                BookId = book.Id,
                TakenAt = DateTime.UtcNow,
                ReturnDue = IssueReturnDate.SelectedDate.Value.ToUniversalTime()
            };

            book.AvailableCopies--;
            _selectedCustomer.LastVisitAt = DateTime.UtcNow;

            _db.CustomerCardItems.Add(item);
            _db.Books.Update(book);
            _db.CustomerCards.Update(_selectedCustomer);
            await _db.SaveChangesAsync();

            LoadCustomers();
            IssuePanel.Visibility = Visibility.Collapsed;
            DetailsPanel.Visibility = Visibility.Visible;
        }

        private void BtnIssueCancel_Click(object sender, RoutedEventArgs e)
        {
            IssuePanel.Visibility = Visibility.Collapsed;
            DetailsPanel.Visibility = Visibility.Visible;
        }

        private async void BtnReturn_Click(object sender, RoutedEventArgs e)
        {
            if (sender is not Button btn || btn.Tag is not int itemId) return;

            var item = await _db.CustomerCardItems
                .Include(i => i.Book)
                .FirstOrDefaultAsync(i => i.Id == itemId);

            if (item == null) return;

            item.ReturnedAt = DateTime.UtcNow;
            item.Book.AvailableCopies++;
            _selectedCustomer!.LastVisitAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();

            // Оновлюємо дані клієнта
            _selectedCustomer = await _db.CustomerCards
                .Include(c => c.CardItems)
                .ThenInclude(i => i.Book)
                .FirstOrDefaultAsync(c => c.Id == _selectedCustomer!.Id);

            if (_selectedCustomer != null)
                ShowDetails(_selectedCustomer);

            LoadCustomers();
        }
    }
}
