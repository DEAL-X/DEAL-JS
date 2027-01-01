using System;
using System.Linq;
using System.Text.RegularExpressions;
using MiMFa.Engine;
using MiMFa.Engine.Tokenizer;
using MiMFa.Engine.Core;
using MiMFa.Engine.Model;
using MiMFa.Engine.Walker;
using System.Collections.Generic;
using MiMFa.Engine.Put;
using System.IO;
using MiMFa.Core.Resources;

namespace MiMFa.Engine.DEAL.JS
{
    public class Tokenizer : JavaScript.Tokenizer
    {
        public new Engine Engine { get; set; }
        public Dictionary<string, TokenType> Acceptors { get; set; } = new Dictionary<string, TokenType>();
        public Dictionary<string, TokenType> DataAcceptors { get; set; } = new Dictionary<string, TokenType>();
        public Dictionary<string, string> CaseAcceptors { get; set; } = new Dictionary<string, string>();

        protected TokenType? SwitchToken { get; set; }
        protected bool SwitchPath { get; set; } = false;
        protected bool SwitchNamespace { get; set; } = false;
        protected bool SwitchParent { get; set; } = false;

        public Token LastToken = null;

        public override bool Initialize(MiMFa.Engine.Engine engine)
        {
            if (engine != null) base.Initialize(Engine = engine as Engine);
            return true;
        }

        public override object Transform(object input, MiMFa.Engine.Engine compiler)
        {
            var source = (string)input;
            // Accept accessibility before an async-generator declaration as well as
            // after its declaration keyword: "Public async * command name".
            source = Regex.Replace(
                source,
                @"\b(public|private|internal|protected)[ \t]+(async[ \t]*\*[ \t]+)(command|function|def)\b",
                "$1 $3 $2",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant
            );
            source = Regex.Replace(source, @"(^[\t ]*)[\*\+\-><]([\t ])(?!\s)", "$1 $2", RegexOptions.Multiline);
            return base.Transform(source, compiler);
        }
        public override IEnumerable<Token> Tokenize(CodeWalker walker, MiMFa.Engine.Engine engine = null)
        {
            foreach (var item in base.Tokenize(walker, engine))
                yield return LastToken = item;
        }

