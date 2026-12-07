using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Net;

namespace Msp2AssetScraper
{
    internal class Program
    {
        private static int savedAssets = 0;

        static void Main(string[] args)
        {
            HttpWebRequest.DefaultWebProxy = new WebProxy();
            Console.Title = "MSP2 Asset Scraper v1.0 | Khora";
            MainAsync().GetAwaiter().GetResult();
        }

        private static void EndProcess()
            => Process.GetCurrentProcess().Kill();

        private static async Task DownloadBundleTask(string path, string assetName)
            => await Task.Run(async () =>
            {
                try
                {
                    if(assetName.EndsWith(".png"))
                        assetName = assetName.Replace(".png", "_preview");

                    var assetBytes = await MSP2.Server.GetAssetPreviewBytesAsync(assetName);

                    if(!(assetBytes is null))
                    {
                        File.WriteAllBytes($@"{path}\{assetName}.bundle", assetBytes);
                        savedAssets = savedAssets + 1;
                    }
                }
                catch(Exception)
                {
                }
            });


        private static async Task MainAsync()
        {
        Main:
            Console.WriteLine("Verifying tool ...");
            await Task.Delay(1000);
            var fingerPrintUUID = UUID.GenerateKey(Environment.OSVersion.ToString() + Environment.UserName + Environment.MachineName + "msp2assetscraperv1");

            if(fingerPrintUUID is null)
                EndProcess();

            if(!File.Exists($"{fingerPrintUUID}.zen"))
            {
                Console.WriteLine($"Please paste keyCode to the developer for a keyFile in return to gain access:\n{fingerPrintUUID}");
                Console.ReadKey();
                EndProcess();
            }
            else
            {
                var keyAuth = File.ReadAllText($"{fingerPrintUUID}.zen");

                if(keyAuth.Length < fingerPrintUUID.Length)
                    EndProcess();

                for(int i = 0; i < keyAuth.Length; i++)
                {
                    var isHex = (keyAuth[i] >= '0' && keyAuth[i] <= '9') ||
                     (keyAuth[i] >= 'a' && keyAuth[i] <= 'f') ||
                     (keyAuth[i] >= 'A' && keyAuth[i] <= 'F');

                    if(!isHex)
                        EndProcess();
                }
            }

            savedAssets = 0;
            Console.Clear();
            Console.WriteLine(@"Welcome! With this tool, you can search for items within a range of IDs you provide, and download their preview asset!
You can also filter items to save by tagsIds!
To begin, please login to a noob account of some sort.");

            Console.Write("\nBotName => ");
            string user = Console.ReadLine();

            Console.Write("BotPwd => ");
            string pwd = Console.ReadLine();

            Console.Write("Server => ");
            string server = Console.ReadLine().ToUpper();

            if(string.IsNullOrEmpty(user) || string.IsNullOrEmpty(pwd) || string.IsNullOrEmpty(server))
            {
                Console.Clear();
                goto Main;
            }

            Console.WriteLine("\nRetrieving Endpoints ...");
            await MSP2.Server.InitEndpoints(server);

            if(!MSP2.Server.EndpointsAvailable())
            {
                Console.WriteLine($"Unable to initiate endpoints for server => {server}\nPress any key to retry ...");
                Console.ReadKey();
                Console.Clear();
                goto Main;
            }

            Console.WriteLine("Attempting Login ...");

            if(!await MSP2.Server.LoginConnectAsync(user, pwd))
            {
                Console.WriteLine("There was an issue logging into the account :(\nPress any key to retry ...");
                Console.ReadKey();
                Console.Clear();
                goto Main;
            }

            Console.WriteLine("\nSuccess! Now you can enter a range of IDs (Up to 1k at once):\n");
            Console.Write("FromID => ");
            int fromId = int.Parse(Console.ReadLine());

            Console.Write("ToID => ");
            int toId = int.Parse(Console.ReadLine());

            if((toId - fromId) > 1000)
            {
                Console.WriteLine("Please make sure you're searching up to 1k items at a time.\nPress any key to retry ...");
                Console.ReadKey();
                Console.Clear();
                goto Main;
            }

            Console.Write("FilterByTagID(s) => ");
            JArray tagFilterList = new JArray(Console.ReadLine().Trim().Split(',').Where(tag => !string.IsNullOrEmpty(tag)));

            // Set up a list to generate the numbers to an array to then search for items.
            var itemIdList = new List<int>();

            for(int i = fromId; i < toId; i++)
                itemIdList.Add(i);

            // Start the item search
            Console.WriteLine("\nRetrieving Item Data ...");
            var itemData = await MSP2.Server.GetCuratedItemsDataAsync(itemIdList.ToArray());
            
            if(itemData is null || itemData.Count is 0)
            {
                Console.WriteLine("No item data was found, or there was an error. Please try again with a new range of IDs to search.\nPress any key to retry ...");
                Console.ReadKey();
                Console.Clear();
                goto Main;
            }

            Console.Write("Save additional item data in a JSON file? [y/n]: ");
            string ans = Console.ReadLine();

            // Make sure a separate directory is set for the item preview files to be placed in.
            var nowStr = DateTime.UtcNow.ToString("MMddyyyy-HH-mm-ss");

            if(!Directory.Exists(nowStr))
                Directory.CreateDirectory(nowStr);

            if(ans.ToLower() is "y")
                // Save the data in background whilst
                Parallel.For(0, itemData.Count, i => File.WriteAllText($@"{nowStr}\{(itemData[i]["graphicsResourceIdentifier"].Value<string>().ToLower().Split('?')[0].EndsWith(".png") ? Path.GetFileNameWithoutExtension(itemData[i]["graphicsResourceIdentifier"].Value<string>().Split('?')[0]) : itemData[i]["graphicsResourceIdentifier"].Value<string>().Split('?')[0])}.json", itemData[i].ToString()));

            var itemDataFiltered = itemData.Cast<JObject>().Where(item => item.ContainsKey("additionalData")).ToList();
            Console.WriteLine($@"Found a total of {itemDataFiltered.Count}/{itemIdList.Count} items w/Assets from the provided range of IDs.

Downloading Preview Assets{(tagFilterList.Count > 0 ? " [W/TAG FILTER]" : "")} (May take up to a few mins) ...");

            var taskList = new List<Task>();

            // Loop through each itemData that was found, and download the preview asset bytes.
            foreach(var item in itemDataFiltered)
                if(item["additionalData"]["NebulaData"].Value<JObject>().ContainsKey("Snapshot"))
                {
                    if(item["tags"].Value<JArray>().Where(tag => tagFilterList.ToString().Contains("\"" + tag["id"].Value<string>() + "\"")).Any())
                        continue;

                    var assetSnapshot = item["additionalData"]["NebulaData"]["Snapshot"].Value<string>();
                    taskList.Add(DownloadBundleTask(nowStr, assetSnapshot));
                }

            await Task.WhenAll(taskList);
            Console.WriteLine($@"Successfully saved {taskList.Where(task => task.IsCompleted && !task.IsFaulted && !task.IsCanceled && task.Exception is null).Count()}/{itemDataFiltered.Count} found item assets{(tagFilterList.Count > 0 ? " w/tag filters" : "")} to '{Directory.GetCurrentDirectory()}\{nowStr}' !");
            await Task.Delay(-1);
        }
    }
}
