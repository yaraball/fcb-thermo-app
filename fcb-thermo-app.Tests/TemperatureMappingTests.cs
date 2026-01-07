using Xunit;
using fcb_thermo_app.Services;
using fcb_thermo_app.Models;
using fcb_thermo_app.Controllers;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Globalization;

namespace fcb_thermo_app.Tests
{
    public class TemperatureMappingTests : IDisposable
    {
        private readonly string _testDbFile;
        private readonly DatabaseController _dbController;
        private readonly TemperatureMappingService _service;

        public TemperatureMappingTests()
        {
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            // 1. Setup DB
            _testDbFile = $"Test_DB_Mapping_{Guid.NewGuid()}.db";
            _dbController = new DatabaseController($"Data Source={_testDbFile};");
            _dbController.InitializeDatabase();

            // 2. Service mit Test-DB initialisieren
            _service = new TemperatureMappingService(_dbController);

            // 3. Settings bereinigen
            Settings.Measurements1To10 = null;
            Settings.Measurements11To20 = null;
            Settings.CurrentTimeOffset = TimeSpan.Zero;
            Settings.ThermoelementsByCanvas.Clear();
        }

        private Measurement ErstelleDummyMessung(string startZeit, params object[] werte)
        {
            var entry = new TemperatureMappingService.MeasurementEntry
            {
                timestamp = startZeit,
                temperatures = new List<object>(werte),
                alarm1 = 0,
                alarmOut = 0
            };

            var liste = new List<TemperatureMappingService.MeasurementEntry> { entry };
            string json = JsonSerializer.Serialize(liste);

            return new Measurement
            {
                Filename = "Test.GBD",
                Channels = "1To10",
                Data = json
            };
        }

        [Fact]
        public void GetTemperatureText_Sollte_Zahl_Zurueckgeben()
        {
            // Arrange
            var messung = ErstelleDummyMessung("2024-01-01 12:00:00.0", 25.5, 30.0);
            Settings.Measurements1To10 = messung;
            Settings.CurrentTimeOffset = TimeSpan.Zero;

            // KORREKTUR: RelativeX und RelativeY müssen gesetzt werden
            var sensor = new Thermoelement { Channel = 1, IsActive = true, RelativeX = 0, RelativeY = 0 };

            // Act
            string text = _service.GetTemperatureTextForThermoelement(sensor, "MainTop");

            // Assert
            Assert.Equal("25.5°C", text);
        }

        [Fact]
        public void GetTemperatureText_Sollte_Burnout_Erkennen()
        {
            // Arrange
            var messung = ErstelleDummyMessung("2024-01-01 12:00:00.0", 25.5, "BURNOUT");
            Settings.Measurements1To10 = messung;

            // KORREKTUR
            var sensor = new Thermoelement { Channel = 2, IsActive = true, RelativeX = 0, RelativeY = 0 };

            // Act
            string text = _service.GetTemperatureTextForThermoelement(sensor, "MainTop");

            // Assert
            Assert.Equal("BURNOUT", text);
            Assert.False(sensor.IsActive);
        }

        [Fact]
        public void GetAverageTemperature_Sollte_Durchschnitt_Berechnen()
        {
            // Arrange
            var messung = ErstelleDummyMessung("2024-01-01 12:00:00.0", 10.0, 20.0, 60.0);
            Settings.Measurements1To10 = messung;

            // KORREKTUR: Überall X/Y hinzufügen
            var liste = new List<Thermoelement>
            {
                new Thermoelement { Channel = 1, IsActive = true, RelativeX = 0, RelativeY = 0 },
                new Thermoelement { Channel = 2, IsActive = true, RelativeX = 0, RelativeY = 0 },
                new Thermoelement { Channel = 3, IsActive = true, RelativeX = 0, RelativeY = 0 }
            };

            // Act
            string average = _service.GetAverageTemperature(liste);

            // Assert
            Assert.Equal("30.0°C", average);
        }

        [Fact]
        public void GetAverageTemperature_Sollte_Inaktive_Ignorieren()
        {
            // Arrange
            var messung = ErstelleDummyMessung("2024-01-01 12:00:00.0", 10.0, 1000.0);
            Settings.Measurements1To10 = messung;

            // KORREKTUR
            var liste = new List<Thermoelement>
            {
                new Thermoelement { Channel = 1, IsActive = true, RelativeX = 0, RelativeY = 0 },
                new Thermoelement { Channel = 2, IsActive = false, RelativeX = 0, RelativeY = 0 }
            };

            // Act
            string average = _service.GetAverageTemperature(liste);

            // Assert
            Assert.Equal("10.0°C", average);
        }

        public void Dispose()
        {
            Settings.Measurements1To10 = null;
            Settings.Measurements11To20 = null;
            try { if (File.Exists(_testDbFile)) File.Delete(_testDbFile); } catch { }
        }

    }
}