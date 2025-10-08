using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MedicalObjectScanner
{
    public partial class ItemPage : ContentPage
    {
        // Speichert die Produktdaten, die von der Scanner-Seite übergeben wurden.
        private MedicalProductData _productData;

        public ItemPage(MedicalProductData productData)
        {
            InitializeComponent();

            // Speichere die übergebenen Daten in einer privaten Variable
            _productData = productData;

            // Setze den BindingContext der Seite. Das ist nützlich, wenn du in XAML
            // direkt auf die Daten zugreifen willst, z.B. mit <Label Text="{Binding GTIN}" />
            this.BindingContext = _productData;


            // Alternativ kannst du die Labels auch direkt im Code füllen, wie du es hattest.
            // Beides funktioniert. Der BindingContext ist oft flexibler.
            // GtinLabel.Text = _productData.GTIN ?? "Nicht gefunden";
            // ExpiryLabel.Text = _productData.ExpiryDate ?? "Nicht gefunden";
            // LotLabel.Text = _productData.LotNumber ?? "Nicht gefunden";
            // SerialLabel.Text = _productData.SerialNumber ?? "Nicht gefunden";
        }

        private async void OnBackButtonClicked(object sender, EventArgs e)
        {
            // Gehe zur vorherigen Seite zurück (in diesem Fall die ScannerPage)
            await Navigation.PopAsync();
        }

        private async void OnSaveInfoClicked(object sender, EventArgs e)
        {
            // Hier könntest du die _productData speichern (z.B. in einer Datenbank)
            // bevor du zur nächsten Seite navigierst.

            // Zeige eine Bestätigung für den Benutzer
            await DisplayAlert("Gespeichert", "Die Produktinformationen wurden gespeichert.", "OK");

            // Navigiere zur GalleryPage
            await Navigation.PushAsync(new GalleryPage());
        }
    }
}