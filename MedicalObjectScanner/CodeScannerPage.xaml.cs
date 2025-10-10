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
            Debug.WriteLine($"========== START PARSING ==========");
            Debug.WriteLine($"Raw data to parse: {data}");
            Debug.WriteLine($"Raw data length: {data.Length}");

            // Show character by character for debugging
            for (int i = 0; i < data.Length; i++)
            {
                char c = data[i];
                if (char.IsControl(c))
                {
                    Debug.WriteLine($"Position {i}: [CONTROL CHAR: 0x{((int)c):X2}]");
                }
                else
                {
                    Debug.WriteLine($"Position {i}: '{c}' (0x{((int)c):X2})");
                }
            }

            var productData = new MedicalProductData();

            // Try both parsing methods
            var fieldsWithParentheses = ExtractGS1FieldsWithParentheses(data);
            var fieldsWithoutParentheses = ExtractGS1FieldsWithoutParentheses(data);

            Debug.WriteLine($"\nFields with parentheses: {fieldsWithParentheses.Count}");
            foreach (var f in fieldsWithParentheses)
            {
                Debug.WriteLine($"  (Par) AI {f.Key}: '{f.Value}'");
            }

            Debug.WriteLine($"\nFields without parentheses: {fieldsWithoutParentheses.Count}");
            foreach (var f in fieldsWithoutParentheses)
            {
                Debug.WriteLine($"  (NoPar) AI {f.Key}: '{f.Value}'");
            }

            // Use whichever method found more valid fields
            var fields = fieldsWithParentheses.Count >= fieldsWithoutParentheses.Count
                ? fieldsWithParentheses
                : fieldsWithoutParentheses;

            Debug.WriteLine("\n========== SELECTED FIELDS ==========");
            foreach (var field in fields)
            {
                Debug.WriteLine($"AI: {field.Key}, Value: '{field.Value}'");
            }

            // Try to get each field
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
            Debug.WriteLine("\n========== FINAL PARSED DATA ==========");
            Debug.WriteLine($"GTIN: {productData.GTIN}");
            Debug.WriteLine($"Expiry: {productData.ExpiryDate}");
            Debug.WriteLine($"Lot: {productData.LotNumber}");
            Debug.WriteLine($"Serial: {productData.SerialNumber}");
            Debug.WriteLine($"========== END PARSING ==========\n");

            return productData;
        }

        private string ExtractGTINFromAlternateFormat(string data)
        {
            var patterns = new[]
            {
                @"\b\d{14}\b",
                @"GTIN[:\s]*(\d{14})",
                @"01[\s\-]*(\d{14})"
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

            Debug.WriteLine("\n--- Parsing with PARENTHESES method ---");

            while (index < data.Length)
            {
                int openParen = data.IndexOf('(', index);
                if (openParen == -1) break;

                int closeParen = data.IndexOf(')', openParen);
                if (closeParen == -1) break;

                string ai = data.Substring(openParen + 1, closeParen - openParen - 1);
                string normalizedAI = ai.Length >= 2 ? ai.Substring(0, 2) : ai;

                index = closeParen + 1;
                if (index >= data.Length) break;

                int nextOpen = data.IndexOf('(', index);
                if (nextOpen == -1) nextOpen = data.Length;

                string value = data.Substring(index, nextOpen - index).Trim();

                if (!string.IsNullOrEmpty(ai) && !string.IsNullOrEmpty(value))
                {
                    result[normalizedAI] = value;
                    Debug.WriteLine($"[PARENTHESES] AI: {normalizedAI}, Value: '{value}'");
                }

                index = nextOpen;
            }

            return result;
        }

        private Dictionary<string, string> ExtractGS1FieldsWithoutParentheses(string data)
        {
            var result = new Dictionary<string, string>();
            int index = 0;

            Debug.WriteLine("\n--- Parsing WITHOUT parentheses method ---");

            // Remove FNC1 prefixes
            if (data.StartsWith("]d2"))
            {
                data = data.Substring(3);
                Debug.WriteLine($"Removed ]d2 prefix");
            }
            if (data.StartsWith("]C1"))
            {
                data = data.Substring(3);
                Debug.WriteLine($"Removed ]C1 prefix");
            }

            // Track which AIs we've already found to avoid duplicates
            var foundAIs = new HashSet<string>();

            while (index < data.Length - 1)
            {
                // Skip non-digits
                if (!char.IsDigit(data[index]))
                {
                    index++;
                    continue;
                }

                // Look for AI
                if (!char.IsDigit(data[index]) || !char.IsDigit(data[index + 1]))
                {
                    index++;
                    continue;
                }

                string ai = data.Substring(index, 2);

                Debug.WriteLine($"\n--- Position {index}: Checking AI '{ai}' ---");
                Debug.WriteLine($"Remaining: '{data.Substring(index)}'");

                if (!IsValidAI(ai))
                {
                    Debug.WriteLine($"'{ai}' is NOT valid, skipping");
                    index++;
                    continue;
                }

                // Skip if we already found this AI (prevents duplicates)
                if (foundAIs.Contains(ai))
                {
                    Debug.WriteLine($"Already found AI '{ai}', skipping");
                    index++;
                    continue;
                }

                Debug.WriteLine($"'{ai}' is VALID");
                index += 2;
                foundAIs.Add(ai);

                switch (ai)
                {
                    case "01": // GTIN - fixed 14 digits
                        if (index + 14 <= data.Length)
                        {
                            string gtinValue = data.Substring(index, 14);
                            result[ai] = gtinValue;
                            Debug.WriteLine($"[AI 01 GTIN] Extracted: '{gtinValue}'");
                            index += 14;
                        }
                        else
                        {
                            Debug.WriteLine($"[AI 01 GTIN] Not enough characters remaining");
                        }
                        break;

                    case "17": // Expiry Date - fixed 6 digits
                        if (index + 6 <= data.Length)
                        {
                            string expiryValue = data.Substring(index, 6);
                            result[ai] = expiryValue;
                            Debug.WriteLine($"[AI 17 EXPIRY] Extracted: '{expiryValue}'");
                            index += 6;
                        }
                        else
                        {
                            Debug.WriteLine($"[AI 17 EXPIRY] Not enough characters remaining");
                        }
                        break;

                    case "10": // Lot Number - variable length
                        {
                            Debug.WriteLine($"[AI 10 LOT] Starting from position {index}");
                            Debug.WriteLine($"[AI 10 LOT] Remaining data: '{data.Substring(index)}'");

                            // Look for GS1 separator or next AI
                            int endPos = FindVariableLengthEnd(data, index);
                            int length = endPos - index;

                            Debug.WriteLine($"[AI 10 LOT] End position: {endPos}, Length: {length}");

                            if (length > 0)
                            {
                                string value = data.Substring(index, length);
                                Debug.WriteLine($"[AI 10 LOT] Raw value: '{value}'");

                                value = CleanValue(value);
                                Debug.WriteLine($"[AI 10 LOT] Cleaned value: '{value}'");

                                if (!string.IsNullOrEmpty(value))
                                {
                                    result[ai] = value;
                                }
                                index = endPos;
                            }
                        }
                        break;

                    case "21": // Serial Number - variable length
                        {
                            Debug.WriteLine($"[AI 21 SERIAL] Starting from position {index}");
                            Debug.WriteLine($"[AI 21 SERIAL] Remaining data: '{data.Substring(index)}'");

                            // Look for GS1 separator or next AI
                            int endPos = FindVariableLengthEnd(data, index);
                            int length = endPos - index;

                            Debug.WriteLine($"[AI 21 SERIAL] End position: {endPos}, Length: {length}");

                            if (length > 0)
                            {
                                string value = data.Substring(index, length);
                                Debug.WriteLine($"[AI 21 SERIAL] Raw value: '{value}'");

                                value = CleanValue(value);
                                Debug.WriteLine($"[AI 21 SERIAL] Cleaned value: '{value}'");

                                if (!string.IsNullOrEmpty(value))
                                {
                                    result[ai] = value;
                                }
                                index = endPos;
                            }
                        }
                        break;
                }

                // Skip separator if present
                if (index < data.Length && IsGS1Separator(data[index]))
                {
                    Debug.WriteLine($"Skipping GS1 separator at position {index}");
                    index++;
                }
            }

            return result;
        }

        private int FindVariableLengthEnd(string data, int startIndex)
        {
            Debug.WriteLine($"    [FindEnd] Searching from position {startIndex}");

            // First, look for explicit GS1 separator
            for (int i = startIndex; i < data.Length; i++)
            {
                if (IsGS1Separator(data[i]))
                {
                    Debug.WriteLine($"    [FindEnd] Found separator at {i}");
                    return i;
                }
            }

            // If no separator, look for next AI with more strict validation
            for (int i = startIndex + 1; i < data.Length - 1; i++) // Start from +1 to avoid immediate match
            {
                if (char.IsDigit(data[i]) && char.IsDigit(data[i + 1]))
                {
                    string potentialAI = data.Substring(i, 2);

                    if (IsValidAI(potentialAI))
                    {
                        // Additional check: make sure we have read at least a minimum amount
                        int distanceFromStart = i - startIndex;

                        // Lot numbers and serials are usually at least 3 characters
                        if (distanceFromStart >= 3)
                        {
                            Debug.WriteLine($"    [FindEnd] Found next AI '{potentialAI}' at {i} (distance: {distanceFromStart})");
                            return i;
                        }
                        else
                        {
                            Debug.WriteLine($"    [FindEnd] Potential AI '{potentialAI}' at {i} too close (distance: {distanceFromStart})");
                        }
                    }
                }
            }

            // No separator or next AI found, use end of string
            Debug.WriteLine($"    [FindEnd] No separator/AI found, using end of string: {data.Length}");
            return data.Length;
        }

        private string CleanValue(string value)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;

            var cleaned = value
                .Replace("\u001d", "")
                .Replace("\u001e", "")
                .Replace("\u001f", "")
                .Replace("\u0000", "")
                .Replace("\u0001", "")
                .Replace("\u0002", "")
                .Replace("\u0003", "")
                .Replace("\u0004", "")
                .TrimEnd();

            return cleaned;
        }

        private bool IsGS1Separator(char c)
        {
            return c == '\u001d' || c == '\u001e' || c == '\u001f' || c == '\u0000' ||
                   c == '\u0001' || c == '\u0002' || c == '\u0003' || c == '\u0004';
        }

        private bool IsValidAI(string ai)
        {
            var validAIs = new[] { "01", "17", "10", "21", "30", "37", "240", "250", "251", "253", "254", "400", "401", "402", "403" };
            return validAIs.Contains(ai);
        }

        private string CleanGTIN(string gtin)
        {
            if (string.IsNullOrWhiteSpace(gtin)) return string.Empty;
            var cleanGtin = new string(gtin.Where(char.IsDigit).ToArray());
            return cleanGtin.Length == 14 ? cleanGtin : string.Empty;
        }

        private string CleanLotNumber(string lot)
        {
            if (string.IsNullOrWhiteSpace(lot)) return string.Empty;
            return CleanValue(lot);
        }

        private string CleanSerialNumber(string serial)
        {
            if (string.IsNullOrWhiteSpace(serial)) return string.Empty;
            return CleanValue(serial);
        }

        private string ParseDate(string yymmdd)
        {
            if (string.IsNullOrWhiteSpace(yymmdd)) return string.Empty;

            yymmdd = new string(yymmdd.Where(char.IsDigit).ToArray());

            try
            {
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

                if (!missingFields.Any())
                {
                    await MainThread.InvokeOnMainThreadAsync(async () =>
                    {
                        try
                        {
                            ResultLabel.Text = "Lade Produktinformationen...";

                            // ✅ WICHTIG: ProductInfoFetcher (nicht ProductNameFetcher)
                            var fetcher = new ProductInfoFetcher();
                            var productInfo = await fetcher.GetProductInfoAsync(medicalData.GTIN);

                            medicalData.ProductName = productInfo.Name;
                            medicalData.ImageUrl = productInfo.ImageUrl;

                            Debug.WriteLine($"✅ Produktname: {medicalData.ProductName}");
                            Debug.WriteLine($"✅ Bild-URL: {medicalData.ImageUrl}");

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