        protected override Token TokenizeCode(CodeWalker walker)
        {
            if (SwitchParent)
            {
                SwitchParent = false;
                return base.TokenizeCode(walker);
            }
            walker.MoveToProcedure();
            if (this.SwitchToken != null)
                if (Regex.IsMatch(walker.Front, @"[{}\[\]()""'`;:,]", RegexOptions.CultureInvariant))
                {
                    this.SwitchToken = null;
                    this.SwitchPath = false;
                }
                else
                {
                    var type = this.SwitchToken.Value;
                    var isPathAddress = this.SwitchPath;
                    this.SwitchToken = null;
                    this.SwitchPath = false;
                    var next = walker.Peek(1);
                    var strict = (walker.Front == "@" && (next == "\"" || next == "'" || next == "`"));
                    if ((type & TokenType.StringData) != 0)
                        if (strict || walker.Front == "\"" || walker.Front == "'" || walker.Front == "`")
                        {
                            var token = TokenizeString(walker, walker.Position, strict);
                            return GetAcceptedToken(type, token.Value, token.Position);
                        }
                        else if (!isPathAddress && walker.Front == "/" && next != "/" && next != "*")
                        {
                            var p = walker.Walk() + string.Join("", walker.WalkUntil(c => Regex.IsMatch(c, "/", RegexOptions.CultureInvariant) && (walker.Peek(-1) != "\\" || walker.Peek(-2) == "\\")));
                            p += walker.Walk() + string.Join("", walker.WalkWhile(c => Regex.IsMatch(c, "[gimsuy]", RegexOptions.IgnoreCase)));
                            return GetAcceptedToken(TokenType.PatternData, p, walker.Position);
                        }
                    return GetAcceptedToken(type, string.Join("", walker.WalkWhile(c => !Regex.IsMatch(c, @"[,;\s]", RegexOptions.CultureInvariant))), walker.Position);
                }
            var switchNameSpace = this.SwitchNamespace;
            if (this.SwitchNamespace) this.SwitchNamespace = false;
            if (walker.Front == "." && !walker.PeekProcedure().StartsWith("...")) this.SwitchNamespace = true;
            else if (!switchNameSpace && walker.Front != null)
            {
                var location = walker.Position;
                var position = walker.Index;

                if (walker.Front == "#")
                {
                    var w = string.Concat(walker.PeekUntil(ch => Regex.IsMatch(ch.ToString(), "[^\\w\\.$#\\s:|]", RegexOptions.CultureInvariant)).ToArray());
                    w = Regex.Match(w, @"^#[\w\.$]+(:\s*[\w|]*)*", RegexOptions.CultureInvariant).Value;
                    if (!string.IsNullOrWhiteSpace(w))
                    {
                        var ws = w.Split(new string[] { "#", ":" }, StringSplitOptions.None);
                        var cmd = ws[1];
                        TokenType? acceptor = ws.Length > 2 ? TokenTypeFromName(ws[2].Trim()) : null;
                        TokenType? dataAcceptor = ws.Length > 3 ? TokenTypeFromName(ws[3].Trim()) : null;
                        SetAcceptedType(cmd, acceptor ?? TokenType.Unknown, dataAcceptor);
                        walker.Remove(location.Index, w.Length);
                        return new Token(acceptor ?? TokenType.Keyword, cmd, walker.Position);
                    }
                }

                location = walker.Position;
                position = walker.Index;
                var word = string.Concat(walker.PeekUntil(ch => Regex.IsMatch(ch.ToString(), @"[^\w\.$\*]", RegexOptions.CultureInvariant)).ToArray());
                var lword = word.ToLower();

                switch (lword)
                {
                    case "reuse":
                    case "use":
                        bool force = lword == "reuse";
                        walker.Move(word.Length);
                        SwitchPath = true;
                        SwitchToken = TokenType.StringData;
                        var src = TokenizeCode(walker)?.Value;
                        if (!string.IsNullOrEmpty(src))
                        {
                            src = src.TrimEnd(';', ',');
                            int libs = UsePath(src, force);
                            if (walker.PeekProcedure() == ";") walker.WalkProcedure();
                            //walker.Replace(location.Index, p == ";"? walker.MoveToProcedure().Location.Index - location.Index : walker.Location.Index - location.Index, res.ToCharArray().Select(c => c.ToString()).ToArray());
                            return GetAcceptedToken(TokenType.Comment, libs <= 0 ? $"// Could not find the {Newtonsoft.Json.JsonConvert.ToString(src)} resource" : (libs > 1 ? $"// Used {libs} resources from {Newtonsoft.Json.JsonConvert.ToString(src)}" : $"// Used {Newtonsoft.Json.JsonConvert.ToString(src)} resource"), location);
                        }
                        else walker.Reset(position);
                        break;
                    case "reserve":
                        walker.Move(word.Length);
                        walker.MoveToProcedure();
                        var key = walker.Front == "#" ? TokenizeCode(walker)?.Value : string.Join("", walker.WalkUntil(c => Regex.IsMatch(c, "[\\s=;,]", RegexOptions.CultureInvariant)));
                        if (!string.IsNullOrEmpty(key))
                        {
                            walker.MoveToProcedure();
                            this.SwitchToken = TokenType.IdentifierKeyword;
                            var m = Regex.IsMatch(walker.Front, "[,;\n]", RegexOptions.CultureInvariant) ? walker.Walk() : TokenizeCode(walker)?.Value;
                            this.SwitchToken = null;
                            if (!string.IsNullOrEmpty(m))
                            {
                                switch (m.ToLower())
                                {
                                    case "\n":
                                    case ",":
                                    case ";":
                                        if (Engine != null) try { Engine.Reserves[key] = ""; } catch { }
                                        return GetAcceptedToken(TokenType.Comment, $"// Reserved {Newtonsoft.Json.JsonConvert.ToString(key)} as a noise", location);
                                    case "be":
                                    case "is":
                                    case "as":
                                    case "=":
                                    case ":":
                                        walker.MoveToProcedure();
                                        var val = TokenizeCode(walker)?.Value ?? "";
                                        try { Engine?.Reserves.Add(key, val); } catch { }
                                        walker.MoveToProcedure();
                                        if (walker.Walk() != ";") walker.Move(-1);
                                        return GetAcceptedToken(TokenType.Comment, $"/* Reserved {Newtonsoft.Json.JsonConvert.ToString(key)} as the {Newtonsoft.Json.JsonConvert.ToString(val.Replace("*/", "*\\/"))} */", location);
                                    default:
                                        walker.Reset(position);
                                        break;
                                }
                            }
                            else walker.Reset(position);
                        }
                        else walker.Reset(position);
                        break;

                    case "new":
                    case "instanceof":
                    case "typeof":
                        SwitchParent = true;
                        break;

                    default:
                        if (Regex.IsMatch(word, @"[\w\.$]", RegexOptions.CultureInvariant) && word.StartsWith("*") && word.EndsWith("*"))
                        {
                            var cmd = word.Trim('*');
                            SetAcceptedType(cmd);
                            walker.Replace(location, word.Length, cmd.ToCharArray().Select(v => v.ToString()).ToArray());
                            //return new Token(TokenType.Keyword, cmd, walker.Position);
                        }
                        break;
                }

                var current = walker.Front;
                if (current != null)
                {
                    location = walker.Position;
                    word = string.Concat(walker.PeekUntil(ch => Regex.IsMatch(ch.ToString(), "[^\\w\\.$]", RegexOptions.CultureInvariant)).ToArray());
                    lword = word.ToLower();

                    switch (lword)
                    {
                        case "command":
                        case "def":
                        case "namespace":
                        case "begin":
                        case "doing":
                        case "end":
                        case "consider":
                            ReservesScrubber(word);
                            walker.Move(word.Length);
                            return GetAcceptedToken(TokenType.Statement, word, location);

                        case "variable":
                        case "constant":
                        case "private":
                        case "internal":
                        case "protected":
                        case "public":
                            walker.Move(word.Length);
                            walker.MoveToProcedure();
                            return new Token(TokenType.Statement, word, location);

                        case "by":
                            // BY is the single canonical token. Core-language aliases
                            // are rewritten to this word by ReservesApplier before parsing.
                            walker.Move(word.Length);
                            return GetAcceptedToken(TokenType.DelimiterSymbol, "by", location);

                        case "as":
                            //ReservesScrubber(word);
                            //SwitchToken = TokenType.StringData;
                            //walker.Replace(location, word.Length, ",");
                            ReservesScrubber(word);
                            walker.Move(word.Length);
                            return GetAcceptedToken(TokenType.Middle, word, location);

                        case "where":
                        case "order":
                        case "distinct":
                        case "limit":
                        case "offset":
                            ReservesScrubber(word);
                            walker.Move(word.Length);
                            return GetAcceptedToken(TokenType.Suffix, word, location);

                        case "insert":
                        case "delete":
                        case "update":
                        case "select":
                        case "collect":
                            ReservesScrubber(word);
                            walker.Move(word.Length);
                            return GetAcceptedToken(TokenType.Start, word, location);

                        case "will":
                            ReservesScrubber(word);
                            walker.Move(word.Length);
                            return GetAcceptedToken(TokenType.Start, word, location);
                        case "then":
                        case "otherwise":
                        case "anyway":
                            ReservesScrubber(word);
                            walker.Move(word.Length);
                            return GetAcceptedToken(TokenType.Suffix, word, location);

                        case "arguments":
                            ReservesScrubber(word);
                            walker.Move(word.Length);
                            return GetAcceptedToken(TokenType.IdentifierKeyword, word, location);

                        case "resolve":
                        case "reject":
                            ReservesScrubber(word);
                            walker.Move(word.Length);
                            return GetAcceptedToken(TokenType.FunctionKeyword, word, location);

                        case "is":
                        case "be":
                        case "not":
                        case "equal":
                        case "equals":
                            ReservesScrubber(word);
                            walker.Move(word.Length);
                            return GetAcceptedToken(TokenType.Middle | TokenType.Symbol, word, location);
                    }

                    if (ReservesApplier(walker, word, location))
                        return TokenizeCode(walker);

                    if (current == "\\")
                        return TokenizeXPath(walker, location);

                    if (current == "#")
                    {
                        word = string.Join("", walker.WalkWhile(w => w == "#"));
                        if (word.Length <= 6) return GetAcceptedToken(TokenType.Statement, word, location);
                    }

                    var p = string.Concat(walker.PeekUntil(ch => string.IsNullOrWhiteSpace(ch) || ",;[]".Contains(ch)).ToArray());
                    if (Regex.IsMatch(p, @"^((\w+:)|\.)[\/\\]([\/\\]([^,;\s\[\]\(\)\{\}\/\\]|(\$\{[\w\W]+\}))*)+$", RegexOptions.CultureInvariant))
                        return TokenizePath(walker, location);

                    var next = walker.Peek(1);
                    if (current == "@")
                        if (next == "\"" || next == "'" || next == "`") // Is an unescaped string
                            return TokenizeString(walker, location, true);
                        else if (Regex.IsMatch(next, @"\w", RegexOptions.CultureInvariant)) // Is a pure and unchanged word
                        {
                            walker.Walk();
                            return GetAcceptedToken(TokenType.UndefinedData, string.Concat(walker.WalkWhile(ch => Regex.IsMatch(ch, @"\w"))), location);
                        }
                    if (current == "`" && next == "`" && walker.Peek(2) == "`")
                    {
                        int sind = walker.Index;
                        walker.Move(3);
                        string tech = "";
                        if (!string.IsNullOrWhiteSpace(walker.Front))
                            tech = string.Concat(walker.WalkWhile(ch => Regex.IsMatch(ch, @"\w")));
                        var value = string.Concat(walker.WalkUntil(ch => ch == "`" && walker.Peek(1) == "`" && walker.Peek(2) == "`"));
                        if (string.IsNullOrWhiteSpace(value) || !value.Contains("\n"))
                        {
                            value = tech + value;
                            tech = null;
                        }
                        walker.Move(3);
                        switch (tech)
                        {
                            case "deal":
                            case "djs":
                                walker.Replace(sind, walker.Index-sind, value.ToArray().Select(v=>v+"").ToArray());
                                walker.Index = sind;
                                return TokenizeCode(walker);
                            case "_":
                                return GetAcceptedToken(TokenType.UndefinedData, $"{{{value}}}", location);
                        }
                        return GetAcceptedToken(TokenType.UndefinedData, value, location);
                    }
                    if (current == "-" && next == ">")
                        walker.Replace("=");
                }
            }

            var wrd = string.Concat(walker.PeekUntil(ch => Regex.IsMatch(ch.ToString(), "[^\\w\\.$]", RegexOptions.CultureInvariant)).ToArray());
            var tk = GetAcceptedToken(TokenType.Unknown, wrd, walker.Position);
            if (!switchNameSpace && tk.Value != wrd)
                walker.Replace(walker.Position, wrd.Length, tk.Value.ToCharArray().Select(v => v.ToString()).ToArray());
            if (!switchNameSpace && tk.Type != TokenType.Unknown)
            {
                var ntk = base.TokenizeCode(walker);
                return ntk.Update(ntk.Type | tk.Type);
            }
            else return base.TokenizeCode(walker);
        }
        protected override Token TokenizeNumber(CodeWalker walker, Position location)
        {
            var value = string.Concat(walker.WalkWhile(ch => Regex.IsMatch(ch, @"[\-\+_0-9.ebxo]", RegexOptions.IgnoreCase)).ToArray());
            if(value.ToLower() == "0x") value += string.Concat(walker.WalkWhile(ch => Regex.IsMatch(ch, "[0-9.a-f]", RegexOptions.IgnoreCase)).ToArray());
            else value += string.Concat(walker.WalkWhile(ch => Regex.IsMatch(ch, "[0-9.]", RegexOptions.IgnoreCase)).ToArray());
            if(!value.EndsWith(".")) walker.WalkWhile(ch => Regex.IsMatch(ch, @"\w", RegexOptions.IgnoreCase)).ToArray();
            return new Token(TokenType.NumberData, value, location);
        }

