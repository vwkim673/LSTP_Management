using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Threading;
using System.Threading.Tasks;


namespace LTSP_Management
{
    public static class RetrieveManager
    {
        private const int FtpTimeoutMs = 15000;
        private const int BufferSize = 81920;

        // location 별 동시 실행 1개만 허용
        private static readonly ConcurrentDictionary<string, SemaphoreSlim> _locationLocks =
            new ConcurrentDictionary<string, SemaphoreSlim>(StringComparer.OrdinalIgnoreCase);

        public static void TryStartRetrieve(string location)
        {
            if (string.IsNullOrWhiteSpace(location))
                return;

            // fire-and-forget
            Task.Run(() => RetrieveAsync(location));
        }

        private static async Task RetrieveAsync(string location)
        {
            var sem = _locationLocks.GetOrAdd(location, _ => new SemaphoreSlim(1, 1));

            // 이미 같은 location 작업이 돌고 있으면 중복 실행 방지
            if (!await sem.WaitAsync(0))
            {
                Form1.DebugTextBox.UpdateDebugWindow(location + " retrieve already running. Skip.");
                return;
            }

            try
            {
                var cfg = GetLocationConfig(location);
                if (cfg == null)
                {
                    Form1.DebugTextBox.UpdateDebugWindow("Unknown location: " + location);
                    return;
                }

                string lastSaveFilename = cfg.GetLastSaveFilename();
                string lastRetrievedFilename = cfg.GetLastRetrievedFilename();

                if (string.IsNullOrWhiteSpace(lastSaveFilename))
                {
                    Form1.DebugTextBox.UpdateDebugWindow(location + " last save filename is empty.");
                    return;
                }

                if (string.Equals(lastRetrievedFilename, lastSaveFilename, StringComparison.OrdinalIgnoreCase))
                {
                    Form1.DebugTextBox.UpdateDebugWindow(location + " Filename update has not been made!");
                    return;
                }

                SetRetrieveState(location, false, true);

                Form1.DebugTextBox.UpdateDebugWindow(location + " Retrieving file: " + lastSaveFilename);

                var splitData = lastSaveFilename.Split('/');
                if (splitData.Length < 5)
                {
                    Form1.DebugTextBox.UpdateDebugWindow(location + " Error in parsing appID from path: " + lastSaveFilename);
                    return;
                }

                string appId = splitData[4];
                Form1.DebugTextBox.UpdateDebugWindow(location + " AppID: " + appId);

                string saveDir = Path.Combine(cfg.SavePath, appId);
                Directory.CreateDirectory(saveDir);

                string targetDirectory = Path.GetDirectoryName(lastSaveFilename);
                if (string.IsNullOrEmpty(targetDirectory))
                    targetDirectory = "";

                targetDirectory = targetDirectory.Replace("\\", "/");

                string targetFilename = Path.GetFileName(lastSaveFilename);

                IEnumerable<string> files = cfg.BuildTargetFiles(targetFilename);
                foreach (string file in files)
                {
                    string ftpUrl = BuildFtpUrl(cfg.Ip, targetDirectory, file);
                    string localPath = Path.Combine(saveDir, file);

                    Form1.DebugTextBox.UpdateDebugWindow(location + " Retrieving from " + ftpUrl + " to " + localPath);

                    /*
                    await DownloadFileWithWebClientAsync(
                        ftpUrl,
                        localPath,
                        "ftpuser",
                        "seoho");
                    */
                    
                    await DownloadFileFromFtpAsync(
                        ftpUrl,
                        localPath,
                        "ftpuser",
                        "seoho",
                        FtpTimeoutMs);
                    
                    if (File.Exists(localPath))
                        Form1.DebugTextBox.UpdateDebugWindow(location + " Success in retrieval of " + file);
                    else
                        Form1.DebugTextBox.UpdateDebugWindow(location + " Failed in retrieval of " + file);
                }

                cfg.SetLastRetrievedFilename(lastSaveFilename);
                Form1.DebugTextBox.UpdateDebugWindow(location + " Retrieval completed.");
            }
            catch (Exception ex)
            {
                Form1.DebugTextBox.UpdateDebugWindow("Error in retrieval: " + location + " , " + ex.Message);
            }
            finally
            {
                SetRetrieveState(location, true, false);
                sem.Release();
            }
        }

