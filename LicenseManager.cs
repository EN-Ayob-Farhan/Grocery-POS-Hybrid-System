using System;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace GrocerySystem
{
    public class LicenseInfo
    {
        public string CustomerStore { get; set; } = AppConfig.ProductName;
        public string PlanName { get; set; } = "نسخة تجريبية مجانية (14 يوماً)";
        public string MachineId { get; set; } = "";
        public DateTime IssuedAt { get; set; } = DateTime.Today;
        public DateTime ExpiresAt { get; set; } = DateTime.Today.AddDays(14);
        public bool IsLifetime { get; set; } = false;
        public bool IsTrial { get; set; } = true;

        public int DaysRemaining => IsLifetime ? 9999 : Math.Max(0, (ExpiresAt.Date - DateTime.Today).Days);
        public bool IsExpired => !IsLifetime && DateTime.Today > ExpiresAt.Date;

        public string StatusSummary
        {
            get
            {
                if (IsLifetime) return "✅ رخصة دائمة مفعّلة مدى الحياة";
                if (IsExpired) return "❌ انتهت صلاحية الاشتراك — يلزم التفعيل أو التجديد";
                return $"✅ مفعّل ({PlanName}) — متبقي {DaysRemaining} يوم (حتى {ExpiresAt:yyyy-MM-dd})";
            }
        }
    }

    public static class LicenseManager
    {
        // الرمز السري لمولّد المفاتيح الخاص بك كمطوّر (يمكنك تغييره لأي رمز تريده)
        public const string DeveloperPin = "2026";

        private static readonly byte[] HmacSecret = Encoding.UTF8.GetBytes("AlBaraka_GroceryPro_HmacSecret_2026#Rent!");
        private static string LicenseFilePath => Path.Combine(DatabaseHelper.DataFolder, "license.dat");

        public static LicenseInfo Current { get; private set; } = new LicenseInfo();

        public static string GetMachineId()
        {
            string raw = $"{Environment.MachineName}|{Environment.OSVersion.Platform}|{Environment.ProcessorCount}|{Environment.UserDomainName}";
            using var sha = SHA256.Create();
            byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(raw));
            string hex = Convert.ToHexString(hash);
            return $"GS-{hex.Substring(0, 4)}-{hex.Substring(4, 4)}-{hex.Substring(8, 4)}";
        }

        public static LicenseInfo LoadCurrentLicense()
        {
            if (!Directory.Exists(DatabaseHelper.DataFolder))
                Directory.CreateDirectory(DatabaseHelper.DataFolder);

            string currentMachine = GetMachineId();

            if (File.Exists(LicenseFilePath))
            {
                try
                {
                    string enc = File.ReadAllText(LicenseFilePath, Encoding.UTF8);
                    string json = AppConfig.Decrypt(enc);
                    var loaded = JsonSerializer.Deserialize<LicenseInfo>(json);
                    if (loaded != null && (loaded.MachineId == currentMachine || loaded.MachineId == "ANY"))
                    {
                        Current = loaded;
                        return Current;
                    }
                }
                catch { }
            }

            // أول تشغيل على جهاز جديد: تفعيل فترة تجريبية 14 يوماً تلقائياً
            Current = new LicenseInfo
            {
                CustomerStore = AppConfig.StoreName,
                PlanName = "نسخة تجريبية (14 يوماً)",
                MachineId = currentMachine,
                IssuedAt = DateTime.Today,
                ExpiresAt = DateTime.Today.AddDays(14),
                IsLifetime = false,
                IsTrial = true
            };
            SaveLicense(Current);
            return Current;
        }

        private static void SaveLicense(LicenseInfo info)
        {
            if (!Directory.Exists(DatabaseHelper.DataFolder))
                Directory.CreateDirectory(DatabaseHelper.DataFolder);

            string json = JsonSerializer.Serialize(info, new JsonSerializerOptions { WriteIndented = true });
            string enc = AppConfig.Encrypt(json);
            File.WriteAllText(LicenseFilePath, enc, Encoding.UTF8);
            Current = info;
        }

        public static string GenerateKey(string targetMachineId, string storeName, int durationDays, bool isLifetime, string planName)
        {
            string cleanMachine = string.IsNullOrWhiteSpace(targetMachineId) ? "ANY" : targetMachineId.Trim().ToUpperInvariant();
            string cleanStore = string.IsNullOrWhiteSpace(storeName) ? AppConfig.ProductName : storeName.Trim().Replace("|", "-");
            string cleanPlan = string.IsNullOrWhiteSpace(planName) ? "اشتراك مفعّل" : planName.Trim().Replace("|", "-");
            string expCode = isLifetime
                ? "LIFE"
                : DateTime.Today.AddDays(durationDays).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

            string payload = $"{cleanMachine}|{cleanStore}|{expCode}|{cleanPlan}";
            string b64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(payload));
            string sig = ComputeSignature(b64);

            return $"GSPRO-{b64}.{sig}";
        }

        public static bool ValidateAndActivate(string rawKey, out string message)
        {
            string key = (rawKey ?? "").Trim();
            if (!key.StartsWith("GSPRO-", StringComparison.OrdinalIgnoreCase))
            {
                message = "صيغة مفتاح التفعيل غير صحيحة (يجب أن يبدأ بـ GSPRO-).";
                return false;
            }

            string body = key.Substring(6);
            string[] parts = body.Split('.');
            if (parts.Length != 2)
            {
                message = "مفتاح التفعيل ناقص أو تالف.";
                return false;
            }

            string b64 = parts[0];
            string providedSig = parts[1].Trim().ToUpperInvariant();
            string expectedSig = ComputeSignature(b64);

            if (!string.Equals(providedSig, expectedSig, StringComparison.Ordinal))
            {
                message = "توقيع مفتاح التفعيل غير صالح! تأكد من نسخ المفتاح كاملاً بدون مسافات.";
                return false;
            }

            try
            {
                string payload = Encoding.UTF8.GetString(Convert.FromBase64String(b64));
                string[] fields = payload.Split('|');
                if (fields.Length != 4)
                {
                    message = "بيانات المفتاح غير مكتملة.";
                    return false;
                }

                string targetMachine = fields[0].Trim().ToUpperInvariant();
                string storeName = fields[1].Trim();
                string expCode = fields[2].Trim();
                string planName = fields[3].Trim();

                string thisMachine = GetMachineId();
                if (targetMachine != "ANY" && !string.Equals(targetMachine, thisMachine, StringComparison.OrdinalIgnoreCase))
                {
                    message = $"هذا المفتاح مخصص لجهاز آخر ({targetMachine}) ولا يعمل على هذا الجهاز ({thisMachine}).";
                    return false;
                }

                bool isLifetime = expCode == "LIFE";
                DateTime expDate = DateTime.Today.AddYears(50);
                if (!isLifetime)
                {
                    if (!DateTime.TryParseExact(expCode, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out expDate))
                    {
                        message = "تاريخ انتهاء الصلاحية داخل المفتاح غير صالح.";
                        return false;
                    }
                    if (DateTime.Today > expDate.Date)
                    {
                        message = $"هذا المفتاح منتهي الصلاحية منذ تاريخ {expDate:yyyy-MM-dd}.";
                        return false;
                    }
                }

                var activated = new LicenseInfo
                {
                    CustomerStore = storeName,
                    PlanName = planName,
                    MachineId = targetMachine,
                    IssuedAt = DateTime.Today,
                    ExpiresAt = expDate,
                    IsLifetime = isLifetime,
                    IsTrial = false
                };

                SaveLicense(activated);

                if (!string.IsNullOrWhiteSpace(storeName))
                    DatabaseHelper.SetSetting("StoreName", storeName, true);

                message = isLifetime
                    ? $"تم تفعيل الرخصة الدائمة بنجاح لمتجر: {storeName}"
                    : $"تم تفعيل ({planName}) بنجاح لمتجر: {storeName}\nصالح حتى تاريخ: {expDate:yyyy-MM-dd}";
                return true;
            }
            catch
            {
                message = "تعذر قراءة مفتاح التفعيل، تأكد من صحته.";
                return false;
            }
        }

        private static string ComputeSignature(string text)
        {
            using var hmac = new HMACSHA256(HmacSecret);
            byte[] hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(text));
            return Convert.ToHexString(hash).Substring(0, 16);
        }
    }
}