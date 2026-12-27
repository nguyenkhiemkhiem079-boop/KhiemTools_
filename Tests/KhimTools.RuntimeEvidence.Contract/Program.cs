using KhimTools.RuntimeQa.Models;
using KhimTools.RuntimeQa.Core;
using System.Security.Cryptography;
using Newtonsoft.Json.Linq;

var root = Directory.CreateTempSubdirectory("ktool-evidence-");
try
{
    var run = new QaRunResult { RunId = "portable-fixture", RevitVersion = "synthetic" };
    if (!RuntimeQaReportWriter.BuildSummary(run).Contains("NOT CAPTURED"))
        throw new InvalidDataException("Missing host evidence should remain explicit");
    run.CaptureHostEvidence("synthetic-build");
    var output = RuntimeQaReportWriter.Write(run, root.FullName, true);
    var json = JObject.Parse(File.ReadAllText(output.JsonPath));
    var summary = File.ReadAllText(output.TextPath);
    var assembly = typeof(QaRunResult).Assembly;
    string hash = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(assembly.Location)));
    var expected = new Dictionary<string, string>
    {
        ["HostBuild"] = "synthetic-build",
        ["ClrVersion"] = Environment.Version.ToString(),
        ["PayloadMvid"] = assembly.ManifestModule.ModuleVersionId.ToString("D"),
        ["PayloadFileSha256"] = hash,
    };
    foreach (var pair in expected)
        if ((string)json[pair.Key] != pair.Value || !summary.Contains(pair.Value))
            throw new InvalidDataException(pair.Key);
    if (summary.Contains(assembly.Location) || (int)json["Passed"] != 0)
        throw new InvalidDataException("Unexpected path disclosure or fabricated fixture result");
    Console.WriteLine("Portable report serialization PASS. No Revit host was launched.");
}
finally { root.Delete(true); }
