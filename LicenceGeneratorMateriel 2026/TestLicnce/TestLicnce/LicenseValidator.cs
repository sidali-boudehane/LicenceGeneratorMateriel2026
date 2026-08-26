using System;
using System.Collections.Generic;
using System.IO;
using System.Management;
using System.Security.Cryptography;
using System.Text;

namespace TestLicnce
{
    public class LicenseValidator
    {
        public LicenseData Validate(string licenseFile)
        {
            string app_name = "RESERVATION";
            if (!File.Exists(licenseFile))
            {
                throw new Exception(
                    "Le fichier LICENSE.lic est introuvable.");
            }

            string[] lines =
                File.ReadAllLines(licenseFile);

            List<string> dataLines =
                new List<string>();

            string signature = null;

            foreach (string line in lines)
            {
                if (line.StartsWith(
                    "SIGNATURE=",
                    StringComparison.OrdinalIgnoreCase))
                {
                    signature =
                        line.Substring(
                            "SIGNATURE=".Length);
                }
                else
                {
                    dataLines.Add(line);
                }
            }

            if (string.IsNullOrEmpty(signature))
            {
                throw new Exception(
                    "La signature de la licence est absente.");
            }

            string data =
                string.Join(
                    Environment.NewLine,
                    dataLines.ToArray());

            // 1. Vérification de la signature RSA
            if (!VerifySignature(
                data,
                signature,
                LicenseKeys.PublicKey))
            {
                throw new Exception(
                    "La signature de la licence est invalide.");
            }

            // 2. Lecture des informations
            Dictionary<string, string> values =
                ParseLicense(dataLines);

            if (!values.ContainsKey("PRODUCT"))
            {
                throw new Exception(
                    "Produit absent de la licence.");
            }

            if (!values.ContainsKey("MACHINE_ID"))
            {
                throw new Exception(
                    "Machine ID absent de la licence.");
            }

            if (!values.ContainsKey("LICENSE_TYPE"))
            {
                throw new Exception(
                    "Type de licence absent.");
            }

            // 3. Vérification du produit
            if (!string.Equals(
                values["PRODUCT"],
                app_name,
                StringComparison.OrdinalIgnoreCase))
            {
                throw new Exception(
                    "Cette licence n'est pas destinée " +
                    "à cette application.");
            }

            // 4. Calcul du Machine ID actuel
            string currentMachineId =
                GetMachineId();

            // 5. Comparaison avec la licence
            if (!string.Equals(
                currentMachineId,
                values["MACHINE_ID"],
                StringComparison.OrdinalIgnoreCase))
            {
                throw new Exception(
                    "Cette licence appartient " +
                    "à un autre ordinateur.");
            }

            // 6. Création de l'objet licence
            LicenseData license =
                new LicenseData();

            if (values.ContainsKey("CUSTOMER"))
                license.Customer =
                    values["CUSTOMER"];

            license.Product =
                values["PRODUCT"];

            license.MachineId =
                values["MACHINE_ID"];

            license.LicenseType =
                values["LICENSE_TYPE"];

            if (values.ContainsKey("FEATURES"))
                license.Features =
                    values["FEATURES"];

            license.Signature =
                signature;

            return license;
        }

        // =====================================================
        // Vérification RSA
        // =====================================================

        private bool VerifySignature(
            string data,
            string signature,
            string publicKey)
        {
            try
            {
                using (
                    RSACryptoServiceProvider rsa =
                    new RSACryptoServiceProvider(2048))
                {
                    rsa.FromXmlString(publicKey);

                    byte[] dataBytes =
                        Encoding.UTF8.GetBytes(data);

                    byte[] signatureBytes =
                        Convert.FromBase64String(
                            signature);

                    return rsa.VerifyData(
                        dataBytes,
                        CryptoConfig.MapNameToOID(
                            "SHA256"),
                        signatureBytes);
                }
            }
            catch
            {
                return false;
            }
        }

