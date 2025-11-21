using System;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace RaidLootManager.Helper
{
    public static class ImageHelper
    {
        private static readonly HttpClient _httpClient = new HttpClient();
        public static async Task<ImageSource?> LoadImageAsync(string iconUrl)
        {
            if (string.IsNullOrWhiteSpace(iconUrl))
                return null;

            byte[] bytes = await _httpClient.GetByteArrayAsync(iconUrl);

            var bitmap = new BitmapImage();
            using (var ms = new MemoryStream(bytes))
            {
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad; 
                bitmap.StreamSource = ms;
                bitmap.EndInit();
            }
            bitmap.Freeze(); 

            return bitmap;
        }
    }

}
