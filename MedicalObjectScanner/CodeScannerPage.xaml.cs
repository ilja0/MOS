using System.Diagnostics;
using System.Reflection;
using BarcodeScanning;
using System.Linq;
using MedicalObjectScanner;


namespace MedicalObjectScanner
{
    public partial class CodeScannerPage : ContentPage
    {
        public CodeScannerPage()
        {
            InitializeComponent();
            
           
            
        }

        private MedicalProductData ParseGS1Data(string data)
        {
            var productData = new MedicalProductData();

            var fields = ExtractGS1Fields(data);

            fields.TryGetValue("01", out string gtin);
            fields.TryGetValue("17", out string expiry);
            fields.TryGetValue("10", out string lot);
            fields.TryGetValue("21", out string serial);

            productData.GTIN = gtin;
            productData.ExpiryDate = ParseDate(expiry);
            productData.LotNumber = lot;
            productData.SerialNumber = serial;

            return productData;
        }

        private string ParseDate(string yymmdd)
        {
            if (string.IsNullOrWhiteSpace(yymmdd) || yymmdd.Length != 6)
                return yymmdd;

            try
            {
                var year = int.Parse("20" + yymmdd.Substring(0, 2));
                var month = int.Parse(yymmdd.Substring(2, 2));
                var day = int.Parse(yymmdd.Substring(4, 2));

                var date = new DateTime(year, month, day);
                return date.ToString("yyyy-MM-dd");
            }
            catch
            {
                return yymmdd; // Im Fehlerfall einfach Originalwert zurückgeben
            }
        }

        private Dictionary<string, string> ExtractGS1Fields(string data)
        {
            var result = new Dictionary<string, string>();
            int index = 0;

            while (index < data.Length)
            {
                // Lies die nächsten zwei Ziffern als möglichen AI
                string ai = data.Substring(index, 2);
                index += 2;

                int length;

                switch (ai)
                {
                    case "01": length = 14; break; // GTIN
                    case "17": length = 6; break;  // Expiry Date (YYMMDD)
                    case "10": // Lot Number (variable Länge, bis zum nächsten AI)
                        {
                            int nextAI = FindNextAI(data, index);
                            length = (nextAI == -1) ? data.Length - index : nextAI - index;
                            break;
                        }
                    case "21": // Serial Number (variable Länge, bis zum nächsten AI)
                        {
                            int nextAI = FindNextAI(data, index);
                            length = (nextAI == -1) ? data.Length - index : nextAI - index;
                            break;
                        }
                    default:
                        // Unbekannter oder nicht unterstützter AI – abbrechen oder überspringen
                        return result;
                }

                if (index + length <= data.Length)
                {
                    string value = data.Substring(index, length);
                    result[ai] = value;
                    index += length;
                }
                else
                {
                    break; // unvollständige Daten
                }
            }

            return result;
        }

        private int FindNextAI(string data, int startIndex)
        {
            // GS1-AIs sind immer zwei Ziffern (und manche auch 3–4)
            // Wir durchsuchen den Rest des Strings nach einer neuen AI
            for (int i = startIndex; i < data.Length - 1; i++)
            {
                if (char.IsDigit(data[i]) && char.IsDigit(data[i + 1]))
                {
                    string potentialAI = data.Substring(i, 2);
                    if (potentialAI == "01" || potentialAI == "17" || potentialAI == "10" || potentialAI == "21")
                    {
                        return i;
                    }
                }
            }

            return -1; // keine weitere AI gefunden
        }


        private string? ExtractValue(string data, string ai)
        {
            // Suchmuster: Finde den AI in Klammern, z.B. "(01)"
            string patternStart = $"({ai})";
            int startIndex = data.IndexOf(patternStart);

            // Wenn der AI nicht gefunden wird, gib null zurück.
            if (startIndex == -1)
            {
                return null;
            }

            // Der eigentliche Wert beginnt nach dem AI, z.B. nach "(01)".
            startIndex += patternStart.Length;

            // Finde das Ende des Wertes. Das ist entweder der Beginn des nächsten AIs
            // oder das Ende des gesamten Strings.
            int endIndex = data.IndexOf('(', startIndex);

            if (endIndex == -1)
            {
                // Kein weiterer AI gefunden, also nehmen wir den Rest des Strings.
                return data.Substring(startIndex);
            }
            else
            {
                // Wir haben einen Wert zwischen zwei AIs.
                return data.Substring(startIndex, endIndex - startIndex);
            }
        }




