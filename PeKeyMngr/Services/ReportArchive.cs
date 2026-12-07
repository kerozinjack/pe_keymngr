using System.Globalization;

namespace PeKeyMngr.Services
{
    public class ReportArchive(IConfiguration configuration, IWebHostEnvironment environment)
    {
        private string DirectoryPath => configuration["Reports:Directory"] ?? Path.Combine(environment.ContentRootPath, "Reports");

        public IReadOnlyList<string> List()
        {
            if (!Directory.Exists(DirectoryPath))
            {
                return [];
            }

            return Directory.EnumerateFiles(DirectoryPath, "*.pdf")
                .Select(Path.GetFileName)
                .Where(name => name is not null && IsReportName(name))
                .Select(name => name!)
                .Where(name => (File.GetAttributes(Path.Combine(DirectoryPath, name)) & FileAttributes.ReparsePoint) == 0)
                .OrderByDescending(name => name[(name.IndexOf('-') + 1)..^4], StringComparer.Ordinal)
                .ThenBy(name => name, StringComparer.Ordinal)
                .ToList();
        }

        public Stream? Open(string name)
        {
            if (!IsReportName(name))
            {
                return null;
            }
            string path = Path.Combine(DirectoryPath, name);
            try
            {
                if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
                {
                    return null;
                }
                return new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete);
            }
            catch (FileNotFoundException)
            {
                return null;
            }
            catch (DirectoryNotFoundException)
            {
                return null;
            }
        }

        private static bool IsReportName(string name)
        {
            if (name.StartsWith("daily-", StringComparison.Ordinal) && name.EndsWith(".pdf", StringComparison.Ordinal) && name.Length == 20)
            {
                return DateTime.TryParseExact(name[6..^4], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _);
            }
            if (name.StartsWith("monthly-", StringComparison.Ordinal) && name.EndsWith(".pdf", StringComparison.Ordinal) && name.Length == 19)
            {
                return DateTime.TryParseExact(name[8..^4], "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out _);
            }
            return false;
        }
    }
}