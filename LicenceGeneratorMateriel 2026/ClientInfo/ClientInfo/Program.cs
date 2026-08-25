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