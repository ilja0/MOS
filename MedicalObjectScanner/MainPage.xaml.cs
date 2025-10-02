namespace MedicalObjectScanner
{
    public partial class MainPage : ContentPage
    {

        public MainPage()
        {
            InitializeComponent();
        }

        private void CodeScannerClicked(object? sender, EventArgs e)
        {
            //this.MainPage = new CodeScanner();
            //MainPage = new NavigationPage(new CodeScanner());
        }

        private void GalleryClicked(object? sender, EventArgs e)
        {
            //this.MainPage = new GalleryPage();
            //MainPage = new NavigationPage(new GalleryPage());
        }
    }
}