        protected virtual Token TokenizeXPath(CodeWalker walker, Position location)
        {
            walker.Walk();
            var value = string.Concat(walker.WalkUntil(ch => ch == "\\" && walker.Peek(-1) != Engine?.Options?.Escape).ToArray());
            walker.Walk();
            return GetAcceptedToken(TokenType.StringData, value, location);
        }
        protected virtual Token TokenizePath(CodeWalker walker, Position location)
        {
            var value = string.Concat(walker.WalkUntil(ch => string.IsNullOrWhiteSpace(ch) || ",;[]".Contains(ch)).ToArray());
            return GetAcceptedToken(Regex.IsMatch(value, @"\$\{[\w\W]+\}") ? TokenType.TemplateStringData : TokenType.StringData, value, location);
        }

        protected virtual int UsePath(string path, bool force = false, bool remoteSource = false)
        {
            if (string.IsNullOrWhiteSpace(path)) return 0;
            var remoteBase = (Engine.Resource as UniversalResourceProvider)?.CurrentRemoteAddress;
            // Keep the calling source identity for local ./ and ../ imports. Remote
            // modules use their active URL as the base; plain names remain CWD-relative.
            var baseAddress = remoteBase ?? Engine.Input?.Source;
            var resolved = Engine.Resource.Normalize(path, baseAddress) ?? path;
            // Bare module names first retain their process-relative meaning. If that
            // address does not exist, also allow the stable application root so
            // Console commands such as "use test" work independently of its CWD.
            bool isBareLocalAddress = !Path.IsPathRooted(path) &&
                !path.StartsWith(".", StringComparison.Ordinal) &&
                !path.StartsWith("~", StringComparison.Ordinal) &&
                !Uri.TryCreate(path, UriKind.Absolute, out _);
            if (isBareLocalAddress && !Engine.Resource.Exists(resolved))
            {
                var applicationRootAddress = Engine.Resource.Normalize("/" + path.TrimStart('/', '\\'));
                if (Engine.Resource.Exists(applicationRootAddress))
                    resolved = applicationRootAddress;
            }
            if (!Path.IsPathRooted(resolved) &&
                !(resolved.Length >= 2 && char.IsLetter(resolved[0]) && resolved[1] == ':') &&
                Uri.TryCreate(resolved, UriKind.Absolute, out var address))
            {
                if (address.Scheme == Uri.UriSchemeHttp || address.Scheme == Uri.UriSchemeHttps)
                    return UseUrl(resolved, force);
                if (address.IsFile) resolved = address.LocalPath;
                else throw new NotSupportedException($"A DEAL source cannot be loaded from URI scheme '{address.Scheme}'.");
            }
            var provider = Engine.Resource as UniversalResourceProvider;
            var previousRemoteAddress = provider?.CurrentRemoteAddress;
            if (provider != null && !remoteSource) provider.CurrentRemoteAddress = null;
            try
            {
                if (!string.IsNullOrEmpty(resolved) && (resolved.EndsWith(Path.DirectorySeparatorChar.ToString()) || resolved.EndsWith(Path.AltDirectorySeparatorChar.ToString())))
                    return UseFolder(resolved, force);
                int num;
                return (num = UseFile(resolved, force)) > 0 ? num : UseFolder(resolved, force);
            }
            finally
            {
                if (provider != null && !remoteSource) provider.CurrentRemoteAddress = previousRemoteAddress;
            }
        }
        protected virtual int UseUrl(string url, bool force = false)
        {
            if (!Engine.Transfer.IsAlive) Engine.Transfer.Initial();
            var resolvedUrl = Engine.Resource?.Normalize(url) ?? url;
            var uri = new Uri(resolvedUrl, UriKind.Absolute);
            var extension = Path.GetExtension(uri.AbsolutePath)?.ToLowerInvariant();
            if (!Engine.AllowanceExtension.Any(f=>f == extension)) extension = Engine.DefaultExtension;
            var tempDirectory = Path.GetFullPath(Engine.Resource.TempDirectory);
            var tempDirectoryUri = new Uri(tempDirectory.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar).AbsoluteUri;
            Engine.Resource.CreateDirectory(tempDirectoryUri);
            var cachePath = Path.GetFullPath(Path.Combine(tempDirectory, resolvedUrl.GetHashCode() + extension));
            var path = new Uri(cachePath).AbsoluteUri;
            if (!Engine.Resource.Exists(path))
            {
                var resp = Engine.Transfer.Get(resolvedUrl);
                if (!resp.Value<bool>("ok")) return 0;
                var encoded = resp.Value<byte[]>("data") ?? null;
                var content = System.Text.Encoding.UTF8.GetString(encoded);
                Engine.Resource.SetFileText(path, content);
            }
            var provider = Engine.Resource as UniversalResourceProvider;
            var previousRemoteAddress = provider?.CurrentRemoteAddress;
            if (provider != null) provider.CurrentRemoteAddress = resolvedUrl;
            try { return UsePath(path, force, true); }
            finally { if (provider != null) provider.CurrentRemoteAddress = previousRemoteAddress; }
        }
        protected virtual int UseFolder(string folder, bool force = false)
        {
            if (string.IsNullOrWhiteSpace(folder)) return 0;
            folder = Regex.Replace(folder, @"[/\\\\]$", "");
            int results = 0;
            try
            {
                if (Engine.Resource.Exists(folder))
                {
                    var directoryEntry = Engine.Resource.Normalize(folder + "/.djs");
                    if (Engine.Resource.Exists(directoryEntry))
                    {
                        results = UseFile(directoryEntry, force);
                        if (results > 0) return results;
                    }

                    results = UseFile(folder + Path.DirectorySeparatorChar, force);
                    if (results > 0) return results;

                    foreach (var address in Engine.Resource.GetFolderContents(folder))
                        if (address.Name?.StartsWith(Engine.UseDetachmentSymbol) == false)
                        {
                            if (address.IsFile) results += UseFile(address.Path, force);
                            else if (address.IsFolder) results += UseFolder(address.Path, force);
                        }
                }
            }
            catch (Exception error)
            {
                Engine.OnLogged(error.Message, LogStatus.Error);
            }
            return results;
        }
        protected virtual int UseFile(string file, bool force = false)
        {
            if (string.IsNullOrWhiteSpace(file)) return 0;

            int num = 0;
            bool isRemote = (Engine.Resource as UniversalResourceProvider)?.CurrentRemoteAddress != null;
            bool isDirectoryEntry = string.Equals(Path.GetFileName(file.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)), ".djs", StringComparison.OrdinalIgnoreCase);
            if (!isRemote && !Path.HasExtension(file) && !isDirectoryEntry)
            {
                foreach (var item in Engine.AllowanceExtension)
                {
                    num = UseFile(file + item, force);
                    if (num > 0) return num;
                }
                return num;
            }
            file = Path.IsPathRooted(file) ? Path.GetFullPath(file) : Engine.Resource.Normalize(file);
            try
            {
                if (!Engine.Resource.Exists(file)) return 0;
                var entity = Engine.Resource.Entity(file);
                if (!entity.IsFile) return 0;

                // Record the reference even when its source was loaded earlier in this
                // engine session; the current output still needs the module's code.
                Engine.RegisterUsedDependency(file);
                if (!force && Engine.HasDependency(file)) return 1;

                if (!isRemote && (entity.Name?.StartsWith(Engine.UseAttachmentSymbol) != true))
                {
                    foreach (var attachment in Directory.GetFiles(Path.GetDirectoryName(entity.Path), Engine.UseAttachmentSymbol + "*"))
                        num += UseFile(attachment, force);

                    // The parent entry may already import this file. Check again before
                    // executing it so directory initialization cannot redeclare its symbols.
                    if (Engine.HasDependency(file) && !force) return num > 0 ? num : 1;
                }

                int count = Engine.Dependencies.Count;
                if (Engine.UseDependency(
                    new Input(Engine.Resource.GetFileText(file, System.Text.Encoding.UTF8), file),
                    force
                ))
                    // UseDependency executes a nested compile, which clears the active
                    // USE collection. Re-register this source for the parent output.
                    Engine.RegisterUsedDependency(file);
                return num + Engine.Dependencies.Count - count;
            }
            catch (Exception error)
            {
                Engine.OnLogged(error.Message, LogStatus.Error);
                return num;
            }
        }

