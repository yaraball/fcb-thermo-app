using Xunit;
using fcb_thermo_app.Services;
using fcb_thermo_app.Models;
using System.Collections.Generic;

namespace fcb_thermo_app.Tests
{
    public class PerformanceMappingTests
    {
        [Fact]
        public void GetPerformanceValue_Sollte_NA_Liefern_Wenn_Keine_Daten()
        {
            // Wir müssen erst die Settings "mocken" (in deinem Code sind Settings statisch, 
            // das ist schwer zu testen, aber wir können die Liste leeren).
            Settings.CanvasAssignments.Clear();

            string wert = PerformanceMappingService.GetPerformanceValue("MainTop", 0, 0);

            Assert.Equal("N/A", wert);
        }

        [Fact]
        public void GetPerformanceValue_ReinfBottom_Ist_Immer_Leer()
        {
            // ARRANGE:
            // Wir müssen sicherstellen, dass "ReinfBottom" in den Settings existiert,
            // sonst gibt deine Methode sofort "N/A" zurück, bevor sie prüft, ob es ReinfBottom ist.
            if (!Settings.CanvasAssignments.ContainsKey("ReinfBottom"))
            {
                Settings.CanvasAssignments["ReinfBottom"] = new CanvasAssignment
                {
                    Type = "ReinfBottom",
                    DXFModelId = 1
                };
            }

            // ACT
            string wert = PerformanceMappingService.GetPerformanceValue("ReinfBottom", 5, 5);

            // ASSERT
            Assert.Equal("", wert);
        }
    }
}