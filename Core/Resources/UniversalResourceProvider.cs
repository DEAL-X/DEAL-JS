using System;
using System.Globalization;
using System.IO;
using System.Net;

namespace MiMFa.Core.Resources
{
    /// <summary>Resolves local paths, absolute URIs, and relative addresses against their source.</summary>
    public sealed class UniversalResourceProvider : ResourceProvider
    {
        public string RootAddress { get; set; }
        /// <summary>The remote URI currently being compiled, used to resolve nested relative USE statements.</summary>
        public string CurrentRemoteAddress { get; set; }

        public override bool IsAbsolute(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return false;
            path = path.Trim();
            if (IsDrivePath(path)) return base.IsAbsolute(path);
            return (HasUriScheme(path) && Uri.TryCreate(path, UriKind.Absolute, out _)) ||
                   IsHostAddress(path) || base.IsAbsolute(path);
        }

        public override string Normalize(string path, string basePath = null)
        {
            if (string.IsNullOrWhiteSpace(path)) return path;
            path = path.Trim();

            // Windows drive and UNC paths are filesystem addresses, not URI schemes.
            if (IsDrivePath(path) || IsBackslashUnc(path))
                return base.Normalize(path, basePath);

            // A bare host (including localhost, IP addresses, and explicit ports) is
            // an HTTP-style address. Check it before URI schemes because host:port
            // is otherwise indistinguishable from a custom URI scheme.
            if (IsHostAddress(path))
            {
                var scheme = GetUriScheme(basePath) ?? GetUriScheme(CurrentRemoteAddress) ??
                             GetUriScheme(RootAddress) ?? Uri.UriSchemeHttps;
                return NormalizeUri(new Uri(scheme + "://" + FormatHostAddress(path), UriKind.Absolute));
            }

            // Preserve every valid absolute URI scheme. The resource provider does not
            // decide which schemes a browser, transfer, or another consumer can use.
            if (HasUriScheme(path))
            {
                if (!Uri.TryCreate(path, UriKind.Absolute, out var absolute))
                    throw new UriFormatException($"Invalid resource URI: {path}");
                return absolute.IsFile ? Path.GetFullPath(absolute.LocalPath) : NormalizeUri(absolute);
            }

            bool hasFileBase = TryGetFileBase(basePath, out var localBase);
            string remoteBase = hasFileBase ? null : GetHierarchicalBase(basePath) ??
                                GetHierarchicalBase(CurrentRemoteAddress);

            // A forward-slash UNC address is local unless a URI base gives it
            // protocol-relative meaning. Backslash UNC paths were handled above.
            if (path.StartsWith("//", StringComparison.Ordinal))
            {
                var scheme = GetUriScheme(remoteBase) ?? GetUriScheme(RootAddress);
                if (scheme == null && IsHostAddress(path.Substring(2))) scheme = Uri.UriSchemeHttps;
                if (scheme == null) return base.Normalize(path, basePath);
                if (!Uri.TryCreate(scheme + ":" + path, UriKind.Absolute, out var protocolRelative))
                    throw new UriFormatException($"Invalid scheme-relative resource URI: {path}");
                return NormalizeUri(protocolRelative);
            }

            // A single leading slash is application-root-relative locally and
            // origin-root-relative when a hierarchical URI base is active.
            if (IsApplicationRootAddress(path) && !string.IsNullOrEmpty(remoteBase))
                return NormalizeUri(new Uri(new Uri(remoteBase, UriKind.Absolute), path));

            if (IsApplicationRootAddress(path))
                return base.Normalize(path, basePath);

            // Resolve dot-relative, query-only, and fragment-only references against
            // any hierarchical URI base, not just HTTP(S).
            if (IsDotRelative(path))
            {
                if (!string.IsNullOrEmpty(remoteBase))
                    return NormalizeUri(new Uri(new Uri(remoteBase, UriKind.Absolute), path));
                if (hasFileBase)
                    return base.Normalize(path, localBase.LocalPath);
                return base.Normalize(path, basePath);
            }

            if ((path.StartsWith("?", StringComparison.Ordinal) ||
                 path.StartsWith("#", StringComparison.Ordinal)) &&
                !string.IsNullOrEmpty(remoteBase))
                return NormalizeUri(new Uri(new Uri(remoteBase, UriKind.Absolute), path));

            return base.Normalize(path, basePath);
        }

