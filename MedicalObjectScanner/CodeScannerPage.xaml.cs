using System.Diagnostics;
using System.Reflection;
using BarcodeScanning;
using System.Linq;
using MedicalObjectScanner;

namespace MedicalObjectScanner
{
    public partial class CodeScannerPage : ContentPage
    {
        private bool _isProcessing = false;

        public CodeScannerPage()
        {
            InitializeComponent();
        }

        private MedicalProductData ParseGS1Data(string data)
        {
            Debug.WriteLine($"Raw data to parse: {data}");
            var productData = new MedicalProductData();

            // Try both parsing methods and use the one that gives better results
            var fieldsWithParentheses = ExtractGS1FieldsWithParentheses(data);
            var fieldsWithoutParentheses = ExtractGS1FieldsWithoutParentheses(data);

            // Use whichever method found more valid fields
            var fields = fieldsWithParentheses.Count >= fieldsWithoutParentheses.Count
                ? fieldsWithParentheses
                : fieldsWithoutParentheses;

            Debug.WriteLine("Extracted fields:");
            foreach (var field in fields)
            {
                Debug.WriteLine($"AI: {field.Key}, Value: {field.Value}");
            }

            // Try to get each field with fallback
            string gtin = fields.GetValueOrDefault("01");
            string expiry = fields.GetValueOrDefault("17");
            string lot = fields.GetValueOrDefault("10");
            string serial = fields.GetValueOrDefault("21");

            // If we didn't find GTIN, try alternate formats
            if (string.IsNullOrEmpty(gtin))
            {
                gtin = ExtractGTINFromAlternateFormat(data);
            }

            // Clean and assign the data
            productData.GTIN = CleanGTIN(gtin);
            productData.ExpiryDate = ParseDate(expiry);
            productData.LotNumber = CleanLotNumber(lot);
            productData.SerialNumber = CleanSerialNumber(serial);

            // Log the final parsed data
            Debug.WriteLine("Final parsed data:");
            Debug.WriteLine($"GTIN: {productData.GTIN}");
            Debug.WriteLine($"Expiry: {productData.ExpiryDate}");
            Debug.WriteLine($"Lot: {productData.LotNumber}");
            Debug.WriteLine($"Serial: {productData.SerialNumber}");

            return productData;
        }

        private string ExtractGTINFromAlternateFormat(string data)
        {
            // Look for common GTIN patterns
            var patterns = new[]
            {
                @"\b\d{14}\b",           // Basic 14-digit number
                @"GTIN[:\s]*(\d{14})",   // GTIN: followed by 14 digits
                @"01[\s\-]*(\d{14})"     // 01 followed by 14 digits
            };

            foreach (var pattern in patterns)
            {
                var match = System.Text.RegularExpressions.Regex.Match(data, pattern);
                if (match.Success)
                {
                    return match.Groups[match.Groups.Count - 1].Value;
                }
            }

            return null;
        }

        private Dictionary<string, string> ExtractGS1FieldsWithParentheses(string data)
        {
            var result = new Dictionary<string, string>();
            int index = 0;

            while (index < data.Length)
            {
                // Find next opening parenthesis
                int openParen = data.IndexOf('(', index);
                if (openParen == -1) break;

                // Find corresponding closing parenthesis
                int closeParen = data.IndexOf(')', openParen);
                if (closeParen == -1) break;

                // Extract AI (Application Identifier)
                if (closeParen - openParen < 3) // Need at least 2 chars for AI
                {
                    index = closeParen + 1;
                    continue;
                }

                string ai = data.Substring(openParen + 1, 2);

                // Move to value position
                index = closeParen + 1;
                if (index >= data.Length) break;

                // Find end of value (next opening parenthesis or end of string)
                int nextOpen = data.IndexOf('(', index);
                if (nextOpen == -1) nextOpen = data.Length;

                // Extract value
                string value = data.Substring(index, nextOpen - index).Trim();

                // Store if we got a valid AI and non-empty value
                if (!string.IsNullOrEmpty(ai) && !string.IsNullOrEmpty(value))
                {
                    result[ai] = value;
                }

                index = nextOpen;
            }

            return result;
        }

