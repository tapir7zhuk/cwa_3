using librarius_cwa.Data;
using librarius_cwa.Models;
using Microsoft.EntityFrameworkCore;
using System.IO;
using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;

namespace librarius_cwa.Views
{
    public partial class BooksPage : Page
    {
        private readonly AppDbContext _db;
        private List<Book> _allBooks = new();
        private Book? _editingBook = null; // null = додавання, not null = редагування
        private Dictionary<string, BitmapImage> _imageCache => App.ImageCache;
        public BooksPage(AppDbContext db)
        {
            _db = db;
            InitializeComponent();
            LoadBooks();
        }

        private async void LoadBooks()
        {
            _allBooks = await _db.Books.ToListAsync();
            ApplySearch();
        }

        private void ApplySearch()
        {
            var query = TxtSearch.Text.ToLower();
            BooksListBox.ItemsSource = string.IsNullOrWhiteSpace(query)
                ? _allBooks
                : _allBooks.Where(b =>
                    b.Name.ToLower().Contains(query) ||
                    b.Author.ToLower().Contains(query) ||
                    (b.ISBN ?? "").ToLower().Contains(query)).ToList();
        }

        private void TxtSearch_TextChanged(object sender, TextChangedEventArgs e)
            => ApplySearch();

        private async void BooksListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (BooksListBox.SelectedItem is not Book book) return;

            ShowDetails(book);
        }

        private CancellationTokenSource? _imageCts;

        private async void ShowDetails(Book book)
        {
            DetailsPanel.Visibility = Visibility.Visible;
            FormPanel.Visibility = Visibility.Collapsed;

            TxtName.Text = book.Name;
            TxtAuthor.Text = book.Author;
            TxtISBN.Text = book.ISBN ?? "—";
            TxtYear.Text = book.Year > 0 ? book.Year.ToString() : "—";
            TxtTotal.Text = book.TotalCopies.ToString();
            TxtAvailable.Text = book.AvailableCopies.ToString();

            _imageCts?.Cancel();
            _imageCts = new CancellationTokenSource();
            var token = _imageCts.Token;

            BookImage.Source = null;

            if (!string.IsNullOrWhiteSpace(book.ImageUrl))
            {
                try
                {
                    // Затримка 200мс — якщо за цей час обрали іншу книгу, скасовуємо
                    await Task.Delay(200, token);
                    if (token.IsCancellationRequested) return;

                    // Перевіряємо кеш
                    if (App.ImageCache.TryGetValue(book.ImageUrl, out var cached))
                    {
                        BookImage.Source = cached;
                        return;
                    }

                    using var client = new HttpClient();
                    client.Timeout = TimeSpan.FromSeconds(10);
                    client.DefaultRequestHeaders.Add("User-Agent", "Mozilla/5.0");

                    var bytes = await client.GetByteArrayAsync(book.ImageUrl, token);
                    if (token.IsCancellationRequested) return;

                    using var ms = new MemoryStream(bytes);
                    var bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.StreamSource = ms;
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.EndInit();
                    bitmap.Freeze();

                    if (!token.IsCancellationRequested)
                    {
                        App.ImageCache[book.ImageUrl] = bitmap;
                        BookImage.Source = bitmap;
                    }
                }
                catch { }
            }
        }

        private void ShowForm(Book? book = null)
        {
            _editingBook = book;
            DetailsPanel.Visibility = Visibility.Collapsed;
            FormPanel.Visibility = Visibility.Visible;

            if (book == null)
            {
                TxtFormTitle.Text = "Додати книгу";
                FormName.Text = FormAuthor.Text = FormISBN.Text =
                FormYear.Text = FormImageUrl.Text = "";
                FormCopies.Text = "1";
            }
            else
            {
                TxtFormTitle.Text = "Редагувати книгу";
                FormName.Text = book.Name;
                FormAuthor.Text = book.Author;
                FormISBN.Text = book.ISBN ?? "";
                FormYear.Text = book.Year > 0 ? book.Year.ToString() : "";
                FormCopies.Text = book.TotalCopies.ToString();
                FormImageUrl.Text = book.ImageUrl ?? "";
            }
        }

        private void BtnAdd_Click(object sender, RoutedEventArgs e)
            => ShowForm();

        private void BtnEdit_Click(object sender, RoutedEventArgs e)
        {
            if (BooksListBox.SelectedItem is not Book book)
            {
                MessageBox.Show("Оберіть книгу для редагування.");
                return;
            }
            ShowForm(book);
        }

        private async void BtnDelete_Click(object sender, RoutedEventArgs e)
        {
            if (BooksListBox.SelectedItem is not Book book)
            {
                MessageBox.Show("Оберіть книгу для видалення.");
                return;
            }

            var result = MessageBox.Show(
                $"Видалити книгу \"{book.Name}\"?",
                "Підтвердження",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                _db.Books.Remove(book);
                await _db.SaveChangesAsync();
                DetailsPanel.Visibility = Visibility.Visible;
                FormPanel.Visibility = Visibility.Collapsed;
                TxtName.Text = TxtAuthor.Text = TxtISBN.Text =
                TxtYear.Text = TxtTotal.Text = TxtAvailable.Text = "";
                BookImage.Source = null;
                LoadBooks();
            }
        }

        private async void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(FormName.Text) ||
                string.IsNullOrWhiteSpace(FormAuthor.Text))
            {
                MessageBox.Show("Назва та автор обов'язкові.");
                return;
            }

            if (!int.TryParse(FormCopies.Text, out int copies) || copies < 1)
            {
                MessageBox.Show("Кількість екземплярів має бути числом більше 0.");
                return;
            }

            int.TryParse(FormYear.Text, out int year);

            if (_editingBook == null)
            {
                // Додавання
                var book = new Book
                {
                    Name = FormName.Text.Trim(),
                    Author = FormAuthor.Text.Trim(),
                    ISBN = string.IsNullOrWhiteSpace(FormISBN.Text) ? null : FormISBN.Text.Trim(),
                    Year = year,
                    TotalCopies = copies,
                    AvailableCopies = copies,
                    ImageUrl = string.IsNullOrWhiteSpace(FormImageUrl.Text) ? null : FormImageUrl.Text.Trim()
                };
                _db.Books.Add(book);
            }
            else
            {
                // Редагування
                int diff = copies - _editingBook.TotalCopies;
                _editingBook.Name = FormName.Text.Trim();
                _editingBook.Author = FormAuthor.Text.Trim();
                _editingBook.ISBN = string.IsNullOrWhiteSpace(FormISBN.Text) ? null : FormISBN.Text.Trim();
                _editingBook.Year = year;
                _editingBook.TotalCopies = copies;
                _editingBook.AvailableCopies = Math.Max(0, _editingBook.AvailableCopies + diff);
                _editingBook.ImageUrl = string.IsNullOrWhiteSpace(FormImageUrl.Text) ? null : FormImageUrl.Text.Trim();
                _db.Books.Update(_editingBook);
            }

            await _db.SaveChangesAsync();
            LoadBooks();
            DetailsPanel.Visibility = Visibility.Visible;
            FormPanel.Visibility = Visibility.Collapsed;
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            FormPanel.Visibility = Visibility.Collapsed;
            DetailsPanel.Visibility = Visibility.Visible;
        }
    }
}