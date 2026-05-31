using System;
using System.IO;
using System.Net;
using System.Web;
using System.Web.Script.Serialization;

namespace IMS.Web
{
    public partial class WebForm1 : System.Web.UI.Page
    {
        protected string VideoJson = "null";
        protected string PlayToken = "";
        protected string LoadingMessage = "正在获取视频信息...";

        protected void Page_Load(object sender, EventArgs e)
        {
            Response.ContentType = "text/html; charset=utf-8";

            var baseUrl = System.Configuration.ConfigurationManager.AppSettings["VideoHub:BaseUrl"] ?? "http://localhost:5173";
            var apiKey = System.Configuration.ConfigurationManager.AppSettings["VideoHub:ApiKey"] ?? "";
            var videoId = Request.QueryString["id"];

            if (string.IsNullOrWhiteSpace(videoId))
            {
                LoadingMessage = "请通过 URL 参数 ?id=视频GUID 指定视频";
                return;
            }

            if (string.IsNullOrWhiteSpace(apiKey) || apiKey.Contains("填这里"))
            {
                VideoJson = "{\"error\":\"API Key 未配置，请修改 Web.config\"}";
                LoadingMessage = "配置错误";
                return;
            }

            try
            {
                // Step 1: Register a short-lived play token (server-side, API key never leaves server)
                var token = RegisterPlayToken(baseUrl, apiKey, videoId);
                PlayToken = token;

                // Step 2: Get video info
                var json = CallApi($"{baseUrl}/api/player/video/{Uri.EscapeDataString(videoId)}?apikey={Uri.EscapeDataString(apiKey)}");

                var serializer = new JavaScriptSerializer();
                var video = serializer.Deserialize<dynamic>(json);

                if (video["PlayUrl"] == null && video["Status"] != null)
                    LoadingMessage = GetStatusMessage(video["Status"]);

                // Replace the PlayUrl to use token instead of apikey
                // Strip existing apikey param and add token param
                if (video["PlayUrl"] != null)
                {
                    var playUrl = (string)video["PlayUrl"];
                    // Remove apikey from URL, add token instead
                    var idx = playUrl.IndexOf("apikey=");
                    if (idx > 0)
                    {
                        var ampIdx = playUrl.IndexOf("&", idx);
                        playUrl = ampIdx > 0
                            ? playUrl.Substring(0, idx - 1) + playUrl.Substring(ampIdx)
                            : playUrl.Substring(0, idx - 1);
                    }
                    playUrl = playUrl.TrimEnd('?', '&');
                    var sep = playUrl.Contains("?") ? '&' : '?';
                    playUrl = $"{playUrl}{sep}token={token}";

                    video["PlayUrl"] = playUrl;
                }

                VideoJson = serializer.Serialize(video).Replace("\n", "").Replace("\r", "");
            }
            catch (WebException ex)
            {
                VideoJson = FormatError(ex);
                LoadingMessage = "加载失败";
            }
            catch (Exception ex)
            {
                VideoJson = "{\"error\":\"" + SafeStr(ex.Message) + "\"}";
                LoadingMessage = "加载失败";
            }
        }

        private string RegisterPlayToken(string baseUrl, string apiKey, string videoId)
        {
            try
            {
                var json = $"{{\"ApiKey\":\"{apiKey}\",\"VideoId\":\"{videoId}\",\"ExpiryMinutes\":30}}";
                var request = WebRequest.Create($"{baseUrl}/api/player/register-token") as HttpWebRequest;
                request.Method = "POST";
                request.ContentType = "application/json";
                request.Timeout = 10000;

                using (var writer = new StreamWriter(request.GetRequestStream()))
                {
                    writer.Write(json);
                }

                using (var response = request.GetResponse() as HttpWebResponse)
                using (var reader = new StreamReader(response.GetResponseStream()))
                {
                    var result = reader.ReadToEnd();
                    var serializer = new JavaScriptSerializer();
                    var obj = serializer.Deserialize<dynamic>(result);
                    return obj["token"] ?? "";
                }
            }
            catch
            {
                // Fallback: if token registration fails, return empty
                return "";
            }
        }

        private static string CallApi(string url)
        {
            var request = WebRequest.Create(url) as HttpWebRequest;
            request.Method = "GET";
            request.Timeout = 15000;
            using (var response = request.GetResponse() as HttpWebResponse)
            using (var reader = new StreamReader(response.GetResponseStream()))
            {
                return reader.ReadToEnd();
            }
        }

        private static string FormatError(WebException ex)
        {
            var msg = ex.Message;
            var httpResp = ex.Response as HttpWebResponse;
            if (httpResp != null)
            {
                using (var reader = new StreamReader(httpResp.GetResponseStream()))
                {
                    var errJson = reader.ReadToEnd();
                    try
                    {
                        var err = new JavaScriptSerializer().Deserialize<dynamic>(errJson);
                        msg = err["message"] ?? err["Message"] ?? msg;
                    }
                    catch { }
                }
            }
            return "{\"error\":\"" + SafeStr(msg) + "\"}";
        }

        private static string GetStatusMessage(dynamic status)
        {
            string s = status as string;
            if (s == "Pending") return "视频等待转码中...";
            if (s == "Transcoding") return "视频正在转码中...";
            if (s == "Failed") return "视频转码失败";
            return "视频暂不可播放";
        }

        private static string SafeStr(string s)
        {
            return s.Replace("\\", "\\\\").Replace("\"", "\\\"")
                    .Replace("\n", "\\n").Replace("\r", "")
                    .Replace("/", "\\/");
        }
    }
}
