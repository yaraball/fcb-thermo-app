using Xunit;
using fcb_thermo_app.Controllers;
using fcb_thermo_app.Models;
using System;
using System.IO;

namespace fcb_thermo_app.Tests
{
    public class DxfControllerTests : IDisposable
    {
        private readonly string _testDbFile;
        private readonly DatabaseController _dbController;
        private readonly DxfController _dxfController;

        public DxfControllerTests()
        {
            // Setup: Eigene DB für diese Tests
            _testDbFile = $"Test_DB_Dxf_{Guid.NewGuid()}.db";
            _dbController = new DatabaseController($"Data Source={_testDbFile};");
            _dbController.InitializeDatabase();
            _dxfController = new DxfController(_dbController);
        }

        [Fact]
        public void CreateNewDxfModel_Sollte_Fehler_Werfen_Wenn_Name_Und_Serial_Schon_Existieren()
        {
            // 1. Arrange: Wir speichern manuell ein Modell in die DB
            // (Wir umgehen den Controller hier, um den "Ist-Zustand" zu erzeugen)
            _dbController.InsertDXFModel(new DXFModel
            {
                Name = "A320 Flügel",
                SerialNumber = "SN-001"
            });

            // 2. Act & Assert:
            // Wir versuchen, EXAKT das gleiche Modell über den Controller anzulegen.
            // Der Controller muss das merken und eine Exception werfen ("A model with the same name...").
            // Hinweis: Wir nutzen null als Pfad, da der Duplikat-Check VOR dem Datei-Check passieren sollte.
            var ex = Assert.Throws<Exception>(() =>
                _dxfController.CreateNewDxfModel("A320 Flügel", "SN-001", "dummy.dxf", "dummy.dxf"));

            Assert.Contains("already exists", ex.Message);
        }

        [Fact]
        public void CreateNewDxfModel_Sollte_Erlauben_Gleicher_Name_Andere_Serial()
        {
            // 1. Arrange: Modell A existiert
            _dbController.InsertDXFModel(new DXFModel { Name = "A320 Flügel", SerialNumber = "SN-001" });

            // 2. Act: Wir prüfen nur, ob er bei gleicher Serial aber anderem Namen meckert (Datenbank-Logik).
            // Da wir keine echte DXF-Datei haben, erwarten wir hier, dass er den Duplikat-Check BESTEHT
            // und dann erst beim Datei-Lesen scheitert ("Invalid Main Body DXF file").
            // Wenn er "already exists" werfen würde, wäre der Test gescheitert.

            var ex = Assert.Throws<Exception>(() =>
                _dxfController.CreateNewDxfModel("A320 Flügel", "SN-002", "gibtsnicht.dxf", "gibtsnicht.dxf"));

            // Der Test ist erfolgreich, wenn er NICHT "already exists" sagt, sondern "Invalid DXF file" (oder FileNotFound).
            Assert.DoesNotContain("already exists", ex.Message);
        }

        public void Dispose()
        {
            try { if (File.Exists(_testDbFile)) File.Delete(_testDbFile); } catch { }
        }
    }
}