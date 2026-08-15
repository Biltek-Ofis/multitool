using System;
using System.IO;
using System.Media;
using System.Reflection;
using System.Windows;
using System.Windows.Media;

namespace BiltekMultiTool
{
    /// <summary>
    /// Interaction logic for Imha.xaml
    /// </summary>
    public partial class Imha : Window
    {
        private SoundPlayer _soundPlayer;
        public Imha()
        {
            InitializeComponent();
            Left = SystemParameters.VirtualScreenLeft;
            Top = SystemParameters.VirtualScreenTop;
            Width = SystemParameters.VirtualScreenWidth;
            Height = SystemParameters.VirtualScreenHeight;
        }
        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            var center = new Point(Width / 2, Height / 2);
            Explosion.Explode(center, maxRadius: 500, particleCount: 120);

            PlayExplosionSound();

            var timer = new System.Windows.Threading.DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(1600)
            };
            timer.Tick += (s, args) => { timer.Stop(); Close(); };
            timer.Start();
        }
        private void PlayExplosionSound()
        {
            var stream = Properties.Resources.explosion;
            _soundPlayer = new SoundPlayer(stream);
            _soundPlayer.Play();
        }
    }
}