        private void ProcessBarcode(string scannedData)
        {
            // 1. Wir versuchen, die Daten zu parsen (extrahieren).
            var medicalData = ParseGS1Data(scannedData);

            // 2. Wir prüfen, ob alle vier benötigten Felder gefunden wurden.
            if (!string.IsNullOrEmpty(medicalData.GTIN) &&
                !string.IsNullOrEmpty(medicalData.ExpiryDate) &&
                !string.IsNullOrEmpty(medicalData.LotNumber) &&
                !string.IsNullOrEmpty(medicalData.SerialNumber))
            {
                // 3. WENN JA: Auf dem UI-Thread zur nächsten Seite navigieren.
                MainThread.BeginInvokeOnMainThread(async () =>
                {
                    Vibration.Default.Vibrate(TimeSpan.FromMilliseconds(200));
                    await ProductStorage.AddAsync(medicalData);
                    await Navigation.PushAsync(new ItemPage(medicalData));


                });
            }
            else
            {
                // 4. WENN NEIN: Dem Benutzer anzeigen, was fehlt.
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    ResultLabel.Text = "Unvollständige Daten. Bitte erneut scannen.";
                });
            }
        }

        private void CameraView_OnDetectionFinished(object sender, OnDetectionFinishedEventArg e)
        {
            // KORREKTUR 1: .Count statt .Length verwenden
            if (e.BarcodeResults?.Count > 0)
            {
                // KORREKTUR 2: .FirstOrDefault() statt [0] verwenden
                var firstBarcode = e.BarcodeResults.FirstOrDefault();

                // Wir prüfen, ob das Element auch wirklich existiert (sollte es, wegen der Count-Prüfung)
                if (firstBarcode is not null)
                {
                    ProcessBarcode(firstBarcode.DisplayValue);
                }
            }
        }


        protected override async void OnAppearing()
        {
            base.OnAppearing();
            cameraView.CameraEnabled = true;
            // Request camera permission
            var status = await Permissions.RequestAsync<Permissions.Camera>();
            var statusVibrate = await Permissions.RequestAsync<Permissions.Vibrate>();
            
            if (status != PermissionStatus.Granted)
            {
                await DisplayAlert("Permission Denied", "Camera permission is required to scan QR codes.", "OK");
                await Navigation.PopAsync();
            }
            else
            {
                // Start the camera
                cameraView.CameraEnabled = true;
            }
        }

        protected override void OnDisappearing()
        {
            base.OnDisappearing();
            // Stop the camera when leaving the page
            cameraView.CameraEnabled = false;
        }

        private void OnBarcodesDetected(object sender, EventArgs e)
        {
            try
            {
                // Try to get results through reflection
                var eventType = e.GetType();
                Debug.WriteLine($"Event type: {eventType.FullName}");
                
                var resultsProperty = eventType.GetProperty("BarcodeResults");
                if (resultsProperty != null)
                {
                    var results = resultsProperty.GetValue(e) as BarcodeResult[];
                    if (results?.Length > 0)
                    {
                        var firstBarcode = results[0];
                        
                        MainThread.BeginInvokeOnMainThread(() =>
                        {
                            ResultLabel.Text = $"Type: {firstBarcode.BarcodeType}\n" +
                                              $"Value: {firstBarcode.DisplayValue}";
                            
                            // Vibrate on successful scan
                            Vibration.Default.Vibrate(TimeSpan.FromMilliseconds(200));
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error in OnBarcodesDetected: {ex.Message}");
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    ResultLabel.Text = $"Error: {ex.Message}";
                });
            }
        }

        private void OnTorchClicked(object sender, EventArgs e)
        {
            cameraView.TorchOn = !cameraView.TorchOn;
        }

        private async void OnBackClicked(object sender, EventArgs e)
        {
            await Navigation.PopAsync();
        }
    }
}
