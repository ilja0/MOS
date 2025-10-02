using Microsoft.Maui.ApplicationModel;
using System;
using Microsoft.Maui.Controls;
using MauiApp;

namespace MauiApp1
{
    public partial class MainPage : ContentPage
    {
        public MainPage()
        {
            InitializeComponent();
        }



        private async void CameraClicked(object? sender, EventArgs e)
        {
            try
            {
                // Kamera starten und Foto aufnehmen
                await Navigation.PushAsync(new BarCode());

                //if (photo == null)
                //    return;

                //// Optional: Foto lokal speichern (z.B. temporär)
                //var newFile = System.IO.Path.Combine(FileSystem.CacheDirectory, photo.FileName);
                //using (var stream = await photo.OpenReadAsync())
                //using (var newStream = System.IO.File.OpenWrite(newFile))
                //    await stream.CopyToAsync(newStream);

                //// Optional: Button-Text ändern oder Bild anzeigen
                //CameraBtn.Text = "Foto aufgenommen!";
                //MeinBild.Source = ImageSource.FromFile(newFile);

                //SemanticScreenReader.Announce("Foto aufgenommen");
            }
            catch (FeatureNotSupportedException)
            {
                await DisplayAlert("Fehler", "Kamera wird auf diesem Gerät nicht unterstützt", "OK");
            }
            catch (PermissionException)
            {
                await DisplayAlert("Fehler", "Keine Kamera-Berechtigung", "OK");
            }
            catch (Exception ex)
            {
                await DisplayAlert("Fehler", $"Unbekannter Fehler: {ex.Message}", "OK");
            }
        }
    }
}
