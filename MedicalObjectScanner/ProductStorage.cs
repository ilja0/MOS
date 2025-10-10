using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using MedicalObjectScanner;

public static class ProductStorage
{
    private static string _filePath;

    private static string FilePath
    {
        get
        {
            if (string.IsNullOrEmpty(_filePath))
            {
                // ✅ Sicherstellen, dass MauiContext vorhanden ist
                try
                {
                    _filePath = Path.Combine(FileSystem.AppDataDirectory, "products.json");
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"❌ Error getting AppDataDirectory: {ex.Message}");
                    // Fallback zum temporären Verzeichnis
                    _filePath = Path.Combine(Path.GetTempPath(), "products.json");
                }
            }
            return _filePath;
        }
    }

    public static async Task<List<MedicalProductData>> LoadAsync()
    {
        try
        {
            if (!File.Exists(FilePath))
                return new List<MedicalProductData>();

            var json = await File.ReadAllTextAsync(FilePath);

            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };

            return JsonSerializer.Deserialize<List<MedicalProductData>>(json, options) ?? new List<MedicalProductData>();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"❌ Error loading products: {ex.Message}");
            return new List<MedicalProductData>();
        }
    }

    public static async Task SaveAsync(List<MedicalProductData> products)
    {
        try
        {
            var options = new JsonSerializerOptions
            {
                WriteIndented = true,
                PropertyNameCaseInsensitive = true
            };

            var json = JsonSerializer.Serialize(products, options);
            await File.WriteAllTextAsync(FilePath, json);

            System.Diagnostics.Debug.WriteLine($"✅ Saved {products.Count} products to {FilePath}");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"❌ Error saving products: {ex.Message}");
            throw; // Re-throw damit der Fehler sichtbar wird
        }
    }

    public static async Task AddAsync(MedicalProductData newProduct)
    {
        try
        {
            var products = await LoadAsync();

            // Keine Duplikate anhand der Seriennummer
            if (!products.Any(p => p.SerialNumber == newProduct.SerialNumber))
            {
                products.Add(newProduct);
                await SaveAsync(products);
                System.Diagnostics.Debug.WriteLine($"✅ Added product: {newProduct.GTIN}");
            }
            else
            {
                System.Diagnostics.Debug.WriteLine($"⚠️ Product already exists: {newProduct.SerialNumber}");
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"❌ Error adding product: {ex.Message}");
            throw;
        }
    }
}