using System;
using System.Windows.Forms;

namespace GrocerySystem
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();
            DatabaseHelper.InitializeDatabase();

            // فحص الترخيص قبل فتح شاشة تسجيل الدخول
            var license = LicenseManager.LoadCurrentLicense();
            if (license.IsExpired)
            {
                using var licForm = new LicenseForm(true);
                if (licForm.ShowDialog() != DialogResult.OK)
                    return;
            }

            while (true)
            {
                using var login = new LoginForm();
                if (login.ShowDialog() != DialogResult.OK)
                    break;

                var mainForm = new Form1();
                Application.Run(mainForm);

                if (!mainForm.LoggedOut)
                    break;
            }
        }
    }
}