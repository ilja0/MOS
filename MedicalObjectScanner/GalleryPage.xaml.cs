using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using MedicalObjectScanner;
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
        }

        private async void LoadProducts()
        {
            var loadedProducts = await ProductStorage.LoadAsync();
            products = new ObservableCollection<MedicalProductData>(loadedProducts);
            ProductsListView.ItemsSource = products;
        }

        private void ProductsListView_ItemSelected(object sender, SelectedItemChangedEventArgs e)
        {
            if (e.SelectedItem is MedicalProductData selected)
            {
                DisplayAlert("Produktdetails",
                    $"GTIN: {selected.GTIN}\n" +
                    $"LOT: {selected.LotNumber}\n" +
                    $"EXP: {selected.ExpiryDate}\n" +
                    $"Serial: {selected.SerialNumber}",
                    "OK");

                ((ListView)sender).SelectedItem = null;
            }
        }

        private async void OnDeleteSwipeItemInvoked(object sender, EventArgs e)
        {
            if (sender is SwipeItem swipeItem && swipeItem.BindingContext is MedicalProductData productToDelete)
            {
                bool confirm = await DisplayAlert("Löschen", $"Produkt mit GTIN {productToDelete.GTIN} wirklich löschen?", "Ja", "Nein");
                if (confirm)
                {
                    products.Remove(productToDelete);
                    await ProductStorage.SaveAsync(products.ToList());
                }
            }
        }
    }
}