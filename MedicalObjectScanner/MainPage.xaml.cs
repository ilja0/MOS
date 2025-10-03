namespace MedicalObjectScanner
{
    public partial class MainPage : ContentPage
    {

        public MainPage()
        {
            InitializeComponent();
        }

        private async void CodeScannerClicked(object? sender, EventArgs e)
        {
            await Navigation.PushAsync(new CodeScannerPage());
        }

        private async void GalleryClicked(object? sender, EventArgs e)
        {
            await Navigation.PushAsync(new GalleryPage());
        }
    }
}