        private Dictionary<string, string> ExtractGS1FieldsWithoutParentheses(string data)
        {
            var result = new Dictionary<string, string>();
            int index = 0;

            // Remove any FNC1 or similar prefixes
            if (data.StartsWith("]d2")) data = data.Substring(3);

            while (index < data.Length - 1)
            {
                // Try to identify AI at current position
                if (!char.IsDigit(data[index]) || !char.IsDigit(data[index + 1]))
                {
                    index++;
                    continue;
                }

                string ai = data.Substring(index, 2);
                index += 2;

                if (!IsValidAI(ai))
                {
                    continue;
                }

                // Handle different AI types
                switch (ai)
                {
                    case "01": // GTIN - fixed 14 digits
                        if (index + 14 <= data.Length)
                        {
                            result[ai] = data.Substring(index, 14);
                            index += 14;
                        }
                        break;

                    case "17": // Expiry Date - fixed 6 digits
                        if (index + 6 <= data.Length)
                        {
                            result[ai] = data.Substring(index, 6);
                            index += 6;
                        }
                        break;

                    case "10": // Lot Number - variable length
                    case "21": // Serial Number - variable length
                        {
                            // Find next AI or group separator
                            int nextAI = FindNextAIOrSeparator(data, index);
                            int length = (nextAI == -1) ? data.Length - index : nextAI - index;

                            if (length > 0)
                            {
                                string value = data.Substring(index, length)
                                                 .TrimEnd('\u001d', '\u001e', '\u001f', ' ');
                                if (!string.IsNullOrEmpty(value))
                                {
                                    result[ai] = value;
                                }
                                index += length;
                            }
                        }
                        break;
                }

                // Skip separator if present
                if (index < data.Length && IsGS1Separator(data[index]))
                {
                    index++;
                }
            }

            return result;
        }

        private bool IsGS1Separator(char c)
        {
            return c == '\u001d' || c == '\u001e' || c == '\u001f';
        }

        private bool IsValidAI(string ai)
        {
            return ai == "01" || ai == "17" || ai == "10" || ai == "21" || ai == "30" || ai == "240" || ai == "250";
        }


        private int FindNextAIOrSeparator(string data, int startIndex)
        {
            for (int i = startIndex; i < data.Length; i++)
            {
                // Check for GS1 separator
                if (IsGS1Separator(data[i]))
                {
                    return i;
                }

                // Check for next valid AI
                if (i + 1 < data.Length &&
                    char.IsDigit(data[i]) &&
                    char.IsDigit(data[i + 1]))
                {
                    string potentialAI = data.Substring(i, 2);
                    if (IsValidAI(potentialAI))
                    {
                        return i;
                    }
                }
            }
            return -1;
        }

        private string CleanGTIN(string gtin)
        {
            if (string.IsNullOrWhiteSpace(gtin)) return string.Empty;

            // Keep only digits
            var cleanGtin = new string(gtin.Where(char.IsDigit).ToArray());

            // Must be exactly 14 digits
            return cleanGtin.Length == 14 ? cleanGtin : string.Empty;
        }

        private string CleanLotNumber(string lot)
        {
            if (string.IsNullOrWhiteSpace(lot)) return string.Empty;

            // Remove GS1 separators and whitespace, but keep other characters
            return lot.Replace("\u001d", "")
                     .Replace("\u001e", "")
                     .Replace("\u001f", "")
                     .Trim();
        }

        private string CleanSerialNumber(string serial)
        {
            if (string.IsNullOrWhiteSpace(serial)) return string.Empty;

            // Remove GS1 separators and whitespace, but keep other characters
            return serial.Replace("\u001d", "")
                        .Replace("\u001e", "")
                        .Replace("\u001f", "")
                        .Trim();
        }

