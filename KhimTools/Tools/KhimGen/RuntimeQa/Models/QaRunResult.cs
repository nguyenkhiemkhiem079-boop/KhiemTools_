using System;
using System.Collections.Generic;
using System.Linq;

namespace KhimTools.RuntimeQa.Models
{
    public sealed class QaRunResult
    {
        public string RunId { get; set; }
        public string KToolsVersion { get; set; }
        public string GitCommit { get; set; }
        public string RevitVersion { get; set; }
        public string HostFileVersion { get; set; }
        public string HostBuild { get; set; }
        public string ClrVersion { get; set; }
        public string PayloadMvid { get; set; }
        public string PayloadFileSha256 { get; set; }

        // Only called after a successful disposable-model preflight. Never log paths.
        internal void CaptureHostEvidence(string build)
        {
            HostBuild = build;
            ClrVersion = Environment.Version.ToString();
            var assembly = typeof(QaRunResult).Assembly;
            PayloadMvid = assembly.ManifestModule.ModuleVersionId.ToString("D");
            try
            {
                using (var process = System.Diagnostics.Process.GetCurrentProcess())
                using (var module = process.MainModule)
                {
                    var v = module.FileVersionInfo;
                    HostFileVersion = new Version(v.FileMajorPart, v.FileMinorPart, v.FileBuildPart, v.FilePrivatePart).ToString();
                }
            }
            catch (Exception ex) { HostFileVersion = "unavailable: " + ex.GetType().Name; }
            try
            {
                using (var stream = System.IO.File.OpenRead(assembly.Location))
                using (var sha = System.Security.Cryptography.SHA256.Create())
                    PayloadFileSha256 = BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "");
            }
            catch (Exception ex) { PayloadFileSha256 = "unavailable: " + ex.GetType().Name; }
        }
        public string DocumentTitle { get; set; }
        public bool? KhimNotWorkingInRevitAttested { get; set; }
        public bool? DisposableQaCopyAttested { get; set; }
        public bool? RuntimeQaPreflightPassed { get; set; }
        public string RuntimeQaPreflightMessage { get; set; }
        public DateTime Timestamp { get; set; }
        public string MachineNeutralEnvironment { get; set; }
        public List<QaSuiteDefinition> Suites { get; set; } = new List<QaSuiteDefinition>();
        public List<QaFixtureResult> Fixtures { get; set; } = new List<QaFixtureResult>();
        public int Passed { get { return Fixtures.Count(f => f.Status == QaStatus.PASS); } }
        public int Failed { get { return Fixtures.Count(f => f.Status == QaStatus.FAIL); } }
        public int Blocked { get { return Fixtures.Count(f => f.Status == QaStatus.BLOCKED); } }
        public int Skipped { get { return Fixtures.Count(f => f.Status == QaStatus.SKIPPED); } }
        public int NotRun { get { return Fixtures.Count(f => f.Status == QaStatus.NOT_RUN); } }
        public int Total { get { return Fixtures.Count; } }
        public TimeSpan Duration { get; set; }
        public bool? ModelRollbackVerified { get; set; }
        public string ModelRollbackMessage { get; set; }
        public string CertificationStatus { get; set; }
        public string ReportDirectory { get; set; }
    }
}
