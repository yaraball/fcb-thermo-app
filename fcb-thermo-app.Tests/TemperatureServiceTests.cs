using Xunit;
using fcb_thermo_app.Services;
using System.Windows.Media;

namespace fcb_thermo_app.Tests
{
    public class TemperatureServiceTests
    {
        // Wir testen hier nur die Farb-Logik, da TemperatureMappingService stark mit der UI gekoppelt ist
        // Für saubere Unit Tests müsste man TemperatureMappingService refactorn (Interfaces).
        // Aber wir können ColorMappingService super testen!

        [Theory] // Theory erlaubt uns, mehrere Fälle in einem Test durchzugehen
        [InlineData("0°C", 0, 100, 0, 0, 255)]     // Min -> Blau
        [InlineData("100°C", 0, 100, 255, 0, 0)]   // Max -> Rot
        [InlineData("50°C", 0, 100, 0, 255, 0)]    // Mitte -> Grün
        [InlineData("N/A", 0, 100, 128, 128, 128)] // Ungültig -> Grau
        public void GetTemperatureColor_Sollte_Korrekte_Farbe_Liefern(string input, double min, double max, byte r, byte g, byte b)
        {
            // Act
            var color = ColorMappingService.GetTemperatureColor(input, min, max);

            // Assert
            Assert.Equal(Color.FromRgb(r, g, b), color);
        }

        [Fact]
        public void GetPerformanceColor_Sollte_Prozent_Skalieren()
        {
            // 25% sollte Cyan sein (gemäß deiner Gradienten-Logik)
            var color = ColorMappingService.GetPerformanceColor("25%");
            Assert.Equal(Color.FromRgb(0, 255, 255), color);
        }
        [Theory]
        [InlineData("50°C", 100, 0)] // Min > Max (User Fehler)
        [InlineData("Text", 0, 100)] // Komplett falscher Text
        public void GetTemperatureColor_Sollte_Robust_Bei_Ungueltigen_Ranges_Sein(string input, double min, double max)
        {
            // Act
            var color = ColorMappingService.GetTemperatureColor(input, min, max);

            // Assert
            // Hier definierst du das Verhalten: Soll es Grau (N/A) werden? Oder Default-Blau?
            // Hauptsache keine Exception.
            Assert.NotNull(color);
        }
    }
}