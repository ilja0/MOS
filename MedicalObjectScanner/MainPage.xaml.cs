namespace MedicalObjectScanner
{
    public partial class MainPage : ContentPage
    {

        public MainPage()
        {
            InitializeComponent();
        }

        private async void AnimateBot()
        {
            // leichtes Hüpfen + Rotation + Zurücksetzen
            await BotImage.ScaleTo(1.2, 250, Easing.CubicOut);
            await BotImage.RotateTo(15, 250);
            await BotImage.RotateTo(-15, 250);
            await BotImage.RotateTo(0, 250);
            await BotImage.ScaleTo(1.0, 250, Easing.CubicIn);
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();

            // Animation starten
            AnimateBot();
            // oder AnimateBot(); wenn du nur einmal animieren willst
        }

        private void CodeScannerClicked(object? sender, EventArgs e)
        {
            //this.MainPage = new CodeScanner();
            //MainPage = new NavigationPage(new CodeScanner());
        }

        private async void GalleryClicked(object? sender, EventArgs e)
        {
            await Navigation.PushAsync(new GalleryPage());
        
        }



    }
}
