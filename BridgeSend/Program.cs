using System;
using System.Net;
using System.IO;

class BridgeSend
{
    static void Main(string[] args)
    {
        if (args.Length < 1) { Console.Error.WriteLine("Usage: BridgeSend <command> [payload_json]"); return; }
        string command = args[0];
        string payload = args.Length > 1 ? args[1] : "{}";

        int port = 9091;
        // Try to read port from bridge_state.json
        string statePath = ".gemini/bridge_state.json";
        if (File.Exists(statePath))
        {
            try {
                string json = File.ReadAllText(statePath);
                int start = json.IndexOf("\"port\":") + 7;
                int end = json.IndexOf(",", start);
                if (end == -1) end = json.IndexOf("}", start);
                string portStr = json.Substring(start, end - start).Trim();
                int.TryParse(portStr, out port);
            } catch {}
        }

        try
        {
            using (var client = new WebClient())
            {
                client.Headers[HttpRequestHeader.ContentType] = "application/json";
                string body = payload.Trim();
                if (body == "{}") body = "{\"command\":\"" + command + "\"}";
                else if (body.StartsWith("{")) body = "{\"command\":\"" + command + "\"," + body.Substring(1);

                string url = "http://127.0.0.1:" + port + "/";
                Console.WriteLine(client.UploadString(url, "POST", body));
            }
        }
        catch (Exception e) { Console.Error.WriteLine("Error sending request: " + e.Message); Environment.Exit(1); }
    }
}
