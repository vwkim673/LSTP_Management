using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Resources;
using System.Text;
using System.Threading.Tasks;

namespace LTSP_Management
{
    public static class SvoUtil
    {
        private static readonly HttpClient _http = new HttpClient()
        {
            //Timeout of 30 seconds.
            Timeout = TimeSpan.FromSeconds(30)
        };

        public static async Task<bool> DownloadSvo(string loc, string ip, string appName, string fileName, string localPath)
        {
            try
            {
                string url = $"http://{ip}/{appName}/{fileName}";
                Form1.DebugTextBox.UpdateDebugWindow("Retrieving from " + loc + " url: " + url);

                // 괄호와 중괄호를 사용하는 기존 방식으로 수정
                using (var response = await _http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead))
                {
                    response.EnsureSuccessStatusCode();

                    using (var remoteStream = await response.Content.ReadAsStreamAsync())
                    {
                        using (var localStream = new FileStream(localPath, FileMode.Create, FileAccess.Write, FileShare.None, 8192, true))
                        {
                            await remoteStream.CopyToAsync(localStream);
                        }
                    }
                }
                return true;
            }
            catch (Exception ex)
            {
                Form1.DebugTextBox.UpdateDebugWindow("Failed to download: " + ex.Message);
                return false;
            }
        }
    }
}
