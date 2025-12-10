using System;

namespace BookStoreApp
{
    /// <summary>
    /// This is a test file created by Claude Code to demonstrate
    /// how Visual Studio detects external file changes.
    ///
    /// If you have Visual Studio open with the BookStoreApp project:
    /// 1. You should see a notification about file changes
    /// 2. This file should appear in your Solution Explorer
    /// 3. You can now edit it in Visual Studio!
    /// </summary>
    public class TestFile
    {
        public string Message => "Hello from Claude Code! 👋";

        public DateTime CreatedAt => DateTime.Now;

        public void PrintMessage()
        {
            Console.WriteLine($"Created at: {CreatedAt}");
            Console.WriteLine($"Message: {Message}");
        }
    }
}
