using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;

namespace MedicalObjectScanner
{
    public partial class GalleryPage : ContentPage
    {
        private ObservableCollection<MedicalProductData> products;

        public GalleryPage()
        {
            InitializeComponent();

            // ✅ Converter registrieren
            if (!Resources.ContainsKey("FavoriteTextConverter"))
                Resources.Add("FavoriteTextConverter", new FavoriteTextConverter());

            if (!Resources.ContainsKey("FavoriteColorConverter"))
                Resources.Add("FavoriteColorConverter", new FavoriteColorConverter());

           

            // ✅ Produkte laden
            LoadProducts();
        }

        // ✅ LoadProducts Methode
        private async void LoadProducts()
        {
            try
            {
                System.Diagnostics.Debug.WriteLine("📦 Loading products...");

                var loadedProducts = await ProductStorage.LoadAsync();

                System.Diagnostics.Debug.WriteLine($"✅ Loaded {loadedProducts.Count} products");

                products = new ObservableCollection<MedicalProductData>(loadedProducts);
                ProductsListView.ItemsSource = products;

                SortProducts();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"❌ Error loading products: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"Stack: {ex.StackTrace}");

                // Leere Liste anzeigen statt abzustürzen
                products = new ObservableCollection<MedicalProductData>();
                ProductsListView.ItemsSource = products;

                await DisplayAlert("Fehler",
                    "Produkte konnten nicht geladen werden: " + ex.Message,
                    "OK");
            }
        }

        private async void ProductsListView_ItemSelected(object sender, SelectedItemChangedEventArgs e)
        {
            if (e.SelectedItem is MedicalProductData selected)
            {
                string details =
                    $"Name: {selected.ProductName ?? "Unbekannt"}\n" +
                    $"GTIN: {selected.GTIN}\n" +
                    $"LOT: {selected.LotNumber}\n" +
                    $"EXP: {selected.ExpiryDate}\n" +
                    $"Serial: {selected.SerialNumber}";

                // ✅ Mehrere Optionen anbieten
                string action = await DisplayActionSheet(
                    "Produktdetails",
                    "Abbrechen",
                    null,
                    "Kopieren",
                    "Umbenennen",
                    "Bild hinzufügen"
                );

                switch (action)
                {
                    case "Kopieren":
                        await Clipboard.SetTextAsync(details);
                        await DisplayAlert("Kopiert", "Die Produktdaten wurden in die Zwischenablage kopiert.", "OK");
                        break;

                    case "Umbenennen":
                        await RenameProduct(selected);
                        break;

                    case "Bild hinzufügen":
                        await AddProductImage(selected);
                        break;
                }

            }
        }

        // ✅ NEU: Produkt umbenennen
        private async Task RenameProduct(MedicalProductData product)
        {
            try
            {
                string currentName = product.ProductName ?? "Unbekannt";

                string newName = await DisplayPromptAsync(
                    "Produkt umbenennen",
                    "Neuer Produktname:",
                    initialValue: currentName,
                    maxLength: 100,
                    keyboard: Keyboard.Text
                );

                if (!string.IsNullOrWhiteSpace(newName) && newName != currentName)
                {
                    product.ProductName = newName;

                    // UI aktualisieren
                    var index = products.IndexOf(product);
                    if (index >= 0)
                    {
                        products[index] = product;
                    }

                    // Speichern
                    await ProductStorage.SaveAsync(products.ToList());

                    await DisplayAlert("Erfolg", $"Produkt wurde umbenannt in:\n{newName}", "OK");

                    System.Diagnostics.Debug.WriteLine($"✅ Renamed product to: {newName}");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"❌ Rename Error: {ex.Message}");
                await DisplayAlert("Fehler", "Umbenennen fehlgeschlagen: " + ex.Message, "OK");
            }
        }

        // ✅ NEU: Produktbild hinzufügen
        private async Task AddProductImage(MedicalProductData product)
        {
            try
            {
                string action = await DisplayActionSheet(
                    "Bild hinzufügen",
                    "Abbrechen",
                    null,
                    "📷 Foto aufnehmen",
                    "🖼️ Aus Galerie wählen",
                    "🔗 URL eingeben"
                );

                string imageSource = null;

                switch (action)
                {
                    case "📷 Foto aufnehmen":
                        imageSource = await TakePhoto();
                        break;

                    case "🖼️ Aus Galerie wählen":
                        imageSource = await PickPhoto();
                        break;

                    case "🔗 URL eingeben":
                        imageSource = await PromptImageUrl();
                        break;
                }

                if (!string.IsNullOrWhiteSpace(imageSource))
                {
                    product.ImageUrl = imageSource;

                    // UI aktualisieren
                    var index = products.IndexOf(product);
                    if (index >= 0)
                    {
                        products[index] = product;
                    }

                    // Speichern
                    await ProductStorage.SaveAsync(products.ToList());

                    await DisplayAlert("Erfolg", "Produktbild wurde aktualisiert!", "OK");

                    System.Diagnostics.Debug.WriteLine($"✅ Updated image: {imageSource}");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"❌ Add Image Error: {ex.Message}");
                await DisplayAlert("Fehler", "Bild konnte nicht hinzugefügt werden: " + ex.Message, "OK");
            }
        }