        // =====================================================
        // Lecture LICENSE.lic
        // =====================================================

        private Dictionary<string, string>
            ParseLicense(
                List<string> lines)
        {
            Dictionary<string, string> result =
                new Dictionary<string, string>(
                    StringComparer.OrdinalIgnoreCase);

            foreach (string line in lines)
            {
                int index =
                    line.IndexOf('=');

                if (index <= 0)
                    continue;

                string key =
                    line.Substring(
                        0,
                        index);

                string value =
                    line.Substring(
                        index + 1);

                result[key] = value;
            }

            return result;
        }

        // =====================================================
        // MACHINE ID
        // =====================================================

        private string GetMachineId()
        {
            string cpu =
                GetWmiValue(
                    "Win32_Processor",
                    "ProcessorId");

            string bios =
                GetWmiValue(
                    "Win32_BIOS",
                    "SerialNumber");

            string motherboard =
                GetWmiValue(
                    "Win32_BaseBoard",
                    "SerialNumber");

            string disk =
                GetDiskSerial();

            string raw =
                Normalize(cpu) +
                "|" +
                Normalize(bios) +
                "|" +
                Normalize(motherboard) +
                "|" +
                Normalize(disk);

            using (
                SHA256 sha =
                SHA256.Create())
            {
                byte[] bytes =
                    Encoding.UTF8.GetBytes(raw);

                byte[] hash =
                    sha.ComputeHash(bytes);

                StringBuilder result =
                    new StringBuilder();

                foreach (byte b in hash)
                {
                    result.Append(
                        b.ToString("X2"));
                }

                return result.ToString();
            }
        }

        // =====================================================
        // WMI
        // =====================================================

        private string GetWmiValue(
            string className,
            string propertyName)
        {
            try
            {
                using (
                    ManagementObjectSearcher searcher =
                    new ManagementObjectSearcher(
                        "SELECT " +
                        propertyName +
                        " FROM " +
                        className))
                {
                    foreach (
                        ManagementObject obj
                        in searcher.Get())
                    {
                        object value =
                            obj[propertyName];

                        if (value != null)
                        {
                            string result =
                                value.ToString().Trim();

                            if (!string.IsNullOrEmpty(
                                result))
                            {
                                return result;
                            }
                        }
                    }
                }
            }
            catch
            {
                // WMI peut ne pas retourner
                // certaines informations.
            }

            return "";
        }

        private string GetDiskSerial()
        {
            try
            {
                using (
                    ManagementObjectSearcher searcher =
                    new ManagementObjectSearcher(
                        "SELECT SerialNumber " +
                        "FROM Win32_DiskDrive " +
                        "WHERE Index = 0"))
                {
                    foreach (
                        ManagementObject obj
                        in searcher.Get())
                    {
                        object value =
                            obj["SerialNumber"];

                        if (value != null)
                        {
                            return value
                                .ToString()
                                .Trim();
                        }
                    }
                }
            }
            catch
            {
            }

            return "";
        }

        private string Normalize(
            string value)
        {
            if (string.IsNullOrEmpty(value))
                return "";

            return value
                .Trim()
                .ToUpperInvariant();
        }

        // =====================================================
        // FEATURES
        // =====================================================

        public bool HasFeature(
            LicenseData license,
            string feature)
        {
            if (license == null)
                return false;

            if (string.IsNullOrEmpty(
                license.Features))
                return false;

            string[] features =
                license.Features.Split(',');

            foreach (string item in features)
            {
                if (string.Equals(
                    item.Trim(),
                    feature,
                    StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }
    }

    // =========================================================
    // LICENCE DATA
    // =========================================================

    public class LicenseData
    {
        public string Product { get; set; }

        public string Customer { get; set; }

        public string MachineId { get; set; }

        public string LicenseType { get; set; }

        public string Features { get; set; }

        public string Signature { get; set; }
    }
}