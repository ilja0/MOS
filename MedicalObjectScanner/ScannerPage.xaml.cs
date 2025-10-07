using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;

namespace MedicalObjectScanner
{
    public partial class ScannerPage : ContentPage
    {
        public ScannerPage()
        {
            InitializeComponent();
            barcodeReader.Options = new ZXing.Net.Maui.BarcodeReaderOptions
            {
                Formats = ZXing.Net.Maui.BarcodeFormat.DataMatrix |
                          ZXing.Net.Maui.BarcodeFormat.QrCode ,

                AutoRotate = true,
                Multiple = false,
                TryHarder = true,
                TryInverted = true,
                
            };

            barcodeReader.IsTorchOn = true;

        }
        private void barcodeReader_BarcodesDetected(object sender, ZXing.Net.Maui.BarcodeDetectionEventArgs e)
        {
            var first = e.Results?.FirstOrDefault();

            if (first is null)
                return;

            Dispatcher.DispatchAsync(async () =>
            {
                var parsed = ParseGS1Code(first.Value);

                string info = $"GTIN: {parsed.GTIN}\n" +
                              $"Ablaufdatum: {parsed.ExpiryDate}\n" +
                              $"LOT: {parsed.LotNumber}\n" +
                              $"Seriennummer: {parsed.SerialNumber}";


                barcodeReader.IsTorchOn = false;
                barcodeReader.IsDetecting = false;

                await DisplayAlert("Medizinprodukt erkannt", info, "OK");

                await Navigation.PushAsync(new ItemPage(parsed));
                barcodeReader.IsDetecting = true;
            });
        }

        public class MedicalProductData
        {
            public string GTIN { get; set; }
            public string ExpiryDate { get; set; }
            public string LotNumber { get; set; }
            public string SerialNumber { get; set; }
        }

        MedicalProductData ParseGS1Code(string code)
        {
            var data = new MedicalProductData();

            if (code.Contains("(01)"))
                data.GTIN = ExtractFixedAI(code, "01", 14);
            if (code.Contains("(17)"))
                data.ExpiryDate = ParseDate(ExtractFixedAI(code, "17", 6));
            if (code.Contains("(10)"))
                data.LotNumber = ExtractVariableAI(code, "10");
            if (code.Contains("(21)"))
                data.SerialNumber = ExtractVariableAI(code, "21");
                

                return data;
        }

        string ExtractFixedAI(string input, string ai, int length)
        {
            var start = input.IndexOf($"({ai})");
            if (start == -1) return null;
            start += ai.Length + 2;
            return input.Substring(start, Math.Min(length, input.Length - start));
        }

        string ExtractVariableAI(string input, string ai)
        {
            var start = input.IndexOf($"({ai})");
            if (start == -1) return null;
            start += ai.Length + 2;
            var end = input.IndexOf("(", start);
            if (end == -1) end = input.Length;
            return input.Substring(start, end - start);
        }

        string ParseDate(string yymmdd)
        {
            if (yymmdd?.Length != 6) return yymmdd;
            return $"20{yymmdd.Substring(0, 2)}-{yymmdd.Substring(2, 2)}-{yymmdd.Substring(4, 2)}";
        }

    }
}
