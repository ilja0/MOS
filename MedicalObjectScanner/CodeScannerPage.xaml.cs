using System.Diagnostics;
using System.Reflection;
using BarcodeScanning;

namespace MedicalObjectScanner
{
    public partial class CodeScannerPage : ContentPage
    {
        public CodeScannerPage()
        {
            InitializeComponent();
            
           
            
        }

        

        private void CameraView_OnDetectionFinished(object sender, OnDetectionFinishedEventArg e)
        {
            OnBarcodesDetected(sender, e);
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
