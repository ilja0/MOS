using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MedicalObjectScanner
{
    public class MedicalProductData
    {
        public string GTIN { get; set; }
        public string ExpiryDate { get; set; }
        public string LotNumber { get; set; }
        public string SerialNumber { get; set; }

        public DateTime ScannedAt { get; set; } = DateTime.Now;

        public bool IsFavorite { get; set; } = false;

        public override string ToString()
        {
            return $"GTIN: {GTIN}, Serial: {SerialNumber}";
        }

        public string SerialDisplay =>
    string.IsNullOrWhiteSpace(SerialNumber)
        ? "Keine Seriennummer vorhanden"
        : $"Seriennummer: {SerialNumber}";



        public string StarDisplay => IsFavorite ? "⭐" : "";


    }


}
