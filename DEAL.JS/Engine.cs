using MiMFa.Core.Resources;
using MiMFa.Engine.Core;
using MiMFa.Engine.JavaScript;
using MiMFa.Engine.Model;
using MiMFa.Engine.Put;
using MiMFa.Engine.Stage;
using System;
using System.Collections.Generic;
using System.Linq;

namespace MiMFa.Engine.DEAL.JS
{
    public class Engine : JavaScript.Engine
    {
        public string UniversalName { get; set; } = "globalThis";
        public string GlobalName { get; set; } = "global";
        public string LocalName { get; set; } = "this";

        /// <summary>The namespace currently active while assembling a namespace body.</summary>
        public string Namespace { get; private set; } = "";
        public string Accessibility { get; set; } = "";

        public string UseAttachmentSymbol { get; set; } = "+";
        public string UseDetachmentSymbol { get; set; } = "-";
        public List<string> AllowanceExtension { get; set; } = new List<string>() { ".js", ".djs", ".deal" };
        public List<string> AcceptanceExtension { get; set; } = new List<string>() { ".djs", ".deal" };
        public string DefaultExtension { get; set; } = ".djs";

        public Keywords ActionCommands { get; } = new Keywords("", TokenType.Unknown, -1);
        public Keywords FunctionCommands { get; } = new Keywords("", TokenType.Unknown, -1);
        public Keywords DefinitionCommands { get; } = new Keywords("", TokenType.Unknown, -1);

