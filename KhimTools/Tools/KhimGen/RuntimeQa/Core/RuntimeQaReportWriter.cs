using System;
using System.IO;
using System.Linq;
using System.Text;
using Newtonsoft.Json;
using KhimTools.RuntimeQa.Models;

namespace KhimTools.RuntimeQa.Core
{
    public static class RuntimeQaReportWriter
    {
        public static RuntimeQaReportPaths Write(QaRunResult run, string outputDirectory, bool preserveArtifacts = false)
        {
            if (run == null) throw new ArgumentNullException("run");
            string root = string.IsNullOrWhiteSpace(outputDirectory)
                ? Path.Combine(Path.GetTempPath(), "KhimTools", "RuntimeQA", run.RunId)
                : outputDirectory;
            Directory.CreateDirectory(root);
            run.ReportDirectory = root;
            string jsonPath = Path.Combine(root, "runtime-qa.json");
            string textPath = Path.Combine(root, "runtime-qa.txt");
            File.WriteAllText(jsonPath, JsonConvert.SerializeObject(run, Formatting.Indented), Encoding.UTF8);
            File.WriteAllText(textPath, BuildSummary(run), Encoding.UTF8);
            if (!preserveArtifacts)
            {
                foreach (QaFixtureResult fixture in run.Fixtures)
                    foreach (string artifact in fixture.Artifacts.ToList())
                    {
                        try
                        {
                            if (string.IsNullOrWhiteSpace(artifact)) continue;
                            if (Directory.Exists(artifact)) Directory.Delete(artifact, true);
                            else if (File.Exists(artifact)) File.Delete(artifact);
                        }
                        catch { }
                    }
            }
            return new RuntimeQaReportPaths { Directory = root, JsonPath = jsonPath, TextPath = textPath };
        }

        public static string BuildSummary(QaRunResult run)
        {
            var sb = new StringBuilder();
            sb.AppendLine("K-TOOLS RUNTIME QA");
            sb.AppendLine("REVIT: " + run.RevitVersion + " / EXE: " + (run.HostFileVersion ?? "NOT CAPTURED") + " / BUILD: " + (run.HostBuild ?? "NOT CAPTURED"));
            sb.AppendLine("CLR: " + (run.ClrVersion ?? "NOT CAPTURED"));
            sb.AppendLine("PAYLOAD MVID: " + (run.PayloadMvid ?? "NOT CAPTURED"));
            sb.AppendLine("PAYLOAD FILE SHA256: " + (run.PayloadFileSha256 ?? "NOT CAPTURED"));
            sb.AppendLine();
            sb.AppendLine("PASS:     " + run.Passed);
            sb.AppendLine("FAIL:     " + run.Failed);
            sb.AppendLine("BLOCKED:  " + run.Blocked);
            sb.AppendLine("SKIPPED:  " + run.Skipped);
            sb.AppendLine("NOT_RUN:  " + run.NotRun);
            sb.AppendLine("CERTIFICATION: " + (run.CertificationStatus ?? "INCOMPLETE"));
            sb.AppendLine("OPERATOR ATTESTATION - KHIM/JAYK NOT WORKING IN REVIT: " + Attestation(run.KhimNotWorkingInRevitAttested));
            sb.AppendLine("OPERATOR ATTESTATION - DETACHED DISPOSABLE QA COPY: " + Attestation(run.DisposableQaCopyAttested));
            sb.AppendLine("RUNTIME QA PREFLIGHT: " + (run.RuntimeQaPreflightPassed == null ? "NOT RUN" : run.RuntimeQaPreflightPassed.Value ? "PASS" : "BLOCKED"));
            if (!string.IsNullOrWhiteSpace(run.RuntimeQaPreflightMessage))
                sb.AppendLine("RUNTIME QA PREFLIGHT DETAILS: " + run.RuntimeQaPreflightMessage);
            sb.AppendLine("MODEL CLEAN AFTER QA: " + (run.ModelRollbackVerified == null ? "NOT RUN" : run.ModelRollbackVerified.Value ? "YES" : "NO"));
            if (!string.IsNullOrWhiteSpace(run.ModelRollbackMessage))
                sb.AppendLine("MODEL ROLLBACK DETAILS: " + run.ModelRollbackMessage);
            sb.AppendLine();
            foreach (QaFixtureResult fixture in run.Fixtures)
                sb.AppendLine(string.Format("{0,-10} {1,-36} {2,-8} {3}ms", fixture.Status, fixture.Name, fixture.FixtureId, (long)fixture.Duration.TotalMilliseconds));
            return sb.ToString();
        }

        private static string Attestation(bool? value)
        {
            return value == null ? "NOT AVAILABLE" : value.Value ? "YES" : "NO";
        }

        public sealed class RuntimeQaReportPaths
        {
            public string Directory { get; set; }
            public string JsonPath { get; set; }
            public string TextPath { get; set; }
        }
    }
}