        protected virtual TokenType? TokenTypeFromName(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return null;
            if (name.Contains("|"))
            {
                TokenType? combined = null;
                foreach (var item in name.Split('|'))
                    if (combined.HasValue) combined = ((TokenTypeFromName(item) ?? combined) | combined);
                    else combined = TokenTypeFromName(item);
                return combined;
            }
            switch (name.ToLower())
            {
                case "u":
                    return TokenType.Unknown;

                case "n":
                    return TokenType.None;

                case "s":
                    return TokenType.Statement;

                case "y":
                    return TokenType.Symbol;

                case "p":
                    return TokenType.Scope;

                case "o":
                    return TokenType.Start;

                case "c":
                    return TokenType.Suffix;

                case "d":
                    return TokenType.Data;
                case "path":
                case "xpath":
                    return TokenType.StringData;
                case "template":
                    return TokenType.TemplateStringData;
                case "short":
                case "int":
                case "long":
                case "float":
                case "single":
                case "double":
                    return TokenType.NumberData;
                case "regex":
                    return TokenType.PatternData;
                case "bool":
                    return TokenType.BooleanData;

                case "k":
                    return TokenType.Keyword;

                case "m":
                    return TokenType.Middle;

                case "z":
                    return TokenType.Comment;

                default:
                    TokenType result = TokenType.None;
                    if (
                        Enum.TryParse(name, true, out result) ||
                        Enum.TryParse(name + "Symbol", true, out result) ||
                        Enum.TryParse(name + "Scope", true, out result) ||
                        Enum.TryParse(name + "Data", true, out result) ||
                        Enum.TryParse(name + "Keyword", true, out result)
                    )
                        return result;
                    else return null;
            }
        }