        public Dictionary<string, string> Reserves { get; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        private void EnsureNamespacePath(string namespaceName)
        {
            if (string.IsNullOrWhiteSpace(namespaceName)) return;
            foreach (var registry in new[] { Keywords, ActionCommands, FunctionCommands, DefinitionCommands })
            {
                var current = registry;
                foreach (var part in namespaceName.Split(new[] { '.' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    var key = ReferenceEquals(registry, Keywords) ? part : part.ToLowerInvariant();
                    if (!current.TryGetValue(key, out var child))
                        current[key] = child = new Keywords(part, TokenType.Unknown, -1);
                    current = child;
                }
            }
        }

        public virtual string EnterNamespace(string name)
        {
            var previous = Namespace;
            if (!string.IsNullOrWhiteSpace(name))
                Namespace = string.IsNullOrWhiteSpace(previous) ? name.Trim('.') : previous + "." + name.Trim('.');
            EnsureNamespacePath(Namespace);
            return previous;
        }
        public virtual void EnsureNamespace(string name)
        {
            EnsureNamespacePath(name);
        }

        public virtual void ExitNamespace(string previousNamespace)
        {
            Namespace = previousNamespace ?? "";
        }
        public virtual string QualifyName(string name)
        {
            if (string.IsNullOrWhiteSpace(name) || name.Contains(".") || string.IsNullOrWhiteSpace(Namespace))
                return name;
            return Namespace + "." + name;
        }

        private Keywords GetScopedEntry(Keywords registry, string name, TokenType? type = null)
        {
            if (registry == null || string.IsNullOrWhiteSpace(name)) return null;
            if (name.Contains("."))
                return type.HasValue ? registry.Get(type.Value, name.Split('.')) : registry.Get(name.Split('.'));

            var scope = Namespace;
            while (!string.IsNullOrWhiteSpace(scope))
            {
                var candidate = scope + "." + name;
                var scoped = type.HasValue ? registry.Get(type.Value, candidate.Split('.')) : registry.Get(candidate.Split('.'));
                if (scoped != null) return scoped;
                int dot = scope.LastIndexOf('.');
                scope = dot < 0 ? "" : scope.Substring(0, dot);
            }
            return type.HasValue ? registry.Get(type.Value, name.Split('.')) : registry.Get(name.Split('.'));
        }
        private static int AccessibilityPriority(string accessibility)
        {
            switch ((accessibility ?? "").ToLowerInvariant())
            {
                case "local": return -1;
                case "private": return 0;
                case "protected": return 1;
                case "internal": return 2;
                case "public": return 3;
                default: return 4;
            }
        }

        private IEnumerable<Keywords> FindRegisteredEntries(Keywords registry, string name, bool ignoreCase)
        {
            if (registry == null || string.IsNullOrWhiteSpace(name)) return Enumerable.Empty<Keywords>();
            var parts = name.Split('.');
            if (ignoreCase) parts = parts.Select(part => part.ToLowerInvariant()).ToArray();
            return registry.GetDefinitions(parts);
        }

        private Keywords FindRegisteredEntry(string name, string namespaceName)
        {
            var qualifiedName = string.IsNullOrWhiteSpace(namespaceName) ? name : namespaceName + "." + name;
            return FindRegisteredEntries(Keywords, qualifiedName, false)
                .Concat(FindRegisteredEntries(ActionCommands, qualifiedName, true))
                .Concat(FindRegisteredEntries(FunctionCommands, qualifiedName, true))
                .Concat(FindRegisteredEntries(DefinitionCommands, qualifiedName, true))
                .OrderBy(entry => AccessibilityPriority(entry.Accessibility))
                .ThenByDescending(entry => entry.Locality)
                .FirstOrDefault();
        }

        private string ApplyRegisteredAccessibility(Keywords entry, string qualifiedName)
        {
            switch ((entry?.Accessibility ?? "").ToLowerInvariant())
            {
                case "local": return qualifiedName.Substring(qualifiedName.LastIndexOf('.') + 1);
                case "public": return UniversalName + "." + qualifiedName;
                case "internal": return GlobalName + "." + qualifiedName;
                case "protected": return qualifiedName;
                case "private": return LocalName + "." + qualifiedName;
                default: return qualifiedName;
            }
        }

        public virtual string ResolveRegisteredName(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return name;
            EnsureNamespacePath(Namespace);

            if (name.StartsWith(UniversalName + ".", StringComparison.Ordinal) ||
                name.StartsWith(GlobalName + ".", StringComparison.Ordinal) ||
                name.StartsWith(LocalName + ".", StringComparison.Ordinal) ||
                name.StartsWith("this.", StringComparison.Ordinal)) return name;

            if (name.Contains("."))
            {
                var parts = name.Split('.');
                var explicitNamespace = string.Join(".", parts.Take(parts.Length - 1));
                EnsureNamespacePath(explicitNamespace);
                var explicitSymbol = FindRegisteredEntry(parts[parts.Length - 1], explicitNamespace);
                return explicitSymbol == null ? name : ApplyRegisteredAccessibility(explicitSymbol, name);
            }

            var scope = Namespace;
            while (true)
            {
                var symbol = FindRegisteredEntry(name, scope);
                if (symbol != null)
                {
                    var qualifiedName = string.IsNullOrWhiteSpace(scope) ? name : scope + "." + name;
                    return ApplyRegisteredAccessibility(symbol, qualifiedName);
                }
                if (string.IsNullOrWhiteSpace(scope)) break;
                int dot = scope.LastIndexOf('.');
                scope = dot < 0 ? "" : scope.Substring(0, dot);
            }
            return name;
        }

        private bool SetRegisteredEntry(Keywords registry, string name, TokenType type, int location, object metadata, string defaultAccessibility, bool ignoreCase)
        {
            var parts = name.Split('.');
            var keys = parts.Select(n => new KeyValuePair<string, string>(ignoreCase ? n.ToLowerInvariant() : n, n)).ToArray();
            string namespaceName = parts.Length > 1 ? string.Join(".", parts.Take(parts.Length - 1)) : "";
            string accessibility = string.IsNullOrWhiteSpace(Accessibility) ? defaultAccessibility : Accessibility;
            EnsureNamespacePath(namespaceName);
            return registry.Set(type, location, metadata, namespaceName, accessibility, keys);
        }

        public virtual int RemoveScopedRegistrations(int fromLocality)
        {
            return Keywords.RemoveAll(fromLocality)
                + ActionCommands.RemoveAll(fromLocality)
                + FunctionCommands.RemoveAll(fromLocality)
                + DefinitionCommands.RemoveAll(fromLocality);
        }

        public override bool SetKeyword(Node node, object metadata = null)
        {
            if (node == null) return false;
            var name = QualifyName(node.Token.Value);
            return SetRegisteredEntry(Keywords, name, node.Token.Type, node.Location, metadata, "Private", false);
        }

        /// <summary>
        /// Registers a JavaScript lexical binding. Local bindings shadow namespace
        /// accessibility declarations but are emitted as ordinary lexical names.
        /// </summary>
        public virtual bool SetLocalKeyword(Node node)
        {
            if (node == null) return false;
            var name = QualifyName(node.Token.Value);
            return SetRegisteredEntry(Keywords, name, node.Token.Type, node.Location, null, "Local", false);
        }

        public override Keywords GetKeyword(string name) => GetScopedEntry(Keywords, name);
        public override Keywords GetKeyword(string name, TokenType type) => GetScopedEntry(Keywords, name, type);

        public Engine(StageBase[] compileStages = null, StageBase executeStage = null, Options options = null, ResourceProvider resourceProvider = null)
            : base(compileStages ?? new StageBase[] {
                    new Tokenizer(),
                    new Preprocessor(),
                    new Parser(),
                    new Assembler(),
                    new Generator()
                }, executeStage, options ?? new Options(), resourceProvider ?? new UniversalResourceProvider() )
        {
        }

        // Compile nested template-literal expressions as JavaScript expression fragments.
        // This is called explicitly by the JavaScript tokenizer; ordinary Compile calls
        // always retain the global execution wrapper.
        public virtual string CompileFragment(string content)
        {
            Output op = base.Compile(content, null);
            string fragment = (op?.Content ?? string.Empty).TrimEnd();
            if (fragment.EndsWith(";", StringComparison.Ordinal))
                fragment = fragment.Substring(0, fragment.Length - 1).TrimEnd();
            return fragment + Environment.NewLine;
        }

        private static bool IsIdentifierStart(char value)
        {
            return char.IsLetter(value) || value == '_' || value == '

        public virtual bool SetActionCommand(Node node, object metadata = null)
        {
            if (node == null) return false;
            var name = QualifyName(node.Token.Value);
            return SetRegisteredEntry(ActionCommands, name, node.Token.Type, node.Location, metadata, "Internal", true);
        }
        public virtual Keywords GetActionCommand(string name) => GetScopedEntry(ActionCommands, name.ToLowerInvariant());
        public virtual Keywords GetActionCommand(params string[] namesHierarchy) => GetScopedEntry(ActionCommands, string.Join(".", namesHierarchy).ToLowerInvariant());

        public virtual bool SetFunctionCommand(Node node, object metadata = null)
        {
            if (node == null) return false;
            var name = QualifyName(node.Token.Value);
            return SetRegisteredEntry(FunctionCommands, name, node.Token.Type, node.Location, metadata, "Internal", true);
        }
        public virtual Keywords GetFunctionCommand(string name) => GetScopedEntry(FunctionCommands, name.ToLowerInvariant());
        public virtual Keywords GetFunctionCommand(params string[] namesHierarchy) => GetScopedEntry(FunctionCommands, string.Join(".", namesHierarchy).ToLowerInvariant());

        public virtual bool SetDefinitionCommand(Node node, object metadata = null)
        {
            return SetDefinitionCommand(node.Token.Value, node.Token.Type, node.Location, metadata);
        }
        public virtual bool SetDefinitionCommand(string name, TokenType type, int location, object metadata = null)
        {
            name = QualifyName(name);
            return SetRegisteredEntry(DefinitionCommands, name, type, location, metadata, "Internal", true);
        }
        public virtual Keywords GetDefinitionCommand(string name) => GetScopedEntry(DefinitionCommands, name.ToLowerInvariant());
        public virtual Keywords GetDefinitionCommand(params string[] namesHierarchy) => GetScopedEntry(DefinitionCommands, string.Join(".", namesHierarchy).ToLowerInvariant());

        public virtual bool HasCommand(string name) => HasCommand(name.Split('.'));
        public virtual bool HasCommand(params string[] namesHierarchy)
        {
            return GetCommand(namesHierarchy) != null;
        }
        public virtual Keywords GetCommand(string name) => GetCommand(name.Split('.'));
        public virtual Keywords GetCommand(params string[] namesHierarchy)
        {
            return GetActionCommand(namesHierarchy) ??
                GetFunctionCommand(namesHierarchy) ??
                GetDefinitionCommand(namesHierarchy);
        }

        public virtual Keywords GetKeywordOrCommand(params string[] namesHierarchy)
        {
            var name = string.Join(".", namesHierarchy);
            return GetKeyword(name) ??
                GetActionCommand(name) ??
                GetFunctionCommand(name) ??
                GetDefinitionCommand(name);
        }

        public virtual string GetAllowanceFile(string path)
        {
            foreach (var item in AllowanceExtension)
            {
                var s = Resource.Normalize(path + item);
                if (Resource.Exists(s)) return s;
            }
            return path;
        }

        public virtual bool IsGlobalNeeder(Node node) => node != null && node.Has(n => n.Token.Is("return", "yield", "{", "do", "begin", "end"));
        public virtual bool IsAcceptors(Node node) => IsAcceptors(node?.Token);
        public virtual bool IsAcceptors(Token token) => token != null && (token.Is(TokenType.FunctionKeyword) || (GetKeyword(token.Value, TokenType.FunctionKeyword) ?? GetFunctionCommand(token.Value) ?? null) != null);


        public virtual Node TrimSeparators(Node node)
        {
            if (node.Is(NodeType.BlockStructure) && node.Token.Is("{")) return node;
            return node.Trim(n => (n.Ancestor(p => p.Is(NodeType.BlockStructure))?.Token.Is("{") != true && n.Token.Is(TokenType.DelimiterSymbol, TokenType.TerminatorSymbol, TokenType.Comment)) || n.Token.Is(TokenType.DelimiterSymbol, TokenType.Comment));
        }

        public virtual Node CreateNode(string value = "", params Node[] children) =>
            CreateNode(value, NodeType.Chunk, TokenType.Unknown, children);
        public virtual Node CreateNode(string value, TokenType tokenType, NodeType nodeType = NodeType.Chunk, params Node[] children) =>
            CreateNode(value, nodeType, tokenType, children);
        public virtual Node CreateNode(string value, NodeType nodeType, TokenType tokenType = TokenType.Unknown, params Node[] children)
        {
            return new Node(new Token(tokenType, value), nodeType, children);
        }
        public virtual Node CreateDotNode(params Node[] children)
        {
            return CreateNode(".", TokenType.ConcatenatorSymbol, NodeType.Depend, children);
        }
        public virtual Node CreateOpenPackNode(NodeType? type = null)
        {
            return CreateNode("(", TokenType.Start | TokenType.Scope, type?? NodeType.BlockStructure | NodeType.Line | NodeType.Prepend);
        }
        public virtual Node CreateClosePackNode(NodeType? type = null)
        {
            return CreateNode(")", TokenType.End | TokenType.Scope, type ?? NodeType.BlockStructure | NodeType.Append);
        }
        public virtual Node CreateOpenBlockNode(NodeType? type = null)
        {
            return CreateNode("{", TokenType.Start | TokenType.Scope, type ?? NodeType.BlockStructure | NodeType.Region | NodeType.Depend);
        }
        public virtual Node CreateCloseBlockNode(NodeType? type = null)
        {
            return CreateNode("}", TokenType.End | TokenType.Scope, type ?? NodeType.BlockStructure | NodeType.Append);
        }
        public virtual Node CreatePackNode(params Node[] children)
        {
            if (children.Length == 1 && children[0].Is(NodeType.BlockStructure) && children[0].Token.Is("(")) return children[0];
            return new Node(new Token(TokenType.Scope, "("), NodeType.BlockStructure, children);
        }
        public virtual Node CreateLineNode(Node node)
        {
            if (node == null) return CreateNode(";", TokenType.TerminatorSymbol, NodeType.Append);
            if (node.Seek(n=>n.Parent != null && !n.Is(TokenType.Comment)) == null) return node.Update(node.Type | NodeType.Line);
            if (node.LastProcedureLeaf.Token.Is(TokenType.DelimiterSymbol, TokenType.TerminatorSymbol))
                node.LastProcedureLeaf.Token.Update(TokenType.TerminatorSymbol, ";");
            else if (!node.Is(NodeType.BlockStructure))
                return node.Add(CreateNode(";", TokenType.TerminatorSymbol, NodeType.Append));
            return node.Update(node.Type | NodeType.Line);
        }
        public virtual Node CreateBlockNode(params KeyValuePair<Node, Node>[] collection)
        {
            List<Node> children = new List<Node>();
            foreach (var item in collection)
                children.Add(CreateNode("key:", item.Key.Is(TokenType.StringData)? item.Key : item.Key.Update(item.Key.Type, item.Key.Token.Update(TokenType.StringData, $"\"{item.Key.Value}\"")), CreateNode(",", TokenType.DelimiterSymbol, NodeType.Append | NodeType.Line), CreateNode("value:", item.Value)));
            return new Node(new Token(TokenType.Start | TokenType.Scope, "{"), NodeType.BlockStructure | NodeType.Region | NodeType.Line, children.ToArray());
        }
        public virtual Node CreatePairBlockNode(Node key, Node value)
        {
            return CreateBlockNode(new KeyValuePair<Node, Node>(key, value));
        }
        public virtual Node CreateBlockNode(params Node[] children)
        {
            if (children.Length == 1 && children[0].Is(NodeType.BlockStructure) && children[0].Token.Is("{")) return children[0];
            return new Node(new Token(TokenType.Start | TokenType.Scope, "{"), NodeType.BlockStructure | NodeType.Region | NodeType.Line, children);
        }
        public virtual Node CreateReturnedBlockNode(Node child)
        {
            if ((child.Is(NodeType.BlockStructure) && child.Token.Is("{")) || (child.Token.IsEmpty() && child.FirstProcedure.Is(NodeType.BlockStructure) && child.FirstProcedure.Is("{")))
                return child;
            return new Node(new Token(TokenType.Start | TokenType.Scope, "{"), 
                NodeType.BlockStructure | NodeType.Region | NodeType.Line,
                CreateNode("return", TokenType.Statement, NodeType.Prepend).Add(child));
        }
        public virtual Node CreatePackOrBlockNode(params Node[] children)
        {
            children = children.Where(c => !c.Is(NodeType.None)).ToArray();
            if (children.Length == 0) return CreatePackNode();
            if (children.Length > 1) return CreateBlockNode(children);
            if (children[0].Is(NodeType.BlockStructure)) return children[0];
            if (children[0].Is(NodeType.Structure) && !children[0].Is(NodeType.CallStructure) || IsGlobalNeeder(children[0])) return CreateBlockNode(children[0]);
            return TrimSeparators(CreatePackNode(children[0]));
        }
        public virtual Node CreateArgumentsPackNode(params Node[] children)
        {
            if (children.Length == 1 && children[0].Is(NodeType.BlockStructure) && children[0].Token.Is("(")) return children[0];
            List<Node> newchildren = children.ToList();
            children = new Node[0];
            Node comma = CreateNode(",", TokenType.DelimiterSymbol, NodeType.Append);
            for (int i = newchildren.Count - 1; i > 0; i--)
                newchildren.Insert(i, comma.Clone());
            return new Node(new Token(TokenType.Scope, "("), NodeType.BlockStructure, newchildren.ToArray());
        }
        public virtual Node CreateCallNode(Node node, Node pack = null)
        {
            return CreateNode("", TrimSeparators(node),  CreatePackNode(pack == null ? new Node[0] : new Node[] { pack }));
        }
        public virtual Node CreateCallNode(string name, Node pack = null)
        {
            return new Node(new Token(TokenType.FunctionKeyword, name), NodeType.CallStructure, CreatePackNode(pack == null ? new Node[0] : new Node[] { pack }));
        }
        public virtual Node CreateCallFunctionNode(string name, params Node[] args)
        {
            return new Node(new Token(TokenType.FunctionKeyword, name), NodeType.CallStructure, CreateArgumentsPackNode(args));
        }
        public virtual Node CreateDefineIdentifierNode(string name, Node value, string state = "var")
        {
            if (string.IsNullOrEmpty(state)) return new Node(
                new Token(TokenType.IdentifierKeyword, name), NodeType.DefineStructure | NodeType.Line | NodeType.Independ,
                value == null ? null : CreateNode("=", TokenType.Middle | TokenType.Symbol, NodeType.Depend, value)
             );
            else return new Node(
                new Token(TokenType.Statement, state), NodeType.DefineStructure | NodeType.Line | NodeType.Independ,
                CreateNode(name, TokenType.IdentifierKeyword, NodeType.Prepend | NodeType.Chunk,
                    value == null ? null : CreateNode("=", TokenType.Middle | TokenType.Symbol, NodeType.Depend, value)
                )
            );
        }
        public virtual Node CreateDefineFunctionNode(string name, Node body, params Node[] args)
        {
            return new Node(new Token(TokenType.FunctionKeyword, name), NodeType.DefineStructure,
                CreatePackNode(args),
                body
            );
        }
        public virtual Node CreateProceduresNode(string value = "", params Node[] children)
        {
            return new Node(new Token(TokenType.Unknown, value), NodeType.Prepend, children.ToArray());
        }
        public virtual Node CreateCallableNode(Node body, params Node[] args)
        {
            return CreatePackNode(
                CreateNode("function", TokenType.Start | TokenType.Statement, NodeType.DefineStructure | NodeType.Prepend),
                CreatePackNode(args),
                CreateReturnedBlockNode(body)
            );
        }
        public virtual Node CreateNamespaceNode(string ns, Node node)
        {
            var statements = new List<Node>();
            string path = UniversalName;
            foreach (var part in (ns ?? "").Split(new[] { '.' }, StringSplitOptions.RemoveEmptyEntries))
            {
                path += "." + part;
                string initialization = path + " = " + path + " || {};";
                statements.Add(new Node(new Token(TokenType.Unknown, initialization), NodeType.Line));
                string localPath = "this" + path.Substring(UniversalName.Length);
                string localInitialization = localPath + " = " + localPath + " || " + path + ";";
                statements.Add(new Node(new Token(TokenType.Unknown, localInitialization), NodeType.Line));
            }
            if (node != null) statements.Add(node);
            return new Node(null, NodeType.Chunk, 0, statements.ToArray());
        }
    }
}
;
        }

        private static bool IsIdentifierPart(char value)
        {
            return char.IsLetterOrDigit(value) || value == '_' || value == '

        public virtual bool SetActionCommand(Node node, object metadata = null)
        {
            if (node == null) return false;
            var name = QualifyName(node.Token.Value);
            return SetRegisteredEntry(ActionCommands, name, node.Token.Type, node.Location, metadata, "Internal", true);
        }
        public virtual Keywords GetActionCommand(string name) => GetScopedEntry(ActionCommands, name.ToLowerInvariant());
        public virtual Keywords GetActionCommand(params string[] namesHierarchy) => GetScopedEntry(ActionCommands, string.Join(".", namesHierarchy).ToLowerInvariant());

        public virtual bool SetFunctionCommand(Node node, object metadata = null)
        {
            if (node == null) return false;
            var name = QualifyName(node.Token.Value);
            return SetRegisteredEntry(FunctionCommands, name, node.Token.Type, node.Location, metadata, "Internal", true);
        }
        public virtual Keywords GetFunctionCommand(string name) => GetScopedEntry(FunctionCommands, name.ToLowerInvariant());
        public virtual Keywords GetFunctionCommand(params string[] namesHierarchy) => GetScopedEntry(FunctionCommands, string.Join(".", namesHierarchy).ToLowerInvariant());

        public virtual bool SetDefinitionCommand(Node node, object metadata = null)
        {
            return SetDefinitionCommand(node.Token.Value, node.Token.Type, node.Location, metadata);
        }
        public virtual bool SetDefinitionCommand(string name, TokenType type, int location, object metadata = null)
        {
            name = QualifyName(name);
            return SetRegisteredEntry(DefinitionCommands, name, type, location, metadata, "Internal", true);
        }
        public virtual Keywords GetDefinitionCommand(string name) => GetScopedEntry(DefinitionCommands, name.ToLowerInvariant());
        public virtual Keywords GetDefinitionCommand(params string[] namesHierarchy) => GetScopedEntry(DefinitionCommands, string.Join(".", namesHierarchy).ToLowerInvariant());

        public virtual bool HasCommand(string name) => HasCommand(name.Split('.'));
        public virtual bool HasCommand(params string[] namesHierarchy)
        {
            return GetCommand(namesHierarchy) != null;
        }
        public virtual Keywords GetCommand(string name) => GetCommand(name.Split('.'));
        public virtual Keywords GetCommand(params string[] namesHierarchy)
        {
            return GetActionCommand(namesHierarchy) ??
                GetFunctionCommand(namesHierarchy) ??
                GetDefinitionCommand(namesHierarchy);
        }

        public virtual Keywords GetKeywordOrCommand(params string[] namesHierarchy)
        {
            var name = string.Join(".", namesHierarchy);
            return GetKeyword(name) ??
                GetActionCommand(name) ??
                GetFunctionCommand(name) ??
                GetDefinitionCommand(name);
        }

        public virtual string GetAllowanceFile(string path)
        {
            foreach (var item in AllowanceExtension)
            {
                var s = Resource.Normalize(path + item);
                if (Resource.Exists(s)) return s;
            }
            return path;
        }

        public virtual bool IsGlobalNeeder(Node node) => node != null && node.Has(n => n.Token.Is("return", "yield", "{", "do", "begin", "end"));
        public virtual bool IsAcceptors(Node node) => IsAcceptors(node?.Token);
        public virtual bool IsAcceptors(Token token) => token != null && (token.Is(TokenType.FunctionKeyword) || (GetKeyword(token.Value, TokenType.FunctionKeyword) ?? GetFunctionCommand(token.Value) ?? null) != null);


        public virtual Node TrimSeparators(Node node)
        {
            if (node.Is(NodeType.BlockStructure) && node.Token.Is("{")) return node;
            return node.Trim(n => (n.Ancestor(p => p.Is(NodeType.BlockStructure))?.Token.Is("{") != true && n.Token.Is(TokenType.DelimiterSymbol, TokenType.TerminatorSymbol, TokenType.Comment)) || n.Token.Is(TokenType.DelimiterSymbol, TokenType.Comment));
        }

        public virtual Node CreateNode(string value = "", params Node[] children) =>
            CreateNode(value, NodeType.Chunk, TokenType.Unknown, children);
        public virtual Node CreateNode(string value, TokenType tokenType, NodeType nodeType = NodeType.Chunk, params Node[] children) =>
            CreateNode(value, nodeType, tokenType, children);
        public virtual Node CreateNode(string value, NodeType nodeType, TokenType tokenType = TokenType.Unknown, params Node[] children)
        {
            return new Node(new Token(tokenType, value), nodeType, children);
        }
        public virtual Node CreateDotNode(params Node[] children)
        {
            return CreateNode(".", TokenType.ConcatenatorSymbol, NodeType.Depend, children);
        }
        public virtual Node CreateOpenPackNode(NodeType? type = null)
        {
            return CreateNode("(", TokenType.Start | TokenType.Scope, type?? NodeType.BlockStructure | NodeType.Line | NodeType.Prepend);
        }
        public virtual Node CreateClosePackNode(NodeType? type = null)
        {
            return CreateNode(")", TokenType.End | TokenType.Scope, type ?? NodeType.BlockStructure | NodeType.Append);
        }
        public virtual Node CreateOpenBlockNode(NodeType? type = null)
        {
            return CreateNode("{", TokenType.Start | TokenType.Scope, type ?? NodeType.BlockStructure | NodeType.Region | NodeType.Depend);
        }
        public virtual Node CreateCloseBlockNode(NodeType? type = null)
        {
            return CreateNode("}", TokenType.End | TokenType.Scope, type ?? NodeType.BlockStructure | NodeType.Append);
        }
        public virtual Node CreatePackNode(params Node[] children)
        {
            if (children.Length == 1 && children[0].Is(NodeType.BlockStructure) && children[0].Token.Is("(")) return children[0];
            return new Node(new Token(TokenType.Scope, "("), NodeType.BlockStructure, children);
        }
        public virtual Node CreateLineNode(Node node)
        {
            if (node == null) return CreateNode(";", TokenType.TerminatorSymbol, NodeType.Append);
            if (node.Seek(n=>n.Parent != null && !n.Is(TokenType.Comment)) == null) return node.Update(node.Type | NodeType.Line);
            if (node.LastProcedureLeaf.Token.Is(TokenType.DelimiterSymbol, TokenType.TerminatorSymbol))
                node.LastProcedureLeaf.Token.Update(TokenType.TerminatorSymbol, ";");
            else if (!node.Is(NodeType.BlockStructure))
                return node.Add(CreateNode(";", TokenType.TerminatorSymbol, NodeType.Append));
            return node.Update(node.Type | NodeType.Line);
        }
        public virtual Node CreateBlockNode(params KeyValuePair<Node, Node>[] collection)
        {
            List<Node> children = new List<Node>();
            foreach (var item in collection)
                children.Add(CreateNode("key:", item.Key.Is(TokenType.StringData)? item.Key : item.Key.Update(item.Key.Type, item.Key.Token.Update(TokenType.StringData, $"\"{item.Key.Value}\"")), CreateNode(",", TokenType.DelimiterSymbol, NodeType.Append | NodeType.Line), CreateNode("value:", item.Value)));
            return new Node(new Token(TokenType.Start | TokenType.Scope, "{"), NodeType.BlockStructure | NodeType.Region | NodeType.Line, children.ToArray());
        }
        public virtual Node CreatePairBlockNode(Node key, Node value)
        {
            return CreateBlockNode(new KeyValuePair<Node, Node>(key, value));
        }
        public virtual Node CreateBlockNode(params Node[] children)
        {
            if (children.Length == 1 && children[0].Is(NodeType.BlockStructure) && children[0].Token.Is("{")) return children[0];
            return new Node(new Token(TokenType.Start | TokenType.Scope, "{"), NodeType.BlockStructure | NodeType.Region | NodeType.Line, children);
        }
        public virtual Node CreateReturnedBlockNode(Node child)
        {
            if ((child.Is(NodeType.BlockStructure) && child.Token.Is("{")) || (child.Token.IsEmpty() && child.FirstProcedure.Is(NodeType.BlockStructure) && child.FirstProcedure.Is("{")))
                return child;
            return new Node(new Token(TokenType.Start | TokenType.Scope, "{"), 
                NodeType.BlockStructure | NodeType.Region | NodeType.Line,
                CreateNode("return", TokenType.Statement, NodeType.Prepend).Add(child));
        }
        public virtual Node CreatePackOrBlockNode(params Node[] children)
        {
            children = children.Where(c => !c.Is(NodeType.None)).ToArray();
            if (children.Length == 0) return CreatePackNode();
            if (children.Length > 1) return CreateBlockNode(children);
            if (children[0].Is(NodeType.BlockStructure)) return children[0];
            if (children[0].Is(NodeType.Structure) && !children[0].Is(NodeType.CallStructure) || IsGlobalNeeder(children[0])) return CreateBlockNode(children[0]);
            return TrimSeparators(CreatePackNode(children[0]));
        }
        public virtual Node CreateArgumentsPackNode(params Node[] children)
        {
            if (children.Length == 1 && children[0].Is(NodeType.BlockStructure) && children[0].Token.Is("(")) return children[0];
            List<Node> newchildren = children.ToList();
            children = new Node[0];
            Node comma = CreateNode(",", TokenType.DelimiterSymbol, NodeType.Append);
            for (int i = newchildren.Count - 1; i > 0; i--)
                newchildren.Insert(i, comma.Clone());
            return new Node(new Token(TokenType.Scope, "("), NodeType.BlockStructure, newchildren.ToArray());
        }
        public virtual Node CreateCallNode(Node node, Node pack = null)
        {
            return CreateNode("", TrimSeparators(node),  CreatePackNode(pack == null ? new Node[0] : new Node[] { pack }));
        }
        public virtual Node CreateCallNode(string name, Node pack = null)
        {
            return new Node(new Token(TokenType.FunctionKeyword, name), NodeType.CallStructure, CreatePackNode(pack == null ? new Node[0] : new Node[] { pack }));
        }
        public virtual Node CreateCallFunctionNode(string name, params Node[] args)
        {
            return new Node(new Token(TokenType.FunctionKeyword, name), NodeType.CallStructure, CreateArgumentsPackNode(args));
        }
        public virtual Node CreateDefineIdentifierNode(string name, Node value, string state = "var")
        {
            if (string.IsNullOrEmpty(state)) return new Node(
                new Token(TokenType.IdentifierKeyword, name), NodeType.DefineStructure | NodeType.Line | NodeType.Independ,
                value == null ? null : CreateNode("=", TokenType.Middle | TokenType.Symbol, NodeType.Depend, value)
             );
            else return new Node(
                new Token(TokenType.Statement, state), NodeType.DefineStructure | NodeType.Line | NodeType.Independ,
                CreateNode(name, TokenType.IdentifierKeyword, NodeType.Prepend | NodeType.Chunk,
                    value == null ? null : CreateNode("=", TokenType.Middle | TokenType.Symbol, NodeType.Depend, value)
                )
            );
        }
        public virtual Node CreateDefineFunctionNode(string name, Node body, params Node[] args)
        {
            return new Node(new Token(TokenType.FunctionKeyword, name), NodeType.DefineStructure,
                CreatePackNode(args),
                body
            );
        }
        public virtual Node CreateProceduresNode(string value = "", params Node[] children)
        {
            return new Node(new Token(TokenType.Unknown, value), NodeType.Prepend, children.ToArray());
        }
        public virtual Node CreateCallableNode(Node body, params Node[] args)
        {
            return CreatePackNode(
                CreateNode("function", TokenType.Start | TokenType.Statement, NodeType.DefineStructure | NodeType.Prepend),
                CreatePackNode(args),
                CreateReturnedBlockNode(body)
            );
        }
        public virtual Node CreateNamespaceNode(string ns, Node node)
        {
            var statements = new List<Node>();
            string path = UniversalName;
            foreach (var part in (ns ?? "").Split(new[] { '.' }, StringSplitOptions.RemoveEmptyEntries))
            {
                path += "." + part;
                string initialization = path + " = " + path + " || {};";
                statements.Add(new Node(new Token(TokenType.Unknown, initialization), NodeType.Line));
                string localPath = "this" + path.Substring(UniversalName.Length);
                string localInitialization = localPath + " = " + localPath + " || " + path + ";";
                statements.Add(new Node(new Token(TokenType.Unknown, localInitialization), NodeType.Line));
            }
            if (node != null) statements.Add(node);
            return new Node(null, NodeType.Chunk, 0, statements.ToArray());
        }
    }
}
;
        }

