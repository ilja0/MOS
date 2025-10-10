using System;
using System.Diagnostics;
using System.Net.Http;
using System.Threading.Tasks;
using HtmlAgilityPack;

namespace MedicalObjectScanner
{
    public class ProductInfo
    {
        public string Name { get; set; }
        public string ImageUrl { get; set; }
    }

    public class ProductInfoFetcher
    {
        private static readonly HttpClient _httpClient = new HttpClient();

        static ProductInfoFetcher()
        {
            _httpClient.DefaultRequestHeaders.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36");
        }

        public async Task<ProductInfo> GetProductInfoAsync(string gtin)
        {
            var productInfo = new ProductInfo
            {
                Name = "Unbekanntes Produkt",
                ImageUrl = null
            };

            try
            {
                string url = $"https://go-upc.com/search?q={gtin}";
                Debug.WriteLine($"Fetching URL: {url}");

                var html = await _httpClient.GetStringAsync(url);

                Debug.WriteLine($"HTML Length: {html.Length}");

                var doc = new HtmlDocument();
                doc.LoadHtml(html);

                // Produktname suchen
                var nameSelectors = new[]
                {
                    "//h1[contains(@class, 'product-name')]",
                    "//h1[@class='product-name']",
                    "//div[contains(@class, 'product-name')]",
                    "//span[contains(@class, 'product-name')]",
                    "//h1",
                    "//div[@class='product-title']",
                    "//div[contains(@class, 'product')]//h1"
                };

                foreach (var selector in nameSelectors)
                {
                    var node = doc.DocumentNode.SelectSingleNode(selector);
                    if (node != null && !string.IsNullOrWhiteSpace(node.InnerText))
                    {
                        productInfo.Name = node.InnerText.Trim();
                        Debug.WriteLine($"✅ Found product name: {productInfo.Name}");
                        break;
                    }
                }

                // Produktbild suchen
                var imageSelectors = new[]
                {
                    "//figure[contains(@class, 'product-image')]//img",
                    "//img[contains(@class, 'product-image')]",
                    "//figure[@class='product-image mobile']//img",
                    "//div[contains(@class, 'product')]//img"
                };

                foreach (var selector in imageSelectors)
                {
                    var imgNode = doc.DocumentNode.SelectSingleNode(selector);
                    if (imgNode != null)
                    {
                        var srcAttribute = imgNode.GetAttributeValue("src", null);
                        if (!string.IsNullOrWhiteSpace(srcAttribute))
                        {
                            productInfo.ImageUrl = srcAttribute;
                            Debug.WriteLine($"✅ Found product image: {productInfo.ImageUrl}");
                            break;
                        }
                    }
                }

                if (string.IsNullOrWhiteSpace(productInfo.ImageUrl))
                {
                    Debug.WriteLine("⚠️ No product image found");
                }
            }
            catch (HttpRequestException httpEx)
            {
                Debug.WriteLine($"❌ HTTP Error: {httpEx.Message}");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"❌ Error: {ex.Message}");
            }

            return productInfo;
        }
    }
}