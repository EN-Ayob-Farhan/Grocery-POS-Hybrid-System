using System;
using System.Data.SqlClient;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace GrocerySystem
{
    public class ConnectionSettings
    {
        public string Mode { get; set; } = "Offline"; // Offline أو Online
        public string ServerName { get; set; } = ".";
        public string DatabaseName { get; set; } = "GroceryDB";
        public bool UseWindowsAuth { get; set; } = true;
        public string SqlUsername { get; set; } = "";
        public string EncryptedPassword { get; set; } = "";
    }

    public static class AppConfig
    {
        public const string ProductName = "نظام بقالات وسوبرات";
        public const string ProductVersion = "3.0 Hybrid";
        public const string DefaultTagline = "نظام نقاط بيع وإدارة مخزون متكامل (أوفلاين & أونلاين)";
        public const string DefaultReceiptFooter = "شكراً لتسوقكم معنا — نسعد بخدمتكم دائماً";

        public static string StoreName => DatabaseHelper.GetSetting("StoreName", ProductName);
        public static string ReceiptFooter => DatabaseHelper.GetSetting("ReceiptFooter", DefaultReceiptFooter);

        public static ConnectionSettings Current { get; private set; } = new ConnectionSettings();
        private static string ConfigFilePath => Path.Combine(DatabaseHelper.DataFolder, "server_config.json");

        public static string CurrentModeBadge =>
            Current.Mode == "Online" ? "🌐 متصل أونلاين / شبكة" : "🟢 وضع محلي (أوفلاين)";

        public static bool HasSavedConfig() => File.Exists(ConfigFilePath);

        public static ConnectionSettings Load()
        {
            if (File.Exists(ConfigFilePath))
            {
                try
                {
                    string json = File.ReadAllText(ConfigFilePath, Encoding.UTF8);
                    var loaded = JsonSerializer.Deserialize<ConnectionSettings>(json);
                    if (loaded != null)
                    {
                        Current = loaded;
                        return Current;
                    }
                }
                catch { }
            }
            return Current;
        }

        public static void Save(ConnectionSettings settings)
        {
            if (!Directory.Exists(DatabaseHelper.DataFolder))
                Directory.CreateDirectory(DatabaseHelper.DataFolder);

            Current = settings;
            string json = JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(ConfigFilePath, json, Encoding.UTF8);
        }

        public static string BuildConnectionString(ConnectionSettings cfg, int timeoutSeconds = 5)
        {
            if (cfg.UseWindowsAuth)
            {
                return $"Server={cfg.ServerName};Database={cfg.DatabaseName};Integrated Security=True;TrustServerCertificate=True;Connect Timeout={timeoutSeconds};";
            }
            string plainPass = Decrypt(cfg.EncryptedPassword);
            return $"Server={cfg.ServerName};Database={cfg.DatabaseName};User Id={cfg.SqlUsername};Password={plainPass};TrustServerCertificate=True;Connect Timeout={timeoutSeconds};";
        }

        public static bool TestConnection(ConnectionSettings cfg, out string error)
        {
            try
            {
                string cs = BuildConnectionString(cfg, 4);
                using var con = new SqlConnection(cs);
                con.Open();
                error = "";
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        private static readonly byte[] AesKey = Encoding.UTF8.GetBytes("GroceryPro@2026#SecureKey!123456");
        private static readonly byte[] AesIv = Encoding.UTF8.GetBytes("GroceryIV#2026!!");

        public static string Encrypt(string plainText)
        {
            if (string.IsNullOrEmpty(plainText)) return "";
            using var aes = Aes.Create();
            aes.Key = AesKey;
            aes.IV = AesIv;
            using var enc = aes.CreateEncryptor();
            byte[] data = Encoding.UTF8.GetBytes(plainText);
            return Convert.ToBase64String(enc.TransformFinalBlock(data, 0, data.Length));
        }

        public static string Decrypt(string cipherText)
        {
            if (string.IsNullOrEmpty(cipherText)) return "";
            try
            {
                using var aes = Aes.Create();
                aes.Key = AesKey;
                aes.IV = AesIv;
                using var dec = aes.CreateDecryptor();
                byte[] data = Convert.FromBase64String(cipherText);
                return Encoding.UTF8.GetString(dec.TransformFinalBlock(data, 0, data.Length));
            }
            catch
            {
                return "";
            }
        }
    }
}