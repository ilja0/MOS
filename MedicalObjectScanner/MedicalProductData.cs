using System;
using System.ComponentModel;

namespace MedicalObjectScanner
{
    public class MedicalProductData : INotifyPropertyChanged
    {
        public string GTIN { get; set; }
        public string ExpiryDate { get; set; }
        public string LotNumber { get; set; }
        public string SerialNumber { get; set; }

        public DateTime ScannedAt { get; set; } = DateTime.Now;

        public bool IsFavorite { get; set; } = false;

        // ✅ ProductName Property mit INotifyPropertyChanged
        private string _productName;
        public string ProductName
        {
            get => _productName;
            set
            {
                if (_productName != value)
                {
                    _productName = value;
                    OnPropertyChanged(nameof(ProductName));
                }
            }
        }

        // ✅ NEU: ImageUrl Property
        private string _imageUrl;
        public string ImageUrl
        {
            get => _imageUrl;
            set
            {
                if (_imageUrl != value)
                {
                    _imageUrl = value;
                    OnPropertyChanged(nameof(ImageUrl));
                }
            }
        }

        public override string ToString()
        {
            return $"GTIN: {GTIN}, Serial: {SerialNumber}";
        }

        public string SerialDisplay =>
            string.IsNullOrWhiteSpace(SerialNumber)
                ? "Keine Seriennummer vorhanden"
                : $"Seriennummer: {SerialNumber}";

        public string StarDisplay => IsFavorite ? "⭐" : "";

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}