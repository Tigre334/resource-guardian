using System.Text.RegularExpressions;

namespace ResourceGuardian.Services
{
    internal class ExtensionDetectionService
    {
        private static readonly Regex ExtensionPathRegex =
            new Regex(
                @"[\\/]\.vscode(?:-insiders)?[\\/]extensions[\\/]" +
                @"(?<folder>[^\\/""\s]+)",
                RegexOptions.IgnoreCase |
                RegexOptions.Compiled);

        private static readonly Regex ExtensionIdRegex =
            new Regex(
                @"^(?<id>[\w-]+\.[\w.-]+?)-\d+\.\d+\.\d+",
                RegexOptions.IgnoreCase |
                RegexOptions.Compiled);

        public string DetectExtensionId(string commandLine)
        {
            if (string.IsNullOrWhiteSpace(commandLine))
            {
                return string.Empty;
            }

            var pathMatch =
                ExtensionPathRegex.Match(commandLine);

            if (!pathMatch.Success)
            {
                return string.Empty;
            }

            string folderName =
                pathMatch.Groups["folder"].Value;

            var idMatch =
                ExtensionIdRegex.Match(folderName);

            if (!idMatch.Success)
            {
                return string.Empty;
            }

            return idMatch.Groups["id"].Value;
        }
    }
}
