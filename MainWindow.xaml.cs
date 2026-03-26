using librarius_cwa.Data;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using librarius_cwa.Data;
using System.IO;
using System.Net.Http;
using System.Windows;
using System.Windows.Media.Imaging;
using librarius_cwa.Data;
using librarius_cwa.Views;
using System.Windows;

namespace librarius_cwa
{
    public partial class MainWindow : Window
    {
        private readonly AppDbContext _db;
        private bool _isSunset = false;

        public MainWindow(AppDbContext db)
        {
            _db = db;
            InitializeComponent();
            MainFrame.Navigate(new BooksPage(_db));
        }

        private void BtnBooks_Click(object sender, RoutedEventArgs e)
            => MainFrame.Navigate(new BooksPage(_db));

        private void BtnCustomers_Click(object sender, RoutedEventArgs e)
            => MainFrame.Navigate(new CustomersPage(_db));

        private void BtnReports_Click(object sender, RoutedEventArgs e)
            => MainFrame.Navigate(new ReportsPage(_db));

        private void BtnTheme_Click(object sender, RoutedEventArgs e)
        {
            _isSunset = !_isSunset;

            var dict = new ResourceDictionary
            {
                Source = new Uri(_isSunset
                    ? "Themes/SunsetTheme.xaml"
                    : "Themes/LightTheme.xaml",
                    UriKind.Relative)
            };

            Application.Current.Resources.MergedDictionaries[0] = dict;
            BtnTheme.Content = _isSunset ? "Light" : "Sunset";
        }
    }
}