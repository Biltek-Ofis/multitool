using System.Windows;
using System.Windows.Controls;

namespace Biltek.MultiTool
{
    /// <summary>
    /// Interaction logic for Sifre.xaml
    /// </summary>
    public partial class IndirelecekProgramlariSec : Window
    {
        public delegate void SaveButtonClickedHandler(RootObject rootObject);
        RootObject rootObject = null;
        SaveButtonClickedHandler onSave = null;
        public IndirelecekProgramlariSec(RootObject rootObject, SaveButtonClickedHandler onSave)
        {
            InitializeComponent();
            this.rootObject = rootObject;
            this.onSave = onSave;
            Init();
        }

        private void Init()
        {
            for (int i = 0; i < rootObject.Standart.Downloads.Items.Count; i++)
            {
                int index = i;
                var item = rootObject.Standart.Downloads.Items[index];

                CheckBox checkBox = new CheckBox();
                checkBox.Content = item.Name;
                checkBox.IsChecked = item.Download;

                checkBox.Checked += (s, e) =>
                {
                    rootObject.Standart.Downloads.Items[index].Download = true;
                };

                checkBox.Unchecked += (s, e) =>
                {
                    rootObject.Standart.Downloads.Items[index].Download = false;
                };

                stackPanelPrograms.Children.Add(checkBox);
            }
        }

        private void Kaydet_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
            onSave?.Invoke(rootObject);
        }
        private void Iptal_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}
