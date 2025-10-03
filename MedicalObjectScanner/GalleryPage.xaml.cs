using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MedicalObjectScanner
{
    public partial class GalleryPage
    {

        public GalleryPage()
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
