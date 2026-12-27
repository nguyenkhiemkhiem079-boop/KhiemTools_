import unittest
import json
import tempfile
from pathlib import Path
from check_host_matrix import inspect
from check_host_matrix import classify, routes, MODERN


class HostMatrix(unittest.TestCase):
    def test_routes(self):
        table = routes()
        self.assertEqual(table[2025], MODERN)
        self.assertEqual(table[2026], MODERN)
        self.assertNotIn(2027, table)

    def test_boundaries(self):
        for year, major, patch in [(2025, 25, 57), (2026, 26, 55)]:
            with self.subTest(year=year):
                self.assertEqual(classify(year, f"{major}.4.0.1", "8.0.1"), f"{year} pre-.5")
                self.assertEqual(classify(year, f"{major}.5.0.{patch}", "10.0.1"), f"{year}.5+")
                for build, clr in [(f"{major}.5.0.{patch}", "8.0.1"), (f"{major}.5.0.1", "10.0.1"),
                                   ("unknown", "8.0.1"), ("27.0.0.1", "10.0.1")]:
                    with self.assertRaises(ValueError):
                        classify(year, build, clr)

    def test_unsupported(self):
        with self.assertRaises(ValueError):
            classify(2027, "27.0.0.1", "10.0.1")

    def test_serialized_evidence(self):
        evidence = dict(RevitVersion="2025", HostFileVersion="25.5.0.57", ClrVersion="10.0.1",
                        HostBuild="fixture", PayloadMvid="f3b78754-7273-4610-8a4a-0302b01acffa",
                        PayloadFileSha256="a"*64, DisposableQaCopyAttested=True,
                        KhimNotWorkingInRevitAttested=True, RuntimeQaPreflightPassed=True,
                        ModelRollbackVerified=True, CertificationStatus="PASS", Fixtures=[{"Status": 0}])
        with tempfile.TemporaryDirectory() as tmp:
            report = Path(tmp) / "fixture.json"
            report.write_text(json.dumps(evidence))
            self.assertEqual(inspect(report, "a"*64), "2025.5+")
            for key, value in [("ModelRollbackVerified", None), ("RuntimeQaPreflightPassed", False),
                               ("CertificationStatus", "FAIL"), ("PayloadFileSha256", "b"*64),
                               ("Fixtures", []), ("Fixtures", [{"Status": 3}]), ("Fixtures", [{"Status": False}])]:
                with self.subTest(field=key):
                    report.write_text(json.dumps(dict(evidence, **{key: value})))
                    with self.assertRaises(ValueError):
                        inspect(report, "a"*64)
