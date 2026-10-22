using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;

namespace BiltekMultiTool
{
    /// <summary>
    /// LogWindow.xaml etkileşim mantığı
    /// </summary>
    public partial class LogWindow : Window
    {
        public LogWindow(string log)
        {
            InitializeComponent();
            this.TxtLog.Text = log;
        }
    }
}