        protected virtual void SetAcceptedType(string name, TokenType? acceptor = null, TokenType? dataAcceptor = null)
        {
            string lname = name.ToLower();
            if (acceptor.HasValue) Acceptors[lname] = acceptor.Value;
            if (dataAcceptor.HasValue) DataAcceptors[lname] = dataAcceptor.Value;
            CaseAcceptors[lname] = name;
            //Engine.SetDefinitionCommand(name, acceptor??TokenType.Keyword, 0);
        }
        protected virtual Token GetAcceptedToken(TokenType type, string name, Position location = null)
        {
            string lname = name.ToLower();
            bool iscommand = LastToken == null || (
                !LastToken.Is(".") &&
                (type & TokenType.StringData) == 0 &&
                (type & TokenType.Comment) == 0
            );
            if (iscommand && DataAcceptors.ContainsKey(lname))
                SwitchToken = DataAcceptors[lname];
            return new Token(
                iscommand && Acceptors.ContainsKey(lname) ? Acceptors[lname] | type : type,
                iscommand && CaseAcceptors.ContainsKey(lname) ? CaseAcceptors[lname] : name,
                location
            );
        }


        private bool IsJavaScriptIdentifierUse(CodeWalker walker, string word, string replacement)
        {
            // "each" is also a JavaScript helper name. Keep it intact when it
            // occupies an identifier position; otherwise retain its noise-word behavior.
            if (!string.Equals(word, "each", StringComparison.OrdinalIgnoreCase) ||
                !string.IsNullOrEmpty(replacement))
                return false;

            var previous = LastToken?.Value;
            var next = walker.Peek(word.Length);
            if (next == "(" || next == "=" || next == "," || next == ")" ||
                next == "]" || next == "}" || next == ":" || next == "." || next == ";")
                return true;

            return string.Equals(previous, "var", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(previous, "let", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(previous, "const", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(previous, "function", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(previous, "command", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(previous, "def", StringComparison.OrdinalIgnoreCase) ||
                previous == "(" || previous == "[" || previous == "," ||
                previous == "=" || previous == "return" || previous == "=>";
        }

        protected virtual bool ReservesApplier(CodeWalker walker, string word, Position location)
        {
            try
            {
                var t = GetAcceptedToken(TokenType.Unknown, word);
                bool setAcc = t.Type != TokenType.Unknown;
                foreach (var reserve in Engine.Reserves)
                {
                    if (word == reserve.Key)
                    {
                        if (IsJavaScriptIdentifierUse(walker, word, reserve.Value)) return false;
                        if (setAcc) SetAcceptedType(reserve.Value, t.Type);
                        if (word == reserve.Value) SwitchNamespace = true;
                        else walker.Replace(location.Index, word.Length, reserve.Value.ToCharArray().Select(v => v.ToString()).ToArray());
                        return true;
                    }
                }
                var lw = word.ToLower();
                foreach (var reserve in Engine.Reserves)
                {
                    if (lw == reserve.Key.ToLower())
                    {
                        if (setAcc) SetAcceptedType(reserve.Value, t.Type);
                        if (word == reserve.Value) SwitchNamespace = true;
                        else walker.Replace(location.Index, word.Length, reserve.Value.ToCharArray().Select(v => v.ToString()).ToArray());
                        return true;
                    }
                }
            }
            catch { }
            if (word.Contains(".")) return ReservesApplier(walker, word.Split('.').First(), location);
            return false;
        }
        protected virtual int ReservesScrubber(string word)
        {
            word = word.ToLower();
            int d = 0;
            try
            {
                var reserves = Engine?.Reserves;
                if (reserves != null)
                {
                    var keys = reserves.Keys.ToArray();
                    for (int index = 0; index < keys.Length; index++)
                        if (keys[index].ToLower() == word)
                            if (reserves.Remove(keys[index])) d++;
                }
            }
            catch { }
            return d;
        }
    }
}