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

            // Drive-qualified and UNC paths are local filesystem addresses, never URI schemes.
            if (IsDriveAbsolute(path) || IsBackslashUnc(path))
                return base.Normalize(path, basePath);

            // An explicit URI is authoritative. Keep URI escaping intact; decoding the
            // complete address before URI resolution can change path-segment boundaries.
            if (Regex.IsMatch(path, @"^[a-z][a-z0-9+.-]*:", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant) &&
                Uri.TryCreate(path, UriKind.Absolute, out var absolute))
            {
                if (absolute.IsFile)
                    return Path.GetFullPath(absolute.LocalPath);
                return NormalizeUri(absolute);
            }

            // A file-URI base is explicitly local and takes precedence over any ambient
            // remote module context.
            bool hasFileBase = TryGetFileBase(basePath, out var localBase);
            string remoteBase = hasFileBase ? null : GetRemoteBase(basePath);

            // Scheme-relative URLs inherit the scheme of the active remote resource.
            // Backslash UNC paths were handled above and remain local filesystem paths.
            if (path.StartsWith("//", StringComparison.Ordinal))
            {
                var scheme = GetWebScheme(remoteBase) ?? GetWebScheme(RootAddress) ?? Uri.UriSchemeHttps;
                if (Uri.TryCreate(scheme + ":" + path, UriKind.Absolute, out var protocolRelative))
                    return NormalizeUri(protocolRelative);
                return path;
            }

            // A leading slash is context-sensitive: application-root-relative locally,
            // but origin-root-relative when a remote base URL is active.
            if (IsApplicationRootAddress(path))
            {
                if (!string.IsNullOrEmpty(remoteBase))
                    return NormalizeUri(new Uri(new Uri(remoteBase, UriKind.Absolute), path));
                return base.Normalize(path, basePath);
            }

            // Dot-relative addresses are source-file-relative locally and URI-relative
            // when the current source is remote.
            if (IsDotRelative(path))
            {
                if (!string.IsNullOrEmpty(remoteBase))
                    return NormalizeUri(new Uri(new Uri(remoteBase, UriKind.Absolute), path));
                if (hasFileBase)
                    return base.Normalize(path, localBase.LocalPath);
                return base.Normalize(path, basePath);
            }

            // Query and fragment references require an explicit or active remote base.
            if ((path.StartsWith("?", StringComparison.Ordinal) ||
                 path.StartsWith("#", StringComparison.Ordinal)) &&
                !string.IsNullOrEmpty(remoteBase))
                return NormalizeUri(new Uri(new Uri(remoteBase, UriKind.Absolute), path));

            // Host-like addresses are remote; ordinary names such as deal/core remain
            // process-working-directory-relative local paths.
            if (IsHostAddress(path))
            {
                var scheme = GetWebScheme(remoteBase) ?? GetWebScheme(RootAddress) ?? Uri.UriSchemeHttps;
                if (Uri.TryCreate(scheme + "://" + path, UriKind.Absolute, out var hostAddress))
                    return NormalizeUri(hostAddress);
            }

            return base.Normalize(path, basePath);
        }

        private string GetRemoteBase(string basePath)
        {
            if (TryGetWebBase(basePath, out var explicitBase)) return explicitBase.AbsoluteUri;
            if (TryGetWebBase(CurrentRemoteAddress, out var currentBase)) return currentBase.AbsoluteUri;
            if (TryGetWebBase(RootAddress, out var rootBase)) return rootBase.AbsoluteUri;
            return null;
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
                value.IndexOfAny(new[] { '?', '#', ' ', '\r', '\n', '\t' }) >= 0)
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
