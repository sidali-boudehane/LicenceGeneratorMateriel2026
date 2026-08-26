using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace LicenseGeneratorMater
{
    class Program
    {
        static void Main(string[] args)
        {
            //utiliser Une seule fois. pui commenter jusqu'a return
        //    using (  RSACryptoServiceProvider rsa =
        //new RSACryptoServiceProvider(2048))
        //    {
        //        File.WriteAllText(
        //            "PrivateKey.xml",
        //            rsa.ToXmlString(true));

        //        File.WriteAllText(
        //            "PublicKey.xml",
        //            rsa.ToXmlString(false));
        //    }

        //    Console.WriteLine(
        //        "Clés générées.");

        //    Console.ReadKey();


        //    return;


            Console.Title =
                "License Generator";

            Console.WriteLine(
                "====================================");

            Console.WriteLine(
                "       LICENSE GENERATOR");

            Console.WriteLine(
                "====================================");

            Console.WriteLine();

            //Console.Write(
            //    "PC_INFO.dat : ");

            //string pcFile =  Console.ReadLine();

            string pcFile = AppDomain.CurrentDomain.BaseDirectory + "\\PC_INFO.dat";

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