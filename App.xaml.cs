using System.Windows;
using System.Runtime.InteropServices;

using fcb_thermo_app.Controllers;

namespace fcb_thermo_app;

/// <summary>
/// Main application class for the Oven Thermal Analytics Dashboard.
/// Handles application startup, initializes the SQLite database, and manages global exception handling.
/// </summary>
public partial class App : Application
{
  [DllImport("kernel32.dll", SetLastError = true)]
  [return: MarshalAs(UnmanagedType.Bool)]
  private static extern bool AllocConsole();
  protected override void OnStartup(StartupEventArgs e)
  {
    try
    {
      base.OnStartup(e);

      // AllocConsole(); // Uncomment this line to enable console for debugging

      // Initialize the SQLite database
      // To connect to the databse via SQLite CLI Tools, use: 
      // "sqlite3 fcb_thermo_app.db" when in databse directory of the project
      // The database is created in the working directory of the application (bin/Debug/net9.0-windows/Database)
      // The CLI Tool can be downloaded via https://www.sqlite.org/download.html
      var dbController = new DatabaseController();
      dbController.InitializeDatabase();
    }
    catch (Exception ex)
    {
      MessageBox.Show("Error during application startup: " + ex.Message, "Startup Error", MessageBoxButton.OK, MessageBoxImage.Error);
      Current.Shutdown();
    }
  }
}

