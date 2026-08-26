dans ClientInfo et dans l'application de client

reference > add 
System.Management


------------
dans LicenseGeneratorMater executer le code suivant une seule fois puis commenter le :

            using (  RSACryptoServiceProvider rsa =
        new RSACryptoServiceProvider(2048))
            {
                File.WriteAllText(
                    "PrivateKey.xml",
                    rsa.ToXmlString(true));

                File.WriteAllText(
                    "PublicKey.xml",
                    rsa.ToXmlString(false));
            }

            Console.WriteLine(
                "Clés générées.");

            Console.ReadKey();


            return;
			
-------------	
Ensuite :
PrivateKey.xml : reste chez toi. (placer dans le dossier de LicenseGeneratorMater)
PublicKey.xml : sera utilisé par l'application cliente.

-------------------------------------------------------------------------------------------------	


dans l'application de client :
ajouter 
LicenseKeys.cs
LicenseValidator.cs

placer LICENSE.lic

changer le nom de produit via app_name dans LicenseValidator

dans LicenseKeys : copier le contenu de PublicKey.xml (generer par LicenseGeneratorMater) dans la variable public const string PublicKey
fait  la verification dans OnStartup de la calss App.xaml.cs

ps : n'oublier pas
reference > add 
System.Management






---------------------------
web search rersult :

Oui. On peut faire **sans `LicenseCore`**, avec seulement **3 applications autonomes**, chacune contenant son propre code :

```text
1. ClientInfo.exe
       ↓
   PC_INFO.dat

2. LicenseGenerator.exe
       ↓
   LICENSE.lic

3. BourassTravel.exe
       ↓
   Vérification LICENSE.lic
```

C'est même plus simple pour un petit système de licence.

## 1. Structure

```text
BourassLicense
│
├── ClientInfo
│   └── Program.cs
│
├── LicenseGenerator
│   └── Program.cs
│
└── BourassTravel
    ├── App.xaml.cs
    └── LicenseValidator.cs
```

Aucune DLL `LicenseCore`.

---

# 2. ClientInfo.exe

Ajoute simplement la référence :

```text
System.Management
```

Puis `Program.cs` :

```csharp
using System;
using System.IO;
using System.Management;
using System.Security.Cryptography;
using System.Text;

namespace ClientInfo
{
    class Program
    {
        static void Main(string[] args)
        {
            Console.Title = "Bourass Travel - Client Info";

            Console.WriteLine("====================================");
            Console.WriteLine("       BOURASS TRAVEL");
            Console.WriteLine("       MACHINE INFORMATION");
            Console.WriteLine("====================================");
            Console.WriteLine();

            string cpu = GetWmiValue(
                "Win32_Processor",
                "ProcessorId");

            string bios = GetWmiValue(
                "Win32_BIOS",
                "SerialNumber");

            string motherboard = GetWmiValue(
                "Win32_BaseBoard",
                "SerialNumber");

            string disk = GetDiskSerial();

            string machineId =
                GenerateMachineId(
                    cpu,
                    bios,
                    motherboard,
                    disk);

            Console.WriteLine("CPU         : " + cpu);
            Console.WriteLine("BIOS        : " + bios);
            Console.WriteLine("Motherboard : " + motherboard);
            Console.WriteLine("Disk        : " + disk);

            Console.WriteLine();
            Console.WriteLine("MACHINE ID:");
            Console.WriteLine(machineId);
            Console.WriteLine();

            string file =
                Path.Combine(
                    Environment.CurrentDirectory,
                    "PC_INFO.dat");

            StringBuilder data =
                new StringBuilder();

            data.AppendLine(
                "PRODUCT=BOURASS_TRAVEL");

            data.AppendLine(
                "CPU=" + cpu);

            data.AppendLine(
                "BIOS=" + bios);

            data.AppendLine(
                "MOTHERBOARD=" + motherboard);

            data.AppendLine(
                "DISK=" + disk);

            data.AppendLine(
                "MACHINE_ID=" + machineId);

            File.WriteAllText(
                file,
                data.ToString(),
                Encoding.UTF8);

            Console.WriteLine(
                "Fichier créé :");

            Console.WriteLine(file);

            Console.WriteLine();
            Console.WriteLine(
                "Envoyez PC_INFO.dat à l'administrateur.");

            Console.ReadKey();
        }

        static string GetWmiValue(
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
                                return result;
                        }
                    }
                }
            }
            catch
            {
            }

            return "";
        }

        static string GetDiskSerial()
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
                            return value.ToString().Trim();
                    }
                }
            }
            catch
            {
            }

            return "";
        }

        static string GenerateMachineId(
            string cpu,
            string bios,
            string motherboard,
            string disk)
        {
            string raw =
                Normalize(cpu) + "|" +
                Normalize(bios) + "|" +
                Normalize(motherboard) + "|" +
                Normalize(disk);

            using (SHA256 sha =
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

        static string Normalize(string value)
        {
            if (string.IsNullOrEmpty(value))
                return "";

            return value.Trim()
                .ToUpperInvariant();
        }
    }
}
```