        // ✅ Foto aufnehmen
        private async Task<string> TakePhoto()
        {
            try
            {
                if (MediaPicker.Default.IsCaptureSupported)
                {
                    var photo = await MediaPicker.Default.CapturePhotoAsync();

                    if (photo != null)
                    {
                        // Foto in lokalen App-Ordner speichern
                        var localFilePath = Path.Combine(FileSystem.AppDataDirectory, photo.FileName);

                        using (var stream = await photo.OpenReadAsync())
                        using (var newStream = File.OpenWrite(localFilePath))
                        {
                            await stream.CopyToAsync(newStream);
                        }

                        System.Diagnostics.Debug.WriteLine($"✅ Photo saved to: {localFilePath}");
                        return localFilePath;
                    }
                }
                else
                {
                    await DisplayAlert("Nicht unterstützt", "Kamera ist auf diesem Gerät nicht verfügbar.", "OK");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"❌ Camera Error: {ex.Message}");
                await DisplayAlert("Fehler", "Kamera konnte nicht geöffnet werden: " + ex.Message, "OK");
            }

            return null;
        }

        // ✅ Foto aus Galerie wählen
        private async Task<string> PickPhoto()
        {
            try
            {
                var photo = await MediaPicker.Default.PickPhotoAsync();

                if (photo != null)
                {
                    // Foto in lokalen App-Ordner speichern
                    var localFilePath = Path.Combine(FileSystem.AppDataDirectory, photo.FileName);

                    using (var stream = await photo.OpenReadAsync())
                    using (var newStream = File.OpenWrite(localFilePath))
                    {
                        await stream.CopyToAsync(newStream);
                    }

                    System.Diagnostics.Debug.WriteLine($"✅ Photo picked: {localFilePath}");
                    return localFilePath;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"❌ Pick Photo Error: {ex.Message}");
                await DisplayAlert("Fehler", "Foto konnte nicht ausgewählt werden: " + ex.Message, "OK");
            }

            return null;
        }

        // ✅ Bild-URL eingeben
        private async Task<string> PromptImageUrl()
        {
            try
            {
                string imageUrl = await DisplayPromptAsync(
                    "Bild-URL eingeben",
                    "URL des Produktbildes:",
                    placeholder: "https://example.com/image.jpg",
                    keyboard: Keyboard.Url
                );

                if (!string.IsNullOrWhiteSpace(imageUrl))
                {
                    // Validierung ob URL gültig ist
                    if (Uri.TryCreate(imageUrl, UriKind.Absolute, out _))
                    {
                        return imageUrl;
                    }
                    else
                    {
                        await DisplayAlert("Ungültige URL", "Bitte geben Sie eine gültige URL ein.", "OK");
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"❌ URL Input Error: {ex.Message}");
            }

            return null;
        }

        private void SortProducts()
        {
            var sorted = products
                .OrderByDescending(p => p.IsFavorite)
                .ThenByDescending(p => p.ScannedAt)
                .ToList();

            products.Clear();
            foreach (var item in sorted)
                products.Add(item);
        }

        private async void OnDeleteSwipeItemInvoked(object sender, EventArgs e)
        {
            try
            {
                if (sender is SwipeItemView swipeItemView && swipeItemView.BindingContext is MedicalProductData productToDelete)
                {
                    bool confirm = await DisplayAlert("Löschen",
                        $"Produkt mit GTIN {productToDelete.GTIN} wirklich löschen?",
                        "Ja", "Nein");

                    if (confirm)
                    {
                        // ✅ Zuerst aus der UI-Liste entfernen
                        products.Remove(productToDelete);

                        // ✅ Dann auf dem Main Thread speichern
                        await MainThread.InvokeOnMainThreadAsync(async () =>
                        {
                            try
                            {
                                await ProductStorage.SaveAsync(products.ToList());
                                await DisplayAlert("Gelöscht", "Produkt wurde erfolgreich gelöscht.", "OK");
                            }
                            catch (Exception ex)
                            {
                                System.Diagnostics.Debug.WriteLine($"❌ Save Error: {ex.Message}");

                                // ✅ Bei Fehler wieder zur Liste hinzufügen
                                products.Add(productToDelete);
                                SortProducts();

                                await DisplayAlert("Fehler",
                                    "Produkt konnte nicht gelöscht werden: " + ex.Message,
                                    "OK");
                            }
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"❌ Delete Error: {ex.Message}");
                await DisplayAlert("Fehler", "Beim Löschen ist ein Fehler aufgetreten: " + ex.Message, "OK");
            }
        }

        private async void OnFavoriteSwipeItemInvoked(object sender, EventArgs e)
        {
            try
            {
                if (sender is SwipeItemView swipeItemView && swipeItemView.BindingContext is MedicalProductData product)
                {
                    // Zustand umschalten
                    product.IsFavorite = !product.IsFavorite;

                    // UI sofort aktualisieren
                    SortProducts();

                    // Im Hintergrund speichern
                    await MainThread.InvokeOnMainThreadAsync(async () =>
                    {
                        try
                        {
                            await ProductStorage.SaveAsync(products.ToList());
                        }
                        catch (Exception ex)
                        {
                            System.Diagnostics.Debug.WriteLine($"❌ Save Favorite Error: {ex.Message}");

                            // Bei Fehler Zustand zurücksetzen
                            product.IsFavorite = !product.IsFavorite;
                            SortProducts();

                            await DisplayAlert("Fehler",
                                "Favorit konnte nicht gespeichert werden.",
                                "OK");
                        }
                    });
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"❌ Favorite Toggle Error: {ex.Message}");
                await DisplayAlert("Fehler", "Beim Favorisieren ist ein Fehler aufgetreten.", "OK");
            }
        }
    } // ✅ DIESE KLAMMER WAR FEHLEND - Schließt GalleryPage Klasse

    // ✅ Converter Klassen
    public class StarTextConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return (bool)value ? "⭐" : string.Empty;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class FavoriteTextConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return (bool)value ? "Entfernen ❌" : "Favorit ⭐";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    public class FavoriteColorConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return (bool)value ? Colors.Gray : Colors.Gold;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}