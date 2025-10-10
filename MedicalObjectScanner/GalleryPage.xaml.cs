using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using Microsoft.Maui.Controls;

namespace MedicalObjectScanner
{
    public partial class GalleryPage : ContentPage
    {
        private ObservableCollection<MedicalProductData> products;

        public GalleryPage()
        {
            InitializeComponent();
            LoadProducts();

            if (!Resources.ContainsKey("FavoriteTextConverter"))
                Resources.Add("FavoriteTextConverter", new FavoriteTextConverter());

            if (!Resources.ContainsKey("FavoriteColorConverter"))
                Resources.Add("FavoriteColorConverter", new FavoriteColorConverter());

            WebViewControl.Source = "https://go-upc.com/";

            WebViewControl.Navigated += async (s, e) =>
            {
                string js = @"
                let infoBox = document.querySelector('.alert.alert-info');
                if (infoBox) {
                    infoBox.style.display = 'none';
                }

                let navId = document.getElementById('mobile-nav');
                  if (navId) {
                  navId.style.display = 'none';
                }
            ";

                try
                {
                    await WebViewControl.EvaluateJavaScriptAsync(js);
                }
                catch (Exception ex)
                {
                    await DisplayAlert("Fehler beim Ausblenden", ex.Message, "OK");
                }
            };

        }

        private async void LoadProducts()
        {
            var loadedProducts = await ProductStorage.LoadAsync();
            products = new ObservableCollection<MedicalProductData>(loadedProducts);
            SortProducts(); // 🔥 SORTIERUNG DIREKT HIER
            ProductsListView.ItemsSource = products;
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

                // WebView aktualisieren
                string gtin = selected.GTIN;
                string searchUrl = $"https://go-upc.com/search?q={gtin}";
                WebViewControl.Source = searchUrl;

                ProductsListView.SelectedItem = null;
            }
        }

        private void SortProducts()
        {
            var sorted = products
                .OrderByDescending(p => p.IsFavorite) // true (1) zuerst
                .ThenByDescending(p => p.ScannedAt)   // neueste zuerst
                .ToList();

            products.Clear();
            foreach (var item in sorted)
                products.Add(item);
        }


        private async void OnDeleteSwipeItemInvoked(object sender, EventArgs e)
        {
            if (sender is SwipeItemView swipeItemView && swipeItemView.BindingContext is MedicalProductData productToDelete)
            {
                bool confirm = await DisplayAlert("Löschen", $"Produkt mit GTIN {productToDelete.GTIN} wirklich löschen?", "Ja", "Nein");
                if (confirm)
                {
                    products.Remove(productToDelete);
                    await ProductStorage.SaveAsync(products.ToList());
                }
            }
        }

        private async void OnFavoriteSwipeItemInvoked(object sender, EventArgs e)
        {
            if (sender is SwipeItemView swipeItemView && swipeItemView.BindingContext is MedicalProductData product)
            {
                product.IsFavorite = !product.IsFavorite;
                SortProducts();
                await ProductStorage.SaveAsync(products.ToList());
            }
        }

    }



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


    // ✅ Converter für Text des Favoriten-Buttons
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

    // ✅ Converter für Hintergrundfarbe des Favoriten-Buttons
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