---

# 3. PC_INFO.dat

Le client obtiendra par exemple :

```text
PRODUCT=BOURASS_TRAVEL
CPU=BFEBFBFF000906EA
BIOS=ABC123456
MOTHERBOARD=XYZ987654
DISK=S4XXXXXXXX
MACHINE_ID=8F42A91C7D0E3A...
```

Il t'envoie ce fichier.

---

# 4. LicenseGenerator.exe

Ce programme possède :

```text
LicenseGenerator.exe
PrivateKey.xml
```

Il lit `PC_INFO.dat` et crée `LICENSE.lic`.

Ajoute `Program.cs` :

```csharp
using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace LicenseGenerator
{
    class Program
    {
        static void Main(string[] args)
        {
            Console.Title =
                "Bourass Travel - License Generator";

            Console.WriteLine(
                "====================================");

            Console.WriteLine(
                "       LICENSE GENERATOR");

            Console.WriteLine(
                "====================================");

            Console.WriteLine();

            Console.Write(
                "PC_INFO.dat : ");

            string pcFile =
                Console.ReadLine();

            if (!File.Exists(pcFile))
            {
                Console.WriteLine(
                    "Fichier introuvable.");

                Console.ReadKey();
                return;
            }

            if (!File.Exists("PrivateKey.xml"))
            {
                Console.WriteLine(
                    "PrivateKey.xml introuvable.");

                Console.ReadKey();
                return;
            }

            Dictionary<string, string> info =
                ReadFile(pcFile);

            if (!info.ContainsKey("MACHINE_ID"))
            {
                Console.WriteLine(
                    "MACHINE_ID absent.");

                Console.ReadKey();
                return;
            }

            Console.WriteLine();

            Console.WriteLine(
                "Machine ID :");

            Console.WriteLine(
                info["MACHINE_ID"]);

            Console.WriteLine();

            Console.Write(
                "Application : ");

            string app_name =
                Console.ReadLine();
				
            Console.Write(
                "Client : ");

            string customer =
                Console.ReadLine();

            Console.WriteLine();

            Console.WriteLine(
                "1 - Basic");

            Console.WriteLine(
                "2 - Professional");

            Console.WriteLine(
                "3 - Enterprise");

            Console.WriteLine();

            Console.Write(
                "Type : ");

            string choice =
                Console.ReadLine();

            string licenseType;
            string features;

            switch (choice)
            {
                case "2":

                    licenseType =
                        "Professional";

                    features =
                        "RESERVATION,USERS,SUPPLIERS,REPORTS";

                    break;

                case "3":

                    licenseType =
                        "Enterprise";

                    features =
                        "RESERVATION,USERS,SUPPLIERS,REPORTS,EXPORT";

                    break;

                default:

                    licenseType =
                        "Basic";

                    features =
                        "RESERVATION";

                    break;
            }

            StringBuilder data =
                new StringBuilder();

            data.AppendLine(
                "PRODUCT="+app_name);

            data.AppendLine(
                "CUSTOMER=" + customer);

            data.AppendLine(
                "MACHINE_ID=" +
                info["MACHINE_ID"]);

            data.AppendLine(
                "LICENSE_TYPE=" +
                licenseType);

            data.Append(
                "FEATURES=" +
                features);

            string privateKey =
                File.ReadAllText(
                    "PrivateKey.xml");

            string signature =
                Sign(
                    data.ToString(),
                    privateKey);

            string license =
                data.ToString() +
                Environment.NewLine +
                "SIGNATURE=" +
                signature;

            string output =
                Path.Combine(
                    Environment.CurrentDirectory,
                    "LICENSE.lic");

            File.WriteAllText(
                output,
                license,
                Encoding.UTF8);

            Console.WriteLine();

            Console.WriteLine(
                "Licence générée :");

            Console.WriteLine(output);

            Console.ReadKey();
        }

        static Dictionary<string, string>
            ReadFile(string file)
        {
            Dictionary<string, string> result =
                new Dictionary<string, string>(
                    StringComparer.OrdinalIgnoreCase);

            foreach (
                string line
                in File.ReadAllLines(file))
            {
                int index =
                    line.IndexOf('=');

                if (index <= 0)
                    continue;

                string key =
                    line.Substring(0, index);

                string value =
                    line.Substring(index + 1);

                result[key] = value;
            }

            return result;
        }

        static string Sign(
            string data,
            string privateKey)
        {
            using (
                RSACryptoServiceProvider rsa =
                new RSACryptoServiceProvider(2048))
            {
                rsa.FromXmlString(
                    privateKey);

                byte[] bytes =
                    Encoding.UTF8.GetBytes(data);

                byte[] signature =
                    rsa.SignData(
                        bytes,
                        CryptoConfig.MapNameToOID(
                            "SHA256"));

                return Convert.ToBase64String(
                    signature);
            }
        }
    }
}
```

