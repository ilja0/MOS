using Microsoft.Maui.Controls;
using System;
using System.Collections.Generic;
using MedicalObjectScanner;

namespace MedicalObjectScanner
{
    public partial class GalleryPage : ContentPage
    {
        public GalleryPage()
        {
            InitializeComponent();
            LoadProducts();
        }

        private async void LoadProducts()
        {
            var products = await ProductStorage.LoadAsync();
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
    }
}