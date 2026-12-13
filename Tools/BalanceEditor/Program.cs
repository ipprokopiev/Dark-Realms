using System.Text.Json;
using DarkRealms;

namespace DarkRealmsBalance;

internal static class Program
{
    internal static readonly JsonSerializerOptions Json = new() { IncludeFields = true, WriteIndented = true };

    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        try
        {
            string directory = args.Length == 1 ? Path.GetFullPath(args[0]) : AppContext.BaseDirectory;
            Application.Run(new EditorForm(directory));
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException or ArgumentException)
        {
            MessageBox.Show(exception.Message, "Dark Realms", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
