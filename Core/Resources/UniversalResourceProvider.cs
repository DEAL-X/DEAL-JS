using System;
using System.IO;
using System.Text.RegularExpressions;

namespace MiMFa.Core.Resources
{
    /// <summary>
    /// Resolves local filesystem paths and remote web addresses using the same
    /// address contract as the Engine resource provider.
    /// </summary>
    public sealed class UniversalResourceProvider : ResourceProvider
    {
        public string RootAddress { get; set; }

        /// <summary>The remote URL currently being compiled, used to resolve nested remote USE statements.</summary>
        public string CurrentRemoteAddress { get; set; }

        public override string Normalize(string path, string basePath = null)
        {
            if (string.IsNullOrWhiteSpace(path)) return path;

            path = path.Trim();

            // A Windows drive path must be checked before URI parsing because
            // "C:" can otherwise be interpreted as a URI scheme.
            if (IsDriveAbsolute(path) || IsBackslashUnc(path))
                return base.Normalize(path, basePath);

            // Explicit absolute URI schemes always win over local path heuristics.
            if (Regex.IsMatch(path, @"^[a-z][a-z0-9+.-]*:", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant) &&
                Uri.TryCreate(path, UriKind.Absolute, out var absolute))
            {
                if (absolute.IsFile)
                    return base.Normalize(absolute.LocalPath, basePath);
                return NormalizeUri(absolute);
            }

            // Forward-slash //host/path is protocol-relative. Backslash UNC
            // paths were handled above and remain local filesystem addresses.
            if (path.StartsWith("//", StringComparison.Ordinal))
            {
                var scheme = GetWebScheme(basePath) ?? GetWebScheme(RootAddress) ?? Uri.UriSchemeHttps;
                if (Uri.TryCreate(scheme + ":" + path, UriKind.Absolute, out var protocolRelative))
                    return NormalizeUri(protocolRelative);
                return path;
            }

            // A single leading slash is DEAL's application-root marker.
            // Do not reinterpret it as a web origin-relative path.
            if (IsApplicationRootAddress(path))
                return base.Normalize(path, basePath);

            // Dot-relative addresses are source-relative locally, or URI-relative
            // when the caller explicitly supplies a remote page as its base.
            if (IsDotRelative(path))
            {
                if (TryGetWebBase(basePath, out var remoteBase))
                    return NormalizeUri(new Uri(remoteBase, path));
                if (TryGetFileBase(basePath, out var localBase))
                    return base.Normalize(path, localBase.LocalPath);
                return base.Normalize(path, basePath);
            }

            // Query and fragment references are meaningful only with an explicit
            // remote base; otherwise they remain ordinary local relative names.
            if ((path.StartsWith("?", StringComparison.Ordinal) ||
                 path.StartsWith("#", StringComparison.Ordinal)) &&
                TryGetWebBase(basePath, out var queryBase))
                return NormalizeUri(new Uri(queryBase, path));

            // Host-like addresses (example.com/path, www.example.com) are web
            // addresses. Plain names such as "lib/file" deliberately remain
            // process-working-directory-relative local paths.
            if (IsHostAddress(path))
            {
                var scheme = GetWebScheme(RootAddress) ?? Uri.UriSchemeHttps;
                if (Uri.TryCreate(scheme + "://" + path, UriKind.Absolute, out var hostAddress))
                    return NormalizeUri(hostAddress);
            }

            // Bare relative paths always follow ResourceBase semantics:
            // process working directory, never the active source directory.
            return base.Normalize(path);
        }

        private static string NormalizeUri(Uri uri)
        {
            if (uri.IsFile)
                return new Uri(Path.GetFullPath(uri.LocalPath)).AbsoluteUri;

            return uri.GetComponents(UriComponents.AbsoluteUri, UriFormat.UriEscaped);
        }

        private static bool IsDriveAbsolute(string value) =>
            value.Length >= 3 &&
            char.IsLetter(value[0]) &&
            value[1] == ':' &&
            (value[2] == '/' || value[2] == '\\');

        private static bool IsBackslashUnc(string value) =>
            value.Length >= 3 &&
            value[0] == '\\' &&
            value[1] == '\\';

        private static bool IsApplicationRootAddress(string value) =>
            value.Length > 0 &&
            (value[0] == '/' || value[0] == '\\') &&
            (value.Length == 1 || (value[1] != '/' && value[1] != '\\'));

        private static bool IsDotRelative(string value) =>
            value == "." || value == ".." ||
            value.StartsWith("./", StringComparison.Ordinal) ||
            value.StartsWith(".\\", StringComparison.Ordinal) ||
            value.StartsWith("../", StringComparison.Ordinal) ||
            value.StartsWith("..\\", StringComparison.Ordinal);

        private static bool IsHostAddress(string value)
        {
            if (string.IsNullOrWhiteSpace(value) ||
                value.IndexOfAny(new[] { '/', '\\', '?', '#', ' ', '\\r', '\\n', '\\t' }) >= 0)
                return false;

            // Require at least one dot and a plausible DNS suffix. A plain
            // relative resource name must not be mistaken for a hostname.
            return Regex.IsMatch(value,
                @"^(?:[a-z0-9](?:[a-z0-9-]{0,61}[a-z0-9])?\.)+[a-z]{2,}(?::[0-9]{1,5})?(?:/.*)?$",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        }

        private static string GetWebScheme(string address)
        {
            if (string.IsNullOrWhiteSpace(address) ||
                !Uri.TryCreate(address, UriKind.Absolute, out var uri))
                return null;

            return uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps
                ? uri.Scheme
                : null;
        }

        private static bool TryGetWebBase(string basePath, out Uri uri)
        {
            uri = null;
            return !string.IsNullOrWhiteSpace(basePath) &&
                   Uri.TryCreate(basePath, UriKind.Absolute, out uri) &&
                   (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
        }

        private static bool TryGetFileBase(string basePath, out Uri uri)
        {
            uri = null;
            return !string.IsNullOrWhiteSpace(basePath) &&
                   Uri.TryCreate(basePath, UriKind.Absolute, out uri) &&
                   uri.IsFile;
        }
    }
}
