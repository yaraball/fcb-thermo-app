using Xunit;
using fcb_thermo_app.Controllers;
using fcb_thermo_app.Models;
using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Text.Json;

namespace fcb_thermo_app.Tests
{
    public class GbdImportControllerTests : IDisposable
    {
        private readonly string _testDbFile;
        private readonly string _testGbdFile;
        private readonly DatabaseController _dbController;
        private readonly GbdImportController _importController;

        public GbdImportControllerTests()
        {
            _testDbFile = $"Test_DB_Gbd_{Guid.NewGuid()}.db";
            _testGbdFile = $"testdata_{Guid.NewGuid()}.GBD";

            _dbController = new DatabaseController($"Data Source={_testDbFile};");
            _dbController.InitializeDatabase();
            _importController = new GbdImportController(_dbController);
        }

        private void ErstelleDummyGbdDatei(string pfad, int anzahlMesswerte, double startTemp)
        {
            // 1. Header simulieren (Text)
            var sb = new StringBuilder();
            sb.AppendLine("[Header]");
            sb.AppendLine("  Trigger=2024/01/01 12:00:00");
            sb.AppendLine("  Sample=1s");
            sb.AppendLine("  MaxCH=1"); // Nur 1 Kanal für einfachen Test
            sb.AppendLine("  HeaderSiz=200"); // Daten starten bei Byte 200

            using (var fs = new FileStream(pfad, FileMode.Create))
            using (var writer = new StreamWriter(fs, Encoding.ASCII))
            {
                writer.Write(sb.ToString());
                writer.Flush();

                // Padding bis Byte 200
                long currentPos = fs.Position;
                if (currentPos < 200)
                {
                    for (int i = 0; i < (200 - currentPos); i++) fs.WriteByte(0);
                }

                // 2. Binärdaten schreiben
                // Pro Messwert: 2 Bytes Temp + 2 Bytes Alarm1 + 2 Bytes AlarmOut = 6 Bytes
                for (int i = 0; i < anzahlMesswerte; i++)
                {
                    // Temperatur simulieren: Wert * 10 (da Controller durch 10 teilt)
                    // Z.B. 25.5°C -> 255
                    short rawTemp = (short)((startTemp + i) * 10);

                    // GBD Dateien sind Big-Endian (laut deinem Code dreht er sie um, wenn System Little Endian ist)
                    // Wir schreiben sie so, wie der Controller sie erwartet (Reverse Logic simulieren)
                    byte[] tempBytes = BitConverter.GetBytes(rawTemp);
                    if (BitConverter.IsLittleEndian) Array.Reverse(tempBytes);

                    fs.Write(tempBytes, 0, 2);
                    fs.Write(new byte[4], 0, 4); // Alarme (0) ignorieren wir hier
                }
            }
        }

        [Fact]
        public void ImportGbdFile_Sollte_Korrekte_Werte_Parsen()
        {
            // Arrange: Datei mit 5 Werten erstellen, Start bei 20.0°C
            ErstelleDummyGbdDatei(_testGbdFile, 5, 20.0);

            // Act
            var measurement = _importController.ImportGbdFile(_testGbdFile, "1To10");

            // Assert
            Assert.NotNull(measurement);
            Assert.Equal("1To10", measurement.Channels);

            // JSON prüfen
            using (var doc = JsonDocument.Parse(measurement.Data))
            {
                var root = doc.RootElement;
                Assert.Equal(5, root.GetArrayLength()); // 5 Einträge?

                // Prüfe den ersten Wert: 20.0
                var ersteZeile = root[0];
                var temps = ersteZeile.GetProperty("temperatures");
                Assert.Equal(20.0, temps[0].GetDouble());

                // Prüfe den letzten Wert: 20.0 + 4 = 24.0
                var letzteZeile = root[4];
                var tempsLast = letzteZeile.GetProperty("temperatures");
                Assert.Equal(24.0, tempsLast[0].GetDouble());
            }
        }

        [Fact]
        public void ImportGbdFile_StressTest_GrosseDatei()
        {
            // Arrange: Datei mit 10.000 Messwerten (Simulation einer langen Messung)
            // Das prüft Performance und Speicher
            ErstelleDummyGbdDatei(_testGbdFile, 10000, 15.0);

            // Act
            var measurement = _importController.ImportGbdFile(_testGbdFile, "1To10");

            // Assert
            using (var doc = JsonDocument.Parse(measurement.Data))
            {
                Assert.Equal(10000, doc.RootElement.GetArrayLength());
            }
        }

        public void Dispose()
        {
            try { if (File.Exists(_testDbFile)) File.Delete(_testDbFile); } catch { }
            try { if (File.Exists(_testGbdFile)) File.Delete(_testGbdFile); } catch { }
        }
    }
}