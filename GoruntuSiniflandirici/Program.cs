using System;
using System.Windows.Forms;

namespace GoruntuSiniflandirici
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            ApplicationConfiguration.Initialize();
            Application.Run(new AnaForm());
        }
    }
}
