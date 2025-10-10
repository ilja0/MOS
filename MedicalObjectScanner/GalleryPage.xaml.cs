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
                    $"GTIN: {selected.GTIN}\n" +
                    $"LOT: {selected.LotNumber}\n" +
                    $"EXP: {selected.ExpiryDate}\n" +
                    $"Serial: {selected.SerialNumber}";

                bool copy = await DisplayAlert("Produktdetails", details, "Copy", "OK");

                if (copy)
                {
                    await Clipboard.SetTextAsync(details);
                    await DisplayAlert("Kopiert", "Die Produktdaten wurden in die Zwischenablage kopiert.", "OK");
                }

                ProductsListView.SelectedItem = null;
            }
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