        private static string BuildFtpUrl(string ip, string directory, string file)
        {
            string dir = (directory ?? "").Trim('/');
            string name = (file ?? "").Trim('/');

            if (string.IsNullOrEmpty(dir))
                return "ftp://" + ip + "//" + name;

            return "ftp://" + ip + "//" + dir + "/" + name;
        }
        private static Task DownloadFileWithWebClientAsync(
            string ftpUrl,
            string localPath,
            string username,
            string password)
        {
            return Task.Run(() =>
            {
                using (var client = new WebClient())
                {
                    client.Credentials = new NetworkCredential(username, password);
                    client.DownloadFile(ftpUrl, localPath);
                }
            });
        }
        private static async Task DownloadFileFromFtpAsync(
            string ftpUrl,
            string localPath,
            string username,
            string password,
            int timeoutMs)
        {

            //Form1.DebugTextBox.UpdateDebugWindow("Starting FTP download: " + ftpUrl);
            //Form1.DebugTextBox.UpdateDebugWindow("[" + ftpUrl + "]");
            //Form1.DebugTextBox.UpdateDebugWindow("LEN=" + ftpUrl.Length);

            var request = (FtpWebRequest)WebRequest.Create(ftpUrl);
            request.Method = WebRequestMethods.Ftp.DownloadFile;
            request.Credentials = new NetworkCredential(username, password);
            request.UseBinary = true;
            request.KeepAlive = false;
            request.Proxy = null;
            request.UsePassive = true;
            request.Timeout = timeoutMs;
            request.ReadWriteTimeout = timeoutMs;

            using (var response = (FtpWebResponse)await Task.Factory.FromAsync(
                request.BeginGetResponse,
                request.EndGetResponse,
                null))
            using (var responseStream = response.GetResponseStream())
            {
                if (responseStream == null)
                    throw new IOException("FTP response stream is null.");

                using (var fileStream = new FileStream(
                    localPath,
                    FileMode.Create,
                    FileAccess.Write,
                    FileShare.None,
                    BufferSize,
                    true))
                {
                    await responseStream.CopyToAsync(fileStream);
                }
            }
        }

        private static LocationConfig GetLocationConfig(string location)
        {
            switch (location)
            {
                case "FRONT_LEFT":
                    return new LocationConfig
                    {
                        Location = location,
                        Ip = GlobalVar.FLZ_ip.ToString(),
                        SavePath = GlobalVar.FLZ_save_path,
                        GetLastSaveFilename = () => GlobalVar.FLZ_last_save_filename,
                        GetLastRetrievedFilename = () => GlobalVar.FLZ_last_retrieved_filename,
                        SetLastRetrievedFilename = v => GlobalVar.FLZ_last_retrieved_filename = v,
                        BuildTargetFiles = baseName => BuildNormalFiles(baseName)
                    };

                case "FRONT_RIGHT":
                    return new LocationConfig
                    {
                        Location = location,
                        Ip = GlobalVar.FRZ_ip.ToString(),
                        SavePath = GlobalVar.FRZ_save_path,
                        GetLastSaveFilename = () => GlobalVar.FRZ_last_save_filename,
                        GetLastRetrievedFilename = () => GlobalVar.FRZ_last_retrieved_filename,
                        SetLastRetrievedFilename = v => GlobalVar.FRZ_last_retrieved_filename = v,
                        BuildTargetFiles = baseName => BuildNormalFiles(baseName)
                    };

                case "CENTER_LEFT":
                    return new LocationConfig
                    {
                        Location = location,
                        Ip = GlobalVar.CLZ_ip.ToString(),
                        SavePath = GlobalVar.CLZ_save_path,
                        GetLastSaveFilename = () => GlobalVar.CLZ_last_save_filename,
                        GetLastRetrievedFilename = () => GlobalVar.CLZ_last_retrieved_filename,
                        SetLastRetrievedFilename = v => GlobalVar.CLZ_last_retrieved_filename = v,
                        BuildTargetFiles = baseName => BuildNormalFiles(baseName)
                    };

                case "CENTER_RIGHT":
                    return new LocationConfig
                    {
                        Location = location,
                        Ip = GlobalVar.CRZ_ip.ToString(),
                        SavePath = GlobalVar.CRZ_save_path,
                        GetLastSaveFilename = () => GlobalVar.CRZ_last_save_filename,
                        GetLastRetrievedFilename = () => GlobalVar.CRZ_last_retrieved_filename,
                        SetLastRetrievedFilename = v => GlobalVar.CRZ_last_retrieved_filename = v,
                        BuildTargetFiles = baseName => BuildNormalFiles(baseName)
                    };

                case "FRONT_CPS1":
                    return new LocationConfig
                    {
                        Location = location,
                        Ip = GlobalVar.ZB1_CPS_ip.ToString(),
                        SavePath = GlobalVar.ZB1_CPS_save_path,
                        GetLastSaveFilename = () => GlobalVar.ZB1_CPS_last_save_filename,
                        GetLastRetrievedFilename = () => GlobalVar.ZB1_CPS_last_retrieved_filename,
                        SetLastRetrievedFilename = v => GlobalVar.ZB1_CPS_last_retrieved_filename = v,
                        BuildTargetFiles = baseName => new[] { baseName }
                    };

                case "FRONT_CPS2":
                    return new LocationConfig
                    {
                        Location = location,
                        Ip = GlobalVar.ZB2_CPS_ip.ToString(),
                        SavePath = GlobalVar.ZB2_CPS_save_path,
                        GetLastSaveFilename = () => GlobalVar.ZB2_CPS_last_save_filename,
                        GetLastRetrievedFilename = () => GlobalVar.ZB2_CPS_last_retrieved_filename,
                        SetLastRetrievedFilename = v => GlobalVar.ZB2_CPS_last_retrieved_filename = v,
                        BuildTargetFiles = baseName => new[] { baseName }
                    };

                case "FRONT_CPS3":
                    return new LocationConfig
                    {
                        Location = location,
                        Ip = GlobalVar.ZB3_CPS_ip.ToString(),
                        SavePath = GlobalVar.ZB3_CPS_save_path,
                        GetLastSaveFilename = () => GlobalVar.ZB3_CPS_last_save_filename,
                        GetLastRetrievedFilename = () => GlobalVar.ZB3_CPS_last_retrieved_filename,
                        SetLastRetrievedFilename = v => GlobalVar.ZB3_CPS_last_retrieved_filename = v,
                        BuildTargetFiles = baseName => new[] { baseName }
                    };

                default:
                    return null;
            }
        }

        private static IEnumerable<string> BuildNormalFiles(string targetFilename)
        {
            if (!(GlobalVar.Enable_Save_Logs && GlobalVar.ENABLE_SAVE_LOG_BIT))
            {
                return new string[0];
            }

            return new[]
            {
            targetFilename + ".svo2",
            targetFilename + ".tar.gz"
        };
        }

        private static void SetRetrieveState(string location, bool retrieveCompleted, bool threadOn)
        {
            switch (location)
            {
                case "FRONT_LEFT":
                    GlobalVar.FLZ_sVar.bRetrieve_Completed = retrieveCompleted;
                    GlobalVar.FLZ_Retrieve_thread_on = threadOn;
                    break;

                case "FRONT_RIGHT":
                    GlobalVar.FRZ_sVar.bRetrieve_Completed = retrieveCompleted;
                    GlobalVar.FRZ_Retrieve_thread_on = threadOn;
                    break;

                case "CENTER_LEFT":
                    GlobalVar.CLZ_sVar.bRetrieve_Completed = retrieveCompleted;
                    GlobalVar.CLZ_Retrieve_thread_on = threadOn;
                    break;

                case "CENTER_RIGHT":
                    GlobalVar.CRZ_sVar.bRetrieve_Completed = retrieveCompleted;
                    GlobalVar.CRZ_Retrieve_thread_on = threadOn;
                    break;

                case "FRONT_CPS1":
                    GlobalVar.ZB1_CPS_sVar.bRetrieve_Completed = retrieveCompleted;
                    GlobalVar.ZB1_CPS_Retrieve_thread_on = threadOn;
                    break;

                case "FRONT_CPS2":
                    GlobalVar.ZB2_CPS_sVar.bRetrieve_Completed = retrieveCompleted;
                    GlobalVar.ZB2_CPS_Retrieve_thread_on = threadOn;
                    break;

                case "FRONT_CPS3":
                    GlobalVar.ZB3_CPS_sVar.bRetrieve_Completed = retrieveCompleted;
                    GlobalVar.ZB3_CPS_Retrieve_thread_on = threadOn;
                    break;
            }
        }

        private sealed class LocationConfig
        {
            public string Location { get; set; }
            public string Ip { get; set; }
            public string SavePath { get; set; }
            public Func<string> GetLastSaveFilename { get; set; }
            public Func<string> GetLastRetrievedFilename { get; set; }
            public Action<string> SetLastRetrievedFilename { get; set; }
            public Func<string, IEnumerable<string>> BuildTargetFiles { get; set; }
        }
    }
}