        private static bool IsRegexStart(string previousToken)
        {
            if (string.IsNullOrEmpty(previousToken)) return true;
            switch (previousToken)
            {
                case "(":
                case "[":
                case "{":
                case "=":
                case ":":
                case ",":
                case ";":
                case "!":
                case "?":
                case "=>":
                case "return":
                case "case":
                case "&&":
                case "||":
                case "??":
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// Adds an implicit return to the final top-level expression. Return
        /// statements in nested functions do not suppress the outer return.
        /// </summary>
        private static string AddAutomaticReturn(string code)
        {
            if (string.IsNullOrWhiteSpace(code)) return code;

            var functionBlocks = new Stack<bool>();
            int functionDepth = 0;
            int parentheses = 0, brackets = 0, braces = 0;
            int segmentStart = -1, lastStatementStart = -1;
            string segmentFirstToken = null, lastStatementFirstToken = null;
            string previousToken = null;
            bool functionPending = false, arrowPending = false, controlPending = false;
            bool explicitReturn = false;

            for (int i = 0; i < code.Length;)
            {
                char current = code[i];
                if (char.IsWhiteSpace(current))
                {
                    i++;
                    continue;
                }

                if (current == '/' && i + 1 < code.Length && code[i + 1] == '/')
                {
                    i += 2;
                    while (i < code.Length && code[i] != '\r' && code[i] != '\n') i++;
                    continue;
                }
                if (current == '/' && i + 1 < code.Length && code[i + 1] == '*')
                {
                    i += 2;
                    while (i + 1 < code.Length && !(code[i] == '*' && code[i + 1] == '/')) i++;
                    i = Math.Min(code.Length, i + 2);
                    continue;
                }

                if (current == '/' && IsRegexStart(previousToken))
                {
                    int start = i++;
                    bool inCharacterClass = false;
                    while (i < code.Length)
                    {
                        if (code[i] == '\\') { i = Math.Min(code.Length, i + 2); continue; }
                        if (code[i] == '[') inCharacterClass = true;
                        else if (code[i] == ']') inCharacterClass = false;
                        else if (code[i] == '/' && !inCharacterClass) { i++; break; }
                        i++;
                    }
                    while (i < code.Length && IsIdentifierPart(code[i])) i++;
                    if (parentheses == 0 && brackets == 0 && braces == 0 && segmentStart < 0)
                    {
                        segmentStart = start;
                        segmentFirstToken = "<literal>";
                    }
                    previousToken = "<literal>";
                    arrowPending = false;
                    continue;
                }

                if (current == '"' || current == '\'' || current == (char)96)
                {
                    int start = i++;
                    while (i < code.Length)
                    {
                        if (code[i] == '\\') { i = Math.Min(code.Length, i + 2); continue; }
                        if (code[i++] == current) break;
                    }
                    if (parentheses == 0 && brackets == 0 && braces == 0 && segmentStart < 0)
                    {
                        segmentStart = start;
                        segmentFirstToken = "<literal>";
                    }
                    previousToken = "<literal>";
                    arrowPending = false;
                    continue;
                }

                int tokenStart = i;
                string token;
                if (IsIdentifierStart(current))
                {
                    i++;
                    while (i < code.Length && IsIdentifierPart(code[i])) i++;
                    token = code.Substring(tokenStart, i - tokenStart);
                }
                else if (current == '=' && i + 1 < code.Length && code[i + 1] == '>')
                {
                    i += 2;
                    token = "=>";
                }
                else
                {
                    i++;
                    token = current.ToString();
                }

                if (arrowPending && token != "{") arrowPending = false;

                if (token == "return" && functionDepth == 0) explicitReturn = true;
                if (token == "function") functionPending = true;
                if (token == "=>") arrowPending = true;
                if (token == "if" || token == "for" || token == "while" ||
                    token == "switch" || token == "catch" || token == "with")
                    controlPending = true;

                if (parentheses == 0 && brackets == 0 && braces == 0)
                {
                    if (token == ";")
                    {
                        if (segmentStart >= 0)
                        {
                            lastStatementStart = segmentStart;
                            lastStatementFirstToken = segmentFirstToken;
                            segmentStart = -1;
                            segmentFirstToken = null;
                        }
                    }
                    else if (segmentStart < 0 && token != "}")
                    {
                        segmentStart = tokenStart;
                        segmentFirstToken = token;
                    }
                }

                switch (token)
                {
                    case "(":
                        parentheses++;
                        break;
                    case ")":
                        if (parentheses > 0) parentheses--;
                        break;
                    case "[":
                        brackets++;
                        break;
                    case "]":
                        if (brackets > 0) brackets--;
                        break;
                    case "{":
                        bool isFunctionBlock =
                            ((functionPending || arrowPending) && parentheses == 0 && brackets == 0) ||
                            (previousToken == ")" && !controlPending && parentheses == 0 && brackets == 0);
                        functionBlocks.Push(isFunctionBlock);
                        if (isFunctionBlock) functionDepth++;
                        braces++;
                        if (isFunctionBlock) functionPending = false;
                        arrowPending = false;
                        controlPending = false;
                        break;
                    case "}":
                        if (braces > 0) braces--;
                        if (functionBlocks.Count > 0 && functionBlocks.Pop()) functionDepth--;
                        break;
                }

                if (token == "}" && braces == 0 && segmentStart >= 0)
                {
                    int next = i;
                    bool lineBreak = false;
                    while (next < code.Length && char.IsWhiteSpace(code[next]))
                    {
                        if (code[next] == '\r' || code[next] == '\n') lineBreak = true;
                        next++;
                    }
                    if (lineBreak && (next >= code.Length ||
                        !(code.Substring(next).StartsWith("else", StringComparison.Ordinal) ||
                          code.Substring(next).StartsWith("catch", StringComparison.Ordinal) ||
                          code.Substring(next).StartsWith("finally", StringComparison.Ordinal) ||
                          code.Substring(next).StartsWith("while", StringComparison.Ordinal))))
                    {
                        lastStatementStart = segmentStart;
                        lastStatementFirstToken = segmentFirstToken;
                        segmentStart = -1;
                        segmentFirstToken = null;
                    }
                }

                previousToken = token;
            }

            if (explicitReturn) return code;

            int insertion = segmentStart >= 0 ? segmentStart : lastStatementStart;
            string firstToken = segmentStart >= 0 ? segmentFirstToken : lastStatementFirstToken;
            if (insertion < 0 || string.IsNullOrEmpty(firstToken)) return code;

            switch (firstToken)
            {
                case "var":
                case "let":
                case "const":
                case "function":
                case "class":
                case "if":
                case "else":
                case "for":
                case "while":
                case "do":
                case "switch":
                case "try":
                case "catch":
                case "finally":
                case "return":
                case "throw":
                case "break":
                case "continue":
                case "debugger":
                case "import":
                case "export":
                    return code;
            }

            return code.Insert(insertion, "return ");
        }

        public override Output Compile(string content, string source)
        {
            string s = source?.ToLowerInvariant();
            if (!string.IsNullOrEmpty(s) && !AcceptanceExtension.Any(a=>s.EndsWith(a)))
                return new Output(content, source);

            Output op = base.Compile(content, source);
            if (op != null)
            {
                string compiled = AddAutomaticReturn(op.Content);
                op.Content = "(async function(" + GlobalName + ") {" + Environment.NewLine +
                    compiled + Environment.NewLine + "}).bind({})(" + UniversalName + ");";
            }
            return op;
        }

        public virtual bool SetActionCommand(Node node, object metadata = null)
        {
            if (node == null) return false;
            var name = QualifyName(node.Token.Value);
            return SetRegisteredEntry(ActionCommands, name, node.Token.Type, node.Location, metadata, "Internal", true);
        }
        public virtual Keywords GetActionCommand(string name) => GetScopedEntry(ActionCommands, name.ToLowerInvariant());
        public virtual Keywords GetActionCommand(params string[] namesHierarchy) => GetScopedEntry(ActionCommands, string.Join(".", namesHierarchy).ToLowerInvariant());

        public virtual bool SetFunctionCommand(Node node, object metadata = null)
        {
            if (node == null) return false;
            var name = QualifyName(node.Token.Value);
            return SetRegisteredEntry(FunctionCommands, name, node.Token.Type, node.Location, metadata, "Internal", true);
        }
        public virtual Keywords GetFunctionCommand(string name) => GetScopedEntry(FunctionCommands, name.ToLowerInvariant());
        public virtual Keywords GetFunctionCommand(params string[] namesHierarchy) => GetScopedEntry(FunctionCommands, string.Join(".", namesHierarchy).ToLowerInvariant());

        public virtual bool SetDefinitionCommand(Node node, object metadata = null)
        {
            return SetDefinitionCommand(node.Token.Value, node.Token.Type, node.Location, metadata);
        }
        public virtual bool SetDefinitionCommand(string name, TokenType type, int location, object metadata = null)
        {
            name = QualifyName(name);
            return SetRegisteredEntry(DefinitionCommands, name, type, location, metadata, "Internal", true);
        }
        public virtual Keywords GetDefinitionCommand(string name) => GetScopedEntry(DefinitionCommands, name.ToLowerInvariant());
        public virtual Keywords GetDefinitionCommand(params string[] namesHierarchy) => GetScopedEntry(DefinitionCommands, string.Join(".", namesHierarchy).ToLowerInvariant());

        public virtual bool HasCommand(string name) => HasCommand(name.Split('.'));
        public virtual bool HasCommand(params string[] namesHierarchy)
        {
            return GetCommand(namesHierarchy) != null;
        }
        public virtual Keywords GetCommand(string name) => GetCommand(name.Split('.'));
        public virtual Keywords GetCommand(params string[] namesHierarchy)
        {
            return GetActionCommand(namesHierarchy) ??
                GetFunctionCommand(namesHierarchy) ??
                GetDefinitionCommand(namesHierarchy);
        }

        public virtual Keywords GetKeywordOrCommand(params string[] namesHierarchy)
        {
            var name = string.Join(".", namesHierarchy);
            return GetKeyword(name) ??
                GetActionCommand(name) ??
                GetFunctionCommand(name) ??
                GetDefinitionCommand(name);
        }

        public virtual string GetAllowanceFile(string path)
        {
            foreach (var item in AllowanceExtension)
            {
                var s = Resource.Normalize(path + item);
                if (Resource.Exists(s)) return s;
            }
            return path;
        }

        public virtual bool IsGlobalNeeder(Node node) => node != null && node.Has(n => n.Token.Is("return", "yield", "{", "do", "begin", "end"));
        public virtual bool IsAcceptors(Node node) => IsAcceptors(node?.Token);
        public virtual bool IsAcceptors(Token token) => token != null && (token.Is(TokenType.FunctionKeyword) || (GetKeyword(token.Value, TokenType.FunctionKeyword) ?? GetFunctionCommand(token.Value) ?? null) != null);


        public virtual Node TrimSeparators(Node node)
        {
            if (node.Is(NodeType.BlockStructure) && node.Token.Is("{")) return node;
            return node.Trim(n => (n.Ancestor(p => p.Is(NodeType.BlockStructure))?.Token.Is("{") != true && n.Token.Is(TokenType.DelimiterSymbol, TokenType.TerminatorSymbol, TokenType.Comment)) || n.Token.Is(TokenType.DelimiterSymbol, TokenType.Comment));
        }

        public virtual Node CreateNode(string value = "", params Node[] children) =>
            CreateNode(value, NodeType.Chunk, TokenType.Unknown, children);
        public virtual Node CreateNode(string value, TokenType tokenType, NodeType nodeType = NodeType.Chunk, params Node[] children) =>
            CreateNode(value, nodeType, tokenType, children);
        public virtual Node CreateNode(string value, NodeType nodeType, TokenType tokenType = TokenType.Unknown, params Node[] children)
        {
            return new Node(new Token(tokenType, value), nodeType, children);
        }
        public virtual Node CreateDotNode(params Node[] children)
        {
            return CreateNode(".", TokenType.ConcatenatorSymbol, NodeType.Depend, children);
        }
        public virtual Node CreateOpenPackNode(NodeType? type = null)
        {
            return CreateNode("(", TokenType.Start | TokenType.Scope, type?? NodeType.BlockStructure | NodeType.Line | NodeType.Prepend);
        }
        public virtual Node CreateClosePackNode(NodeType? type = null)
        {
            return CreateNode(")", TokenType.End | TokenType.Scope, type ?? NodeType.BlockStructure | NodeType.Append);
        }
        public virtual Node CreateOpenBlockNode(NodeType? type = null)
        {
            return CreateNode("{", TokenType.Start | TokenType.Scope, type ?? NodeType.BlockStructure | NodeType.Region | NodeType.Depend);
        }
        public virtual Node CreateCloseBlockNode(NodeType? type = null)
        {
            return CreateNode("}", TokenType.End | TokenType.Scope, type ?? NodeType.BlockStructure | NodeType.Append);
        }
        public virtual Node CreatePackNode(params Node[] children)
        {
            if (children.Length == 1 && children[0].Is(NodeType.BlockStructure) && children[0].Token.Is("(")) return children[0];
            return new Node(new Token(TokenType.Scope, "("), NodeType.BlockStructure, children);
        }
        public virtual Node CreateLineNode(Node node)
        {
            if (node == null) return CreateNode(";", TokenType.TerminatorSymbol, NodeType.Append);
            if (node.Seek(n=>n.Parent != null && !n.Is(TokenType.Comment)) == null) return node.Update(node.Type | NodeType.Line);
            if (node.LastProcedureLeaf.Token.Is(TokenType.DelimiterSymbol, TokenType.TerminatorSymbol))
                node.LastProcedureLeaf.Token.Update(TokenType.TerminatorSymbol, ";");
            else if (!node.Is(NodeType.BlockStructure))
                return node.Add(CreateNode(";", TokenType.TerminatorSymbol, NodeType.Append));
            return node.Update(node.Type | NodeType.Line);
        }
        public virtual Node CreateBlockNode(params KeyValuePair<Node, Node>[] collection)
        {
            List<Node> children = new List<Node>();
            foreach (var item in collection)
                children.Add(CreateNode("key:", item.Key.Is(TokenType.StringData)? item.Key : item.Key.Update(item.Key.Type, item.Key.Token.Update(TokenType.StringData, $"\"{item.Key.Value}\"")), CreateNode(",", TokenType.DelimiterSymbol, NodeType.Append | NodeType.Line), CreateNode("value:", item.Value)));
            return new Node(new Token(TokenType.Start | TokenType.Scope, "{"), NodeType.BlockStructure | NodeType.Region | NodeType.Line, children.ToArray());
        }
        public virtual Node CreatePairBlockNode(Node key, Node value)
        {
            return CreateBlockNode(new KeyValuePair<Node, Node>(key, value));
        }
        public virtual Node CreateBlockNode(params Node[] children)
        {
            if (children.Length == 1 && children[0].Is(NodeType.BlockStructure) && children[0].Token.Is("{")) return children[0];
            return new Node(new Token(TokenType.Start | TokenType.Scope, "{"), NodeType.BlockStructure | NodeType.Region | NodeType.Line, children);
        }
        public virtual Node CreateReturnedBlockNode(Node child)
        {
            if ((child.Is(NodeType.BlockStructure) && child.Token.Is("{")) || (child.Token.IsEmpty() && child.FirstProcedure.Is(NodeType.BlockStructure) && child.FirstProcedure.Is("{")))
                return child;
            return new Node(new Token(TokenType.Start | TokenType.Scope, "{"), 
                NodeType.BlockStructure | NodeType.Region | NodeType.Line,
                CreateNode("return", TokenType.Statement, NodeType.Prepend).Add(child));
        }
        public virtual Node CreatePackOrBlockNode(params Node[] children)
        {
            children = children.Where(c => !c.Is(NodeType.None)).ToArray();
            if (children.Length == 0) return CreatePackNode();
            if (children.Length > 1) return CreateBlockNode(children);
            if (children[0].Is(NodeType.BlockStructure)) return children[0];
            if (children[0].Is(NodeType.Structure) && !children[0].Is(NodeType.CallStructure) || IsGlobalNeeder(children[0])) return CreateBlockNode(children[0]);
            return TrimSeparators(CreatePackNode(children[0]));
        }
        public virtual Node CreateArgumentsPackNode(params Node[] children)
        {
            if (children.Length == 1 && children[0].Is(NodeType.BlockStructure) && children[0].Token.Is("(")) return children[0];
            List<Node> newchildren = children.ToList();
            children = new Node[0];
            Node comma = CreateNode(",", TokenType.DelimiterSymbol, NodeType.Append);
            for (int i = newchildren.Count - 1; i > 0; i--)
                newchildren.Insert(i, comma.Clone());
            return new Node(new Token(TokenType.Scope, "("), NodeType.BlockStructure, newchildren.ToArray());
        }
        public virtual Node CreateCallNode(Node node, Node pack = null)
        {
            return CreateNode("", TrimSeparators(node),  CreatePackNode(pack == null ? new Node[0] : new Node[] { pack }));
        }
        public virtual Node CreateCallNode(string name, Node pack = null)
        {
            return new Node(new Token(TokenType.FunctionKeyword, name), NodeType.CallStructure, CreatePackNode(pack == null ? new Node[0] : new Node[] { pack }));
        }
        public virtual Node CreateCallFunctionNode(string name, params Node[] args)
        {
            return new Node(new Token(TokenType.FunctionKeyword, name), NodeType.CallStructure, CreateArgumentsPackNode(args));
        }
        public virtual Node CreateDefineIdentifierNode(string name, Node value, string state = "var")
        {
            if (string.IsNullOrEmpty(state)) return new Node(
                new Token(TokenType.IdentifierKeyword, name), NodeType.DefineStructure | NodeType.Line | NodeType.Independ,
                value == null ? null : CreateNode("=", TokenType.Middle | TokenType.Symbol, NodeType.Depend, value)
             );
            else return new Node(
                new Token(TokenType.Statement, state), NodeType.DefineStructure | NodeType.Line | NodeType.Independ,
                CreateNode(name, TokenType.IdentifierKeyword, NodeType.Prepend | NodeType.Chunk,
                    value == null ? null : CreateNode("=", TokenType.Middle | TokenType.Symbol, NodeType.Depend, value)
                )
            );
        }
        public virtual Node CreateDefineFunctionNode(string name, Node body, params Node[] args)
        {
            return new Node(new Token(TokenType.FunctionKeyword, name), NodeType.DefineStructure,
                CreatePackNode(args),
                body
            );
        }
        public virtual Node CreateProceduresNode(string value = "", params Node[] children)
        {
            return new Node(new Token(TokenType.Unknown, value), NodeType.Prepend, children.ToArray());
        }
        public virtual Node CreateCallableNode(Node body, params Node[] args)
        {
            return CreatePackNode(
                CreateNode("function", TokenType.Start | TokenType.Statement, NodeType.DefineStructure | NodeType.Prepend),
                CreatePackNode(args),
                CreateReturnedBlockNode(body)
            );
        }
        public virtual Node CreateNamespaceNode(string ns, Node node)
        {
            var statements = new List<Node>();
            string path = UniversalName;
            foreach (var part in (ns ?? "").Split(new[] { '.' }, StringSplitOptions.RemoveEmptyEntries))
            {
                path += "." + part;
                string initialization = path + " = " + path + " || {};";
                statements.Add(new Node(new Token(TokenType.Unknown, initialization), NodeType.Line));
                string localPath = "this" + path.Substring(UniversalName.Length);
                string localInitialization = localPath + " = " + localPath + " || " + path + ";";
                statements.Add(new Node(new Token(TokenType.Unknown, localInitialization), NodeType.Line));
            }
            if (node != null) statements.Add(node);
            return new Node(null, NodeType.Chunk, 0, statements.ToArray());
        }
    }
}
