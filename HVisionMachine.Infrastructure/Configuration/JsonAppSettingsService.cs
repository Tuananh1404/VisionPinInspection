using HVisionMachine.Domain.Models;
using System.IO;
using System.Runtime.Serialization.Json;

namespace HVisionMachine.Infrastructure.Configuration
{
    public class JsonAppSettingsService
    {
        private readonly string _filePath;

        public JsonAppSettingsService(string filePath)
        {
            _filePath = filePath;
        }

        public AppSettings Load()
        {
            if (!File.Exists(_filePath))
            {
                throw new FileNotFoundException($"Settings file not found: {_filePath}");

            }

            using (var stream = File.OpenRead(_filePath))
            {
                var serializer = new DataContractJsonSerializer(typeof(AppSettings));
                return (AppSettings)serializer.ReadObject(stream);
            }
        }

        public void Save(AppSettings settings)
        {
            using (var stream = File.Create(_filePath))
            {
                var serializer = new DataContractJsonSerializer(typeof(AppSettings));
                serializer.WriteObject(stream, settings);
            }
        }
    }
}