---

# 5. Générer PrivateKey.xml et PublicKey.xml

Une seule fois.

Dans `LicenseGenerator` :

```csharp
using System;
using System.IO;
using System.Security.Cryptography;

class Program
{
    static void Main()
    {
        using (
            RSACryptoServiceProvider rsa =
            new RSACryptoServiceProvider(2048))
        {
            File.WriteAllText(
                "PrivateKey.xml",
                rsa.ToXmlString(true));

            File.WriteAllText(
                "PublicKey.xml",
                rsa.ToXmlString(false));
        }

        Console.WriteLine(
            "Clés générées.");

        Console.ReadKey();
    }
}
```

Tu exécutes cette opération **une seule fois**.

Ensuite :

```text
PrivateKey.xml
```

reste chez toi.

```text
PublicKey.xml
```

sera utilisé par l'application cliente.

---

# 6. Application BourassTravel

Ici, pas besoin de `LicenseCore`.

Ajoute directement :


LicenseKeys.cs :
using System;

namespace BourassTravel
{
    public static class LicenseKeys
    {
        public const string PublicKey =
@"<RSAKeyValue>
<Modulus>TON_MODULUS_ICI</Modulus>
<Exponent>AQAB</Exponent>
</RSAKeyValue>";
    }
}

-------------
```text
LicenseValidator.cs
```

using System;
using System.Collections.Generic;
using System.IO;
using System.Management;
using System.Security.Cryptography;
using System.Text;

namespace BourassTravel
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

---

# 7. Utilisation dans App.xaml.cs

Place `PublicKey.xml` dans ton projet et configure :

```text
Build Action = Embedded Resource
```

Puis :

```csharp
using System;
using System.IO;
using System.Windows;

namespace BourassTravel
{
    public partial class App : Application
    {
        protected override void OnStartup(
            StartupEventArgs e)
        {
            base.OnStartup(e);

            try
            {
                string licenseFile =
                    Path.Combine(
                        AppDomain.CurrentDomain.BaseDirectory,
                        "LICENSE.lic");

                LicenseValidator validator =
                    new LicenseValidator();

                LicenseData license =
                    validator.Validate(
                        licenseFile);

                // Licence valide
                Console.WriteLine(
                    "Client : " +
                    license.Customer);

                Console.WriteLine(
                    "Type : " +
                    license.LicenseType);

                // Exemple de fonctionnalité
                if (validator.HasFeature(
                    license,
                    "REPORTS"))
                {
                    // Autoriser les rapports
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "Licence invalide",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);

                Shutdown();
            }
        }
    }
}

---

## Résultat final

Tu as exactement le système demandé :

```text
                    CLIENT
                      │
                      ▼
              ┌────────────────┐
              │ ClientInfo.exe │
              └───────┬────────┘
                      │
                      ▼
                 PC_INFO.dat
                      │
                      │
                envoyé à toi
                      │
                      ▼
             ┌─────────────────────┐
             │ LicenseGenerator    │
             │                     │
             │ PrivateKey.xml      │
             └──────────┬──────────┘
                        │
                        ▼
                   LICENSE.lic
                        │
                        │
                  envoyé au client
                        │
                        ▼
             ┌─────────────────────┐
             │ BourassTravel.exe   │
             │                     │
             │ PublicKey intégré   │
             └──────────┬──────────┘
                        │
                  1. Signature ✓
                  2. Machine ID ✓
                  3. Produit ✓
                        │
                        ▼
                   APPLICATION
```

**Aucune expiration**, aucune connexion Internet et **aucun `LicenseCore.dll`**.

Une amélioration que je ferais avant de considérer cette version comme définitive est de remplacer le calcul strict `CPU + BIOS + carte mère + disque` par un mécanisme **3 composants sur 4**, car un changement de disque peut sinon rendre une licence perpétuelle inutilisable.
