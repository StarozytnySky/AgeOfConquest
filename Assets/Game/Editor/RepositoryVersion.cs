using System.Globalization;
using System.IO;

namespace Aoc.Editor
{
    /// <summary>Validates the repository's dotted numeric release identifier independently of CLR assembly versions.</summary>
    public static class RepositoryVersion
    {
        /// <summary>
        /// Preserve all release components, including additional Classic backlog revisions.
        /// The length limit matches the standalone player launcher's manifest contract.
        /// </summary>
        /// <param name="text">Contents of the canonical VERSION file.</param>
        /// <returns>The trimmed, validated release identifier.</returns>
        /// <exception cref="InvalidDataException">The identifier is missing or malformed.</exception>
        public static string Parse(string text)
        {
            string version = text?.Trim();
            if (string.IsNullOrEmpty(version) || version.Length > 64)
                throw InvalidVersion();

            string[] components = version.Split('.');
            if (components.Length < 2) throw InvalidVersion();
            foreach (string component in components)
            {
                if (component.Length == 0) throw InvalidVersion();
                foreach (char digit in component)
                    if (digit < '0' || digit > '9') throw InvalidVersion();
                if (!int.TryParse(component, NumberStyles.None, CultureInfo.InvariantCulture, out _))
                    throw InvalidVersion();
            }
            return version;
        }

        /// <summary>Describe the repository-specific version contract without a CLR component-count restriction.</summary>
        private static InvalidDataException InvalidVersion() => new InvalidDataException(
            "Invalid VERSION file. Expected at least two dot-separated non-negative integer components (max 64 characters).");
    }
}