        private string GetHierarchicalBase(string address)
        {
            return TryGetHierarchicalUri(address, out var uri) ? NormalizeUri(uri) : null;
        }

        private static string NormalizeUri(Uri uri)
        {
            if (uri.IsFile) return Path.GetFullPath(uri.LocalPath);
            return uri.GetComponents(UriComponents.AbsoluteUri, UriFormat.UriEscaped);
        }

        private static bool IsDrivePath(string value) =>
            value.Length >= 2 && char.IsLetter(value[0]) && value[1] == ':';

        private static bool IsBackslashUnc(string value) =>
            value.Length >= 2 && value[0] == '\\' && value[1] == '\\';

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

        private static bool HasUriScheme(string value)
        {
            int colon = value.IndexOf(':');
            if (colon <= 0 || !char.IsLetter(value[0])) return false;
            for (int index = 1; index < colon; index++)
            {
                char character = value[index];
                if (!char.IsLetterOrDigit(character) && character != '+' && character != '.' && character != '-')
                    return false;
            }
            return true;
        }

        private static bool IsHostAddress(string value)
        {
            if (string.IsNullOrWhiteSpace(value) ||
                value.IndexOfAny(new[] { ' ', '\r', '\n', '\t' }) >= 0)
                return false;

            int end = value.IndexOfAny(new[] { '/', '?', '#' });
            string authority = end < 0 ? value : value.Substring(0, end);
            if (string.IsNullOrEmpty(authority)) return false;

            if (IPAddress.TryParse(authority, out _)) return true;

            if (authority.StartsWith("[", StringComparison.Ordinal))
            {
                int closingBracket = authority.IndexOf(']');
                if (closingBracket <= 1 ||
                    !IPAddress.TryParse(authority.Substring(1, closingBracket - 1), out _))
                    return false;
                string remainder = authority.Substring(closingBracket + 1);
                return remainder.Length == 0 ||
                       (remainder[0] == ':' && IsPort(remainder.Substring(1)));
            }

            int colon = authority.LastIndexOf(':');
            if (colon >= 0)
            {
                string port = authority.Substring(colon + 1);
                if (!IsPort(port)) return false;
                authority = authority.Substring(0, colon);
            }

            int userInfo = authority.LastIndexOf('@');
            if (userInfo >= 0) authority = authority.Substring(userInfo + 1);
            if (Uri.CheckHostName(authority) == UriHostNameType.Unknown) return false;
            return authority.IndexOf('.') >= 0 ||
                   string.Equals(authority, "localhost", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsPort(string value) =>
            !string.IsNullOrEmpty(value) &&
            int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out int port) &&
            port >= 0 && port <= 65535;

        private static string FormatHostAddress(string value)
        {
            int end = value.IndexOfAny(new[] { '/', '?', '#' });
            string authority = end < 0 ? value : value.Substring(0, end);
            if (authority.StartsWith("[", StringComparison.Ordinal)) return value;
            if (IPAddress.TryParse(authority, out var address) &&
                address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetworkV6)
                return "[" + authority + "]" + (end < 0 ? "" : value.Substring(end));
            return value;
        }

        private static string GetUriScheme(string address)
        {
            return TryGetHierarchicalUri(address, out var uri) ? uri.Scheme : null;
        }

        private static bool TryGetHierarchicalUri(string address, out Uri uri)
        {
            uri = null;
            if (string.IsNullOrWhiteSpace(address)) return false;
            int separator = address.IndexOf("://", StringComparison.Ordinal);
            if (separator <= 0 ||
                !Uri.TryCreate(address, UriKind.Absolute, out uri) ||
                !string.Equals(uri.Scheme, address.Substring(0, separator), StringComparison.OrdinalIgnoreCase) ||
                uri.IsFile || string.IsNullOrEmpty(uri.Host))
            {
                uri = null;
                return false;
            }
            return true;
        }

        private static bool TryGetFileBase(string basePath, out Uri uri)
        {
            uri = null;
            if (string.IsNullOrWhiteSpace(basePath) ||
                !basePath.StartsWith("file:", StringComparison.OrdinalIgnoreCase))
                return false;
            if (!Uri.TryCreate(basePath, UriKind.Absolute, out uri) || !uri.IsFile)
                throw new UriFormatException($"Invalid local file base URI: {basePath}");
            return true;
        }
    }
}
