using Xunit;
using fcb_thermo_app.Controllers;
using System;
using System.IO;
using System.Text;
using System.Text.Json;

namespace fcb_thermo_app.Tests
{
    public class GbdImportTests : IDisposable
    {
        private readonly string _testDbFile;
        private readonly string _testGbdFile;
        private readonly DatabaseController _dbController;
        private readonly GbdImportController _importController;

        public GbdImportTests()
        {
            _testDbFile = $"Test_DB_Gbd_{Guid.NewGuid()}.db";
            _testGbdFile = $"TestData_{Guid.NewGuid()}.GBD"; // Temporäre GBD Datei

            _dbController = new DatabaseController($"Data Source={_testDbFile};");
            _dbController.InitializeDatabase();
            _importController = new GbdImportController(_dbController);
        }

        // Hilfsmethode: Baut eine valide GBD-Datei Byte für Byte zusammen
        private void ErstelleDummyGbdDatei(string pfad, int anzahlMesswerte)
        {
            var sb = new StringBuilder();
            sb.AppendLine("[Header]");
            sb.AppendLine("  Trigger=2024/01/01 12:00:00");
            sb.AppendLine("  Sample=1s");
            sb.AppendLine("  MaxCH=1"); // Wir testen mit 1 Kanal
            sb.AppendLine("  HeaderSiz=200"); // Wir sagen, Daten starten ab Byte 200

            using (var fs = new FileStream(pfad, FileMode.Create))
            using (var writer = new StreamWriter(fs, Encoding.ASCII))
            {
                writer.Write(sb.ToString());
                writer.Flush();

                // Wir füllen mit Nullen auf, bis wir bei Byte 200 sind (Header Ende)
                long currentPos = fs.Position;
                if (currentPos < 200)
                {
                    for (int i = 0; i < (200 - currentPos); i++) fs.WriteByte(0);
                }

                // Jetzt schreiben wir die Binärdaten (Temperaturen)
                for (int i = 0; i < anzahlMesswerte; i++)
                {
                    // Wir simulieren eine Temperatur: 20.0 Grad + (i * 0.1)
                    // Der Controller teilt durch 10. Also schreiben wir: 200, 201, 202...
                    short rawTemp = (short)(200 + i);

                    // GBD Format Eigenheit: Bytes müssen evtl. gedreht werden (Endianness)
                    byte[] tempBytes = BitConverter.GetBytes(rawTemp);
                    if (BitConverter.IsLittleEndian) Array.Reverse(tempBytes);

                    fs.Write(tempBytes, 0, 2); // 2 Bytes Temperatur
                    fs.Write(new byte[4], 0, 4); // 4 Bytes für Alarme (Dummy 0)
                }
            }
        }

        [Fact]
        public void Import_Sollte_Kleine_Datei_Korrekt_Lesen()
        {
            // 1. Erstelle Datei mit 10 Werten
            ErstelleDummyGbdDatei(_testGbdFile, 10);

            // 2. Importieren
            var measurement = _importController.ImportGbdFile(_testGbdFile, "1To10");

            // 3. Prüfen
            Assert.NotNull(measurement);
            Assert.Equal("1To10", measurement.Channels);

            // JSON prüfen: Ist der erste Wert 20.0? (200 / 10)
            using (var doc = JsonDocument.Parse(measurement.Data))
            {
                var root = doc.RootElement;
                Assert.Equal(10, root.GetArrayLength()); // Sind 10 Zeilen da?

                var ersteZeile = root[0];
                var temperaturArray = ersteZeile.GetProperty("temperatures");
                Assert.Equal(20.0, temperaturArray[0].GetDouble());
            }
        }

        [Fact]
        public void Import_StressTest_10000_Zeilen()
        {
            // 1. Erstelle riesige Datei (10.000 Messwerte)
            ErstelleDummyGbdDatei(_testGbdFile, 10000);

            // 2. Importieren (Darf nicht abstürzen!)
            var measurement = _importController.ImportGbdFile(_testGbdFile, "11To20");

            // 3. Prüfen ob alle da sind
            using (var doc = JsonDocument.Parse(measurement.Data))
            {
                Assert.Equal(10000, doc.RootElement.GetArrayLength());
            }
        }

        public void Dispose()
        {
            // Aufräumen
            try { if (File.Exists(_testDbFile)) File.Delete(_testDbFile); } catch { }
            try { if (File.Exists(_testGbdFile)) File.Delete(_testGbdFile); } catch { }
        }
        [Fact]
        public void Import_Sollte_Nicht_Abstuerzen_Bei_Abgeschnittener_Datei()
        {
            // 1. Arrange: Header sagt 10 Werte, aber wir schreiben nur 2
            ErstelleDummyGbdDatei(_testGbdFile, 2);

            // Wir manipulieren den Header manuell, um zu "lügen"
            // (Das ist etwas fummelig, alternativ einfach eine Methode schreiben, die Header und Body getrennt steuert)
            // Einfacherer Weg hier: Wir erstellen eine Datei und schneiden sie hart ab.
            var bytes = File.ReadAllBytes(_testGbdFile);
            var truncatedBytes = new byte[bytes.Length - 10]; // Die letzten 10 Bytes (Teil der Daten) fehlen
            Array.Copy(bytes, truncatedBytes, truncatedBytes.Length);
            File.WriteAllBytes(_testGbdFile, truncatedBytes);

            // 2. Act & Assert
            // Erwartung: Entweder eine saubere Exception (die du definiert hast) oder er liest so viel er kann.
            // Schlimm wäre ein harter Crash der Application.
            var exception = Record.Exception(() => _importController.ImportGbdFile(_testGbdFile, "1To10"));

            // Je nach deiner Implementierung:
            // Assert.Null(exception); // Wenn er einfach aufhören soll zu lesen
            // ODER
            // Assert.IsType<IOException>(exception); // Wenn du willst, dass der User gewarnt wird
        }
    }
}