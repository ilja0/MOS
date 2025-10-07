using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MedicalObjectScanner
{
    public partial class ItemPage : ContentPage
    {
        // Wir verwenden hier direkt die MedicalProductData-Klasse von deiner ScannerPage.
        // Stelle sicher, dass sie public ist, damit wir von hier aus darauf zugreifen können.
        public ItemPage(ScannerPage.MedicalProductData productData)
        {
            InitializeComponent();

            // Fülle die Labels mit den übergebenen Daten
            GtinLabel.Text = productData.GTIN ?? "Nicht gefunden";
            ExpiryLabel.Text = productData.ExpiryDate ?? "Nicht gefunden";
            LotLabel.Text = productData.LotNumber ?? "Nicht gefunden";
            SerialLabel.Text = productData.SerialNumber ?? "Nicht gefunden";
        }

        private async void OnBackButtonClicked(object sender, EventArgs e)
        {
            // Gehe zur vorherigen Seite zurück (in diesem Fall die ScannerPage)
            await Navigation.PopAsync();
        }

        private async void OnSaveInfoClicked(object sender, EventArgs e)
        {
            await Navigation.PushAsync(new GalleryPage());
        }
    }
}