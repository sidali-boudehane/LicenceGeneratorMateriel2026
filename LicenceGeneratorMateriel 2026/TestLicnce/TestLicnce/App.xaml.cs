using System;
using System.IO;
using System.Windows;

namespace TestLicnce
{
    public partial class App : Application
    {
        protected override void OnStartup(
            StartupEventArgs e)
        {
            base.OnStartup(e);

            try
            {
                string licenseFile =
                    Path.Combine(
                        AppDomain.CurrentDomain.BaseDirectory,
                        "LICENSE.lic");

                LicenseValidator validator =
                    new LicenseValidator();

                LicenseData license =
                    validator.Validate(
                        licenseFile);

                // Licence valide
                Console.WriteLine(
                    "Client : " +
                    license.Customer);

                Console.WriteLine(
                    "Type : " +
                    license.LicenseType);

                // Exemple de fonctionnalité
                if (validator.HasFeature(
                    license,
                    "REPORTS"))
                {
                    // Autoriser les rapports
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "Licence invalide",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);

                Shutdown();
            }
        }
    }
}