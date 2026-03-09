using System;
using System.IO;
using System.Linq;

class AnalyzeLog
{
    static void Main()
    {
        string logPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Unity", "Editor", "Editor.log");
        if (!File.Exists(logPath)) { Console.WriteLine("Status: NoLog"); return; }

        try
        {
            using (var fs = new FileStream(logPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (var reader = new StreamReader(fs))
            {
                if (fs.Length > 20000) fs.Seek(-20000, SeekOrigin.End);
                string logs = reader.ReadToEnd();

                if (logs.Contains("Compiling Scripts...") && !logs.Contains("Finished compiling scripts"))
                {
                    Console.WriteLine("Status: Compiling");
                    return;
                }

                if (logs.Contains("error CS") || logs.Contains("Compilation failed"))
                {
                    Console.WriteLine("Status: Error");
                    // Extract the last few errors
                    var lines = logs.Split(new string[] { "\n" }, StringSplitOptions.None);
                    var errors = lines.Where(l => l.Contains("error CS")).Reverse().Take(5);
                    foreach(var err in errors) Console.WriteLine("Error: " + err.Trim());
                    return;
                }

                Console.WriteLine("Status: Ready");
            }
        }
        catch (Exception e) { Console.Error.WriteLine("Error analyzing log: " + e.Message); }
    }
}
