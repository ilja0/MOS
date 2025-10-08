using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using MedicalObjectScanner;

public static class ProductStorage
{
    private static readonly string FilePath =
        Path.Combine(FileSystem.AppDataDirectory, "products.json");

    public static async Task<List<MedicalProductData>> LoadAsync()
    {
        if (!File.Exists(FilePath))
            return new List<MedicalProductData>();

        var json = await File.ReadAllTextAsync(FilePath);
        return JsonSerializer.Deserialize<List<MedicalProductData>>(json) ?? new();
    }

    public static async Task SaveAsync(List<MedicalProductData> products)
    {
        var json = JsonSerializer.Serialize(products, new JsonSerializerOptions { WriteIndented = true });
        await File.WriteAllTextAsync(FilePath, json);
    }

    public static async Task AddAsync(MedicalProductData newProduct)
    {
        var products = await LoadAsync();

        // Keine Duplikate anhand der Seriennummer
        if (!products.Any(p => p.SerialNumber == newProduct.SerialNumber))
        {
            products.Add(newProduct);
            await SaveAsync(products);
        }
    }
}