        private string ParseDate(string yymmdd)
        {
            if (string.IsNullOrWhiteSpace(yymmdd)) return string.Empty;

            // Keep only digits
            yymmdd = new string(yymmdd.Where(char.IsDigit).ToArray());

            try
            {
                // Handle both 6-digit and 8-digit formats
                if (yymmdd.Length == 6)
                {
                    var year = int.Parse("20" + yymmdd.Substring(0, 2));
                    var month = int.Parse(yymmdd.Substring(2, 2));
                    var day = int.Parse(yymmdd.Substring(4, 2));

                    var date = new DateTime(year, month, day);
                    return date.ToString("dd-MM-yyyy");
                }
                else if (yymmdd.Length == 8)
                {
                    var year = int.Parse(yymmdd.Substring(0, 4));
                    var month = int.Parse(yymmdd.Substring(4, 2));
                    var day = int.Parse(yymmdd.Substring(6, 2));

                    var date = new DateTime(year, month, day);
                    return date.ToString("dd-MM-yyyy");
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error parsing date {yymmdd}: {ex.Message}");
            }

            return string.Empty;
        }

        private async void ProcessBarcode(string scannedData)
        {
            if (_isProcessing) return;
            _isProcessing = true;

            try
            {
                Debug.WriteLine($"Processing barcode: {scannedData}");

                var medicalData = ParseGS1Data(scannedData);

                var missingFields = new List<string>();
                if (string.IsNullOrEmpty(medicalData.GTIN)) missingFields.Add("GTIN");
                if (string.IsNullOrEmpty(medicalData.ExpiryDate)) missingFields.Add("Expiry Date");
                if (string.IsNullOrEmpty(medicalData.LotNumber)) missingFields.Add("Lot Number");
                //   if (string.IsNullOrEmpty(medicalData.SerialNumber)) missingFields.Add("Serial Number"); Damit Serien Nummer Optional ist da es die nicht immer gibt 

                if (!missingFields.Any())
                {
                    await MainThread.InvokeOnMainThreadAsync(async () =>
                    {
                        try
                        {
                            Vibration.Default.Vibrate(TimeSpan.FromMilliseconds(200));
                            await ProductStorage.AddAsync(medicalData);
                            await Navigation.PushAsync(new ItemPage(medicalData));
                        }
                        catch (Exception ex)
                        {
                            Debug.WriteLine($"Error processing product: {ex.Message}");
                            await DisplayAlert("Error", "Failed to process the scanned product.", "OK");
                        }
                    });
                }

                else
                {
                    await MainThread.InvokeOnMainThreadAsync(() =>
                    {
                        ResultLabel.Text = $"Missing fields: {string.Join(", ", missingFields)}";
                    });
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error in ProcessBarcode: {ex.Message}");
                await MainThread.InvokeOnMainThreadAsync(() =>
                {
                    ResultLabel.Text = $"Error processing barcode. Please try again.";
                });
            }
            finally
            {
                _isProcessing = false;
            }
        }

        private void CameraView_OnDetectionFinished(object sender, OnDetectionFinishedEventArg e)
        {
            if (e.BarcodeResults?.Count > 0)
            {
                var firstBarcode = e.BarcodeResults.FirstOrDefault();
                if (firstBarcode != null && !string.IsNullOrWhiteSpace(firstBarcode.DisplayValue))
                {
                    ProcessBarcode(firstBarcode.DisplayValue);
                }
            }
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();

            var status = await Permissions.RequestAsync<Permissions.Camera>();
            var statusVibrate = await Permissions.RequestAsync<Permissions.Vibrate>();

            if (status != PermissionStatus.Granted)
            {
                await DisplayAlert("Permission Denied", "Camera permission is required to scan QR codes.", "OK");
                await Navigation.PopAsync();
                return;
            }

            cameraView.CameraEnabled = true;
        }

        protected override void OnDisappearing()
        {
            base.OnDisappearing();
            cameraView.CameraEnabled = false;
        }

        private void OnBarcodesDetected(object sender, EventArgs e)
        {
            try
            {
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
                            ResultLabel.Text = $"Type: {firstBarcode.BarcodeType}\nValue: {firstBarcode.DisplayValue}";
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