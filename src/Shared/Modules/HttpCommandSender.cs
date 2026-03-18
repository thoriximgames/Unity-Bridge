using System;
using System.Net.Http;
using System.Text;
using UnityBridge.Protocol;

namespace UnityBridge.Modules
{
    public class HttpCommandSender : ICommandSender
    {
        private static readonly HttpClient _httpClient = new HttpClient();

        public string SendCommand(int port, string command, string payload)
        {
            try
            {
                string body = payload.Trim();
                if (body == "{}") body = "{\"command\":\"" + command + "\"}";
                else if (body.StartsWith("{")) body = "{\"command\":\"" + command + "\"," + body.Substring(1);

                string url = "http://127.0.0.1:" + port + "/";
                var content = new StringContent(body, Encoding.UTF8, "application/json");
                
                // Using Result here for simplicity in a CLI context, 
                // though async would be better for a GUI or web app.
                var response = _httpClient.PostAsync(url, content).Result;
                return response.Content.ReadAsStringAsync().Result;
            }
            catch (Exception e)
            {
                return "Error sending request: " + (e.InnerException?.Message ?? e.Message);
            }
        }
    }
}