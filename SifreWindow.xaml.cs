using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace Biltek.MultiTool
{
    /// <summary>
    /// Interaction logic for Sifre.xaml
    /// </summary>
    public partial class SifreWindow : Window
    {
        private bool _isSyncing = false;
        private string pw = "Y/4a8LR2HtfZwFecaZBNPSMPZwOX11UL+0CvbvQa1AA=";
        private int wrongPWCount = 0;
        private int wrongPWMax = 3;
        public SifreWindow()
        {
            InitializeComponent();
            txtSifreGizli.Focus();
            Task.Run(async () =>
            {
                await ProgramHandler.CheckUpdate(() =>
                {
                    Dispatcher.Invoke(() =>
                    {
                        ProgramHandler.Update();
                    });
                });
            });
        }
        
        private void txtSifreGizli_PasswordChanged(object sender, RoutedEventArgs e)
        {
            if (_isSyncing) return;
            _isSyncing = true;
            txtSifre.Text = txtSifreGizli.Password;
            _isSyncing = false;
        }

        private void txtSifre_TextChanged(object sender, TextChangedEventArgs e)
        {
            if (_isSyncing) return;
            _isSyncing = true;
            txtSifreGizli.Password = txtSifre.Text;
            _isSyncing = false;
        }

        private void TogglePasswordButton_Checked(object sender, RoutedEventArgs e)
        {
            txtSifreGizli.Visibility = Visibility.Collapsed;
            txtSifre.Visibility = Visibility.Visible;
            txtSifre.Focus();
            txtSifre.CaretIndex = txtSifre.Text.Length;
        }

        private void TogglePasswordButton_Unchecked(object sender, RoutedEventArgs e)
        {
            txtSifre.Visibility = Visibility.Collapsed;
            txtSifreGizli.Visibility = Visibility.Visible;
            txtSifreGizli.Focus();
        }
        private void btnGiris_Click(object sender, RoutedEventArgs e)
        {
            string sifre = txtSifre.Text;
            if (!string.IsNullOrEmpty(sifre.Trim()))
            {
                string pwR = AesProtector.Decrypt(pw);
                if (pwR == sifre)
                {
                    MainWindow mainWindow = new MainWindow();
                    mainWindow.Show();
                    Close();
                }
                else
                {
                    wrongPWCount++;
                    int rem = wrongPWMax - wrongPWCount;
                    MessageBox.Show("Şifre yanlış!", "Şifre Hatalı", MessageBoxButton.OK, MessageBoxImage.Warning);
                    if(rem == 0)
                        ProgramHandler.DestroyItself(this);
                }
            }
            else
                MessageBox.Show("Lütfen bir şifre girin!", "Şifre Hatalı", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}
