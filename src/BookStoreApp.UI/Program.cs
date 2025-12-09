using BookStoreApp.Data.Context;
using BookStoreApp.UI.Forms;

namespace BookStoreApp.UI;

static class Program
{
    [STAThread]
    static void Main()
    {
        // Initialize database before showing any UI
        InitializeDatabase();

        ApplicationConfiguration.Initialize();
        Application.Run(new LoginForm());
    }

    /// <summary>
    /// Initialize database from schema file
    /// </summary>
    static void InitializeDatabase()
    {
        try
        {
            var dbContext = new LocalDbContext("./local.db");

            if (!dbContext.IsDatabaseInitialized())
            {
                // Try to find the schema file
                string? schemaPath = FindSchemaFile("database-schema.sql");

                if (string.IsNullOrEmpty(schemaPath))
                {
                    MessageBox.Show(
                        "Database schema file (database-schema.sql) not found. " +
                        "Expected location: config/database-schema.sql",
                        "Initialization Error",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                    Environment.Exit(1);
                }

                dbContext.InitializeDatabase(schemaPath);
            }

            dbContext.Dispose();
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Failed to initialize database:\n\n{ex.Message}",
                "Database Error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            Environment.Exit(1);
        }
    }

    /// <summary>
    /// Search for schema file in common locations
    /// </summary>
    static string? FindSchemaFile(string fileName)
    {
        var searchPaths = new[]
        {
            // Check output directory and config subdirectory
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "config", fileName),
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, fileName),

            // Check current working directory
            Path.Combine(Directory.GetCurrentDirectory(), "config", fileName),
            Path.Combine(Directory.GetCurrentDirectory(), fileName),

            // Search up towards solution root
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "..", "..", "config", fileName),
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..", "..", "..", "config", fileName),

            // Check application data folder
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "BookStoreApp", "config", fileName)
        };

        foreach (var path in searchPaths)
        {
            var fullPath = Path.GetFullPath(path);
            if (File.Exists(fullPath))
            {
                return fullPath;
            }
        }

        return null;
    }
}
