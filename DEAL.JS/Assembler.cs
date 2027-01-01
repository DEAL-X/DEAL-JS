using System;
using System.Collections.Generic;
using System.Linq;
using MiMFa.Engine.JavaScript;
using MiMFa.Engine.Model;
using MiMFa.Engine.Walker;

namespace MiMFa.Engine.DEAL.JS
{
    public class Assembler : MiMFa.Engine.JavaScript.Assembler
    {
        public new Engine Engine { get; set; }

        public int LastIndex { get; set; } = -1;
        private bool IsSelectProjection { get; set; }
        private bool IsMutationArguments { get; set; }
        private int ByArgumentSwitch { get; set; }
        private AccessType? CurrentAccessibility { get; set; }
        private bool IsNamespaceBodyNext { get; set; }
        private bool IsAccessorNameNext { get; set; }
        private readonly HashSet<Node> PreAccessibleDefinitions = new HashSet<Node>();
        private readonly Stack<int> ClassBodyLocalities = new Stack<int>();

        private string AccessibleName(string name, bool isCommand)
        {
            var access = CurrentAccessibility ?? (isCommand ? AccessType.Internal : AccessType.Private);
            name = Engine.QualifyName(name);
            switch (access)
            {
                case AccessType.Public: return Engine.UniversalName + "." + name;
                case AccessType.Internal: return Engine.GlobalName + "." + name;
                case AccessType.Protected: return name;
                case AccessType.Private: return "this." + name;
                default: return (isCommand ? Engine.GlobalName + "." : Engine.LocalName + ".") + name;
            }
        }


        public int BreakSectionSwitch { get; set; } = 0;
        public int BreakSequenceSwitch { get; set; } = 0;
        public string MainArgumentName { get; set; } = "arguments.first";
        public string AlternativeArgumentName { get; set; } = "arguments.last";
        public string[] PointerSigns => new string[] { "=>", "->", ":", "be", "of", "in" };
        public string[] EqualSigns => new string[] { "=", "=>", "->", "be", "of", "in" };
        public string[] AssignSigns => new string[] { "=", "=>", "->", ":", "be", "of", "in" };
        public string[] BreakSigns => new string[] { "=", "=>", "->", ":", "be", "of", "in", "as", "is", "==", "===" };

        public override bool Initialize(MiMFa.Engine.Engine engine)
        {
            if (engine != null) base.Initialize(Engine = engine as Engine);
            return true;
        }

        public override IEnumerable<Node> Assemble(NodeWalker walker, MiMFa.Engine.Engine compiler = null)
        {
            BreakSectionSwitch = BreakSequenceSwitch = 0;
            PreAccessibleDefinitions.Clear();
            if (!Initialize(compiler)) return new Node[0];
            var previousNamespace = Engine.Namespace;
            try
            {
                Assembled = new NodeWalker();
                while (!walker.IsEnded)
                    Assembled.Add(SectionAssembleNode(walker));
                return Assembled.Content;
            }
            finally
            {
                // A file-scoped namespace applies only to this compilation unit.
                Engine.ExitNamespace(previousNamespace);
            }
        }

        protected virtual Node TrimmedSectionAssembleNode(NodeWalker walker)
        {
            return Engine.TrimSeparators(SectionAssembleNode(TrimSeparators(walker)));
        }
        protected virtual Node NormalSectionAssembleNode(NodeWalker walker)
        {
            return base.SectionAssembleNode(TrimSeparators(walker));
        }
        protected override IEnumerable<Node> SectionAssembleNodes(NodeWalker walker)
        {
            var en = SequenceAssembleNodes(walker).GetEnumerator();
            do
            {
                if (BreakSectionSwitch > 0)
                {
                    BreakSectionSwitch--;
                    break;
                }
                if (en.MoveNext()) yield return en.Current;
                else if (walker.Front != null)
                {
                    var next = walker.Peek();
                    if (next != null && !Engine.IsFlag(next))
                        if (next.Is(NodeType.Append) && !Engine.IsSeparators(next))
                            foreach (var node in SectionAssembleNodes(walker))
                                yield return node;
                        else if (en.Current?.Is(TokenType.TerminatorSymbol) != true)
                        {
                            next = walker.ProcedureFront;
                            if (next != null && !Engine.IsFlag(next))
                                if (
                                    (en.Current?.Is(NodeType.Prepend) == true && en.Current.Count <= 0) ||
                                    Engine.IsComplementors(next)
                                )
                                    foreach (var node in SectionAssembleNodes(walker))
                                        yield return node;
                                else if (next.Is(TokenType.Symbol))
                                    foreach (var node in SectionAssembleNodes(walker))
                                        yield return node;
                        }
                    yield break;
                }
                else break;
            }
            while (true);
        }

        protected virtual Node TrimmedSequenceAssembleNode(NodeWalker walker)
        {
            return Engine.TrimSeparators(SequenceAssembleNode(walker));
        }
        protected virtual Node NormalSequenceAssembleNode(NodeWalker walker)
        {
            return base.SequenceAssembleNode(TrimSeparators(walker));
        }
        protected override IEnumerable<Node> SequenceAssembleNodes(NodeWalker walker)
        {
            var en = CompactAssembleNodes(walker).GetEnumerator();
            do
            {
                if (BreakSequenceSwitch > 0)
                {
                    BreakSequenceSwitch--;
                    yield break;
                }
                if (BreakSectionSwitch > 0)
                    if (LastIndex != walker.Index) yield break;
                if (en.MoveNext()) yield return en.Current;
                else if (walker.Front != null)
                {
                    var next = walker.Peek();
                    if (next != null && !Engine.IsFlag(next))
                        if (next.Is(NodeType.Append) && !Engine.IsSeparators(next))
                            foreach (var node in SequenceAssembleNodes(walker))
                                yield return node;
                        else if (en.Current?.Is(TokenType.End, TokenType.TerminatorSymbol) != true)
                        {
                            next = walker.ProcedureFront;
                            var next2 = walker.ProcedureAfter;
                            if (next != null && !Engine.IsFlag(next) && !Engine.IsFinalizers(next) && !Engine.IsOrganizers(next))
                                if (
                                    (en.Current?.Is(NodeType.Prepend) == true && en.Current.Count <= 0) ||
                                    Engine.IsComplementors(next) ||
                                    Engine.IsMediators(next) ||
                                    en.Current?.Is(TokenType.DelimiterSymbol) == true
                                )
                                    foreach (var node in SequenceAssembleNodes(walker))
                                        yield return node;
                                else if (
                                    Engine.IsDelimiters(next) &&
                                    !Engine.IsComplementors(next2) &&
                                    !Engine.IsFinalizers(next2) &&
                                    !Engine.IsOrganizers(next2))
                                    foreach (var node in SequenceAssembleNodes(walker))
                                        yield return node;
                        }
                    yield break;
                }
                else yield break;
            }
            while (true);
        }

        protected virtual Node TrimmedCompactAssembleNode(NodeWalker walker)
        {
            return Engine.TrimSeparators(CompactAssembleNode(walker));
        }
        protected virtual Node NormalCompactAssembleNode(NodeWalker walker)
        {
            return base.CompactAssembleNode(TrimSeparators(walker));
        }
        protected override IEnumerable<Node> CompactAssembleNodes(NodeWalker walker)
        {
            if (BreakSequenceSwitch > 0)
                if (LastIndex != walker.Index) yield break;
            if (BreakSectionSwitch > 0)
                if (LastIndex != walker.Index) yield break;
            var latest = AssembleNode(walker);
            LastIndex = walker.Index;
            if (!IsSelectProjection && walker.ProcedureFront?.Is("as") == true)
                yield return Engine.CreatePairBlockNode(AssembleNode(walker.MoveProcedure()), latest);
            else yield return latest;
            if (IsSelectProjection && walker.ProcedureFront?.Is("as") == true)
                yield break;
            if (BreakSequenceSwitch > 0)
                yield break;
            if (BreakSectionSwitch > 0)
                yield break;

            var next = walker.Peek();
            if (next != null && !Engine.IsFlag(next))
            {
                if (next.Is(NodeType.Append) && !Engine.IsSeparators(next))
                    foreach (var node in CompactAssembleNodes(walker))
                        yield return node;
                else if (latest?.Is(TokenType.DelimiterSymbol, TokenType.End, TokenType.TerminatorSymbol) != true)
                {
                    next = walker.ProcedureFront;
                    if (next != null && !Engine.IsFlag(next) && !Engine.IsSeparators(next) && !Engine.IsFinalizers(next) && !Engine.IsOrganizers(next))
                        if (
                            (latest.Is(NodeType.Prepend) && latest.Count <= 0) ||
                            Engine.IsComplementors(next) ||
                            Engine.IsMediators(next) ||
                            Engine.IsConnectors(next)
                        )
                            foreach (var node in CompactAssembleNodes(walker))
                                yield return node;
                        else if (
                            next != null &&
                            !Engine.IsFlag(next) &&
                            next.Is(
                                TokenType.ConcatenatorSymbol,
                                TokenType.Suffix,
                                TokenType.Middle,
                                TokenType.End,
                                TokenType.Start | TokenType.Scope
                            ) &&
                            (
                                !Engine.IsSeparators(latest.LastProcedureLeaf) ||
                                (latest.LastLeaf.Parent != null && latest.LastLeaf.Ancestor(v => v.Is(NodeType.BlockStructure)) != null)
                            )
                        )
                            foreach (var node in CompactAssembleNodes(walker))
                                yield return node;
                        else if (
                            latest != null &&
                            (latest.Token.Is(TokenType.Keyword) || latest.Token.Is("[", "(")) &&
                            !IsJavaScriptKeyword(latest.Token.Value) &&
                            !latest.Is(NodeType.DefineStructure) &&
                            !Engine.IsSeparators(latest.LastProcedureLeaf.Token) &&
                            next.Is(TokenType.Keyword) &&
                            !Engine.IsOrganizers(next)
                        )
                        {
                            yield return Engine.CreateDotNode();
                            foreach (var node in CompactAssembleNodes(walker))
                                yield return node;
                        }
                }
            }
        }

        private bool IsClassMemberName(NodeWalker walker)
        {
            if (walker?.ProcedureFront?.Is("(") != true ||
                ClassBodyLocalities.Count == 0 ||
                ClassBodyLocalities.Peek() != Location)
                return false;

            // Only treat a name at the direct class-body depth as a method key.
            // A call inside a method body is one lexical scope deeper and must
            // continue through normal DEAL accessibility resolution.
            var before = walker.ProcedureBefore;
            return before?.Is("{", "}", ";", "static", "get", "set", "async",
                "public", "private", "protected", "*", "#") == true;
        }

        private bool IsAccessibilityAssignmentTarget(NodeWalker walker)
        {
            if (!CurrentAccessibility.HasValue || walker?.ProcedureFront == null) return false;
            int offset = 1;
            var next = walker.ProcedureFront;
            while (next != null)
            {
                if (next.Is(AssignSigns)) return true;
                if (!next.Is(TokenType.ConcatenatorSymbol)) return false;
                offset += 2;
                next = walker.PeekProcedure(offset);
            }
            return false;
        }

        private Node AssembleWithoutAccessibility(NodeWalker walker, bool normalSection = true)
        {
            var previousAccessibility = CurrentAccessibility;
            var previousEngineAccessibility = Engine.Accessibility;
            CurrentAccessibility = null;
            Engine.Accessibility = "";
            try
            {
                return normalSection ? NormalSectionAssembleNode(walker) : AssembleNode(walker);
            }
            finally
            {
                CurrentAccessibility = previousAccessibility;
                Engine.Accessibility = previousEngineAccessibility;
            }
        }

        protected override Node AssembleNode(NodeWalker walker)
        {
            // DEAL words are contextual: inside a JavaScript object literal they
            // may be ordinary IdentifierName property keys or property values.
            // Normalize them before token-type dispatch, rather than teaching the
            // tokenizer a growing list of exceptions for individual words.
            var token = walker.Front?.Token;
            if (token != null &&
                System.Text.RegularExpressions.Regex.IsMatch(token.Value, @"^[A-Za-z_$][A-Za-z0-9_$]*$"))
            {
                var next = walker.ProcedureFront;
                var before = walker.ProcedureBefore;
                bool inObjectLiteral = NodesStack.Any(n => n?.Token?.Is(TokenType.ObjectData) == true);
                bool isObjectKey = inObjectLiteral && next?.Is(":") == true;
                bool isObjectValue = inObjectLiteral && before?.Is(":") == true;
                if (isObjectKey ||
                    (isObjectValue && !IsJavaScriptKeyword(token.Value)))
                    token.Update(TokenType.Keyword);
            }
            if (token != null &&
                !token.Is(Engine.UniversalName, Engine.GlobalName, Engine.LocalName, "this") &&
                walker.ProcedureFront?.Is(TokenType.ConcatenatorSymbol) == true)
            {
                var qualifiedParts = new List<string> { token.Value };
                int offset = 2;
                var member = walker.PeekProcedure(offset);
                while (member != null)
                {
                    qualifiedParts.Add(member.Value);
                    offset++;
                    var separator = walker.PeekProcedure(offset);
                    if (separator?.Is(TokenType.ConcatenatorSymbol) != true) break;
                    offset++;
                    member = walker.PeekProcedure(offset);
                }
                if (qualifiedParts.Count > 1)
                    Engine.EnsureNamespace(string.Join(".", qualifiedParts.Take(qualifiedParts.Count - 1)));
            }

            bool isFunctionSyntax = token != null &&
                token.Is(TokenType.FunctionKeyword) &&
                string.Equals(token.Value, "function", System.StringComparison.OrdinalIgnoreCase);
            bool isDeclarationName =
                walker.ProcedureBefore?.Is("function", "command", "def", "const", "let", "var", "consider") == true;
            // JavaScript accessor names are property keys, not variable references.
            // Resolving a registered DEAL symbol here would produce invalid syntax
            // such as "get this.count()".
            bool isAccessorName = IsAccessorNameNext;
            if (isAccessorName) IsAccessorNameNext = false;
            bool isClassMemberName = IsClassMemberName(walker);
            if (token != null &&
                !isFunctionSyntax &&
                !isDeclarationName &&
                !isAccessorName &&
                !isClassMemberName &&
                token.Is(TokenType.Keyword, TokenType.FunctionKeyword, TokenType.IdentifierKeyword, TokenType.NamespaceKeyword) &&
                walker.ProcedureBefore?.Is(TokenType.ConcatenatorSymbol) != true &&
                walker.Peek(-1)?.Is(TokenType.ConcatenatorSymbol) != true &&
                !IsAccessibilityAssignmentTarget(walker) &&
                !(NodesStack.Any(n => n?.Token?.Is(TokenType.ObjectData) == true) && walker.ProcedureFront?.Is(":") == true))
                token.Value = Engine.ResolveRegisteredName(token.Value);

            return base.AssembleNode(walker);
        }
        private static bool IsJavaScriptKeyword(string value)
        {
            switch (value)
            {
                case "async":
                case "await":
                case "break":
                case "case":
                case "catch":
                case "class":
                case "const":
                case "continue":
                case "debugger":
                case "default":
                case "delete":
                case "do":
                case "else":
                case "enum":
                case "export":
                case "extends":
                case "false":
                case "finally":
                case "for":
                case "function":
                case "if":
                case "import":
                case "in":
                case "instanceof":
                case "new":
                case "null":
                case "return":
                case "super":
                case "switch":
                case "this":
                case "throw":
                case "true":
                case "undefined":
                case "try":
                case "typeof":
                case "var":
                case "void":
                case "while":
                case "with":
                case "yield":
                case "let":
                case "static":
                case "implements":
                case "interface":
                case "package":
                case "private":
                case "protected":
                case "public":
                    return true;
                default:
                    return false;
            }
        }

        private static bool IsJavaScriptOperator(string value)
        {
            switch (value)
            {
                case "&&": case "||": case "??":
                case "==": case "===": case "!=": case "!==":
                case "<": case ">": case "<=": case ">=":
                case "+": case "-": case "*": case "/": case "%": case "**":
                case "&": case "|": case "^": case "<<": case ">>": case ">>>":
                case "in": case "instanceof":
                    return true;
                default:
                    return false;
            }
        }

        private static bool IsAssignmentOperator(string value)
        {
            switch (value)
            {
                case "=": case "+=": case "-=": case "*=": case "/=": case "%=":
                case "**=": case "<<=": case ">>=": case ">>>=": case "&=": case "|=":
                case "^=": case "&&=": case "||=": case "??=":
                    return true;
                default:
                    return false;
            }
        }

        private static bool ContainsAssignment(Node node)
        {
            if (node == null) return false;
            if (IsAssignmentOperator(node.Token?.Value)) return true;
            return node.Children.Any(ContainsAssignment);
        }

        private static Node FindFirstIdentifier(Node node)
        {
            if (node == null) return null;
            if (node.Token != null && node.Token.Is(TokenType.Keyword, TokenType.NamespaceKeyword, TokenType.IdentifierKeyword))
                return node;
            foreach (var child in node.Children)
            {
                var found = FindFirstIdentifier(child);
                if (found != null) return found;
            }
            return null;
        }

        private bool ContainsPreAccessibleDefinition(Node node)
        {
            if (node == null) return false;
            if (PreAccessibleDefinitions.Remove(node)) return true;
            foreach (var child in node.Children)
                if (ContainsPreAccessibleDefinition(child)) return true;
            return false;
        }

        private Node ApplyAccessibilityToAssignment(Node definition)
        {
            // Named DEAL declarations are already lowered through AccessibleName.
            // This path handles ordinary assignments such as private a.b = value.
            if (definition == null || definition.Is(NodeType.DefineStructure) || !ContainsAssignment(definition))
                return definition;

            var targetRoot = FindFirstIdentifier(definition);
            bool alreadyQualified = targetRoot != null &&
                (targetRoot.Token.Is(Engine.UniversalName, Engine.GlobalName, Engine.LocalName, "this") ||
                 targetRoot.Ancestor(n => n?.Token?.Is(Engine.UniversalName, Engine.GlobalName, Engine.LocalName, "this") == true) != null);
            if (targetRoot != null && !alreadyQualified)
                targetRoot.Token.Value = AccessibleName(targetRoot.Token.Value, false);
            return definition;
        }
        protected override Node AssembleScopeNode(Node node, NodeWalker walker)
        {
            // A namespace's opening brace follows an identifier, which the base
            // JavaScript assembler normally interprets as an object literal.
            // Temporarily mark that identifier as a keyword so this brace is a block.
            var before = walker.ProcedureBefore;
            var previousType = before?.Token?.Type;
            bool forceNamespaceBlock = IsNamespaceBodyNext;
            if (forceNamespaceBlock)
            {
                IsNamespaceBodyNext = false;
                if (before?.Token != null) before.Token.Update(TokenType.Keyword);
            }

            int scopeLocality = Location + 1;
            Node result;
            try { result = base.AssembleScopeNode(node, walker); }
            finally
            {
                if (forceNamespaceBlock && before?.Token != null)
                    before.Token.Update(previousType);
            }

            // The base assembler already removes ordinary keyword entries. Remove
            // command registrations at the same lexical depth as well; Keywords
            // restores any outer entry that was shadowed in this scope.
            Engine?.ActionCommands.RemoveAll(scopeLocality);
            Engine?.FunctionCommands.RemoveAll(scopeLocality);
            Engine?.DefinitionCommands.RemoveAll(scopeLocality);
            return result;
        }

        private void RegisterLocalDeclarationIdentifiers(NodeWalker walker)
        {
            int offset = 0;
            int depth = 0;
            bool expectBinding = true;
            var candidate = walker.ProcedureFront;
            while (candidate != null)
            {
                if (depth == 0 && candidate.Is(TokenType.TerminatorSymbol, TokenType.End))
                    break;

                if (depth == 0 && expectBinding)
                {
                    if (candidate.Token != null &&
                        System.Text.RegularExpressions.Regex.IsMatch(candidate.Token.Value, @"^[A-Za-z_$][A-Za-z0-9_$]*$") &&
                        !IsJavaScriptKeyword(candidate.Token.Value))
                    {
                        // A later declarator in "let first = 0, second = 1" may
                        // be tokenized as an ordinary identifier rather than a
                        // registered keyword. It is still a lexical binding.
                        Engine.SetLocalKeyword(candidate, Location);
                        expectBinding = false;
                    }
                    else if (candidate.Is("{", "["))
                    {
                        // Destructuring patterns are parsed as a nested scope; do not
                        // mistake their initializer identifiers for declarator names.
                        expectBinding = false;
                    }
                }
                else if (depth == 0 && candidate.Is(","))
                {
                    expectBinding = true;
                }

                if (candidate.Is("(", "[", "{")) depth++;
                else if (candidate.Is(")", "]", "}")) depth = Math.Max(0, depth - 1);

                offset++;
                candidate = walker.PeekProcedure(offset);
            }
        }

        protected override Node AssembleStatementNode(Node node, NodeWalker walker)
        {
            // The base JavaScript assembler consumes accessor names through CompactAssembleNode.
            // Mark exactly that next identifier so DEAL accessibility resolution cannot rewrite it.
            if (node?.Token?.Is("get", "set") == true)
            {
                IsAccessorNameNext = true;
                return base.AssembleStatementNode(node, walker);
            }

            var before = walker.ProcedureBefore;
            var next = walker.ProcedureFront;
            var next2 = walker.ProcedureAfter;

            var lname = node.Token.Value.ToLower();
            switch (lname)
            {
                case "class":
                    // The class body is assembled one lexical scope deeper. Track
                    // that exact depth instead of inferring it from token ancestors.
                    ClassBodyLocalities.Push(Location + 1);
                    try { return base.AssembleStatementNode(node, walker); }
                    finally { ClassBodyLocalities.Pop(); }

                case "namespace":
                    var namespaceParts = new List<string>();
                    var namespacePart = walker.WalkProcedure();
                    if (namespacePart == null) return node;
                    namespaceParts.Add(namespacePart.Token.Value);
                    while (walker.ProcedureFront?.Is(TokenType.ConcatenatorSymbol) == true)
                    {
                        walker.WalkProcedure();
                        namespacePart = walker.WalkProcedure();
                        if (namespacePart == null) break;
                        namespaceParts.Add(namespacePart.Token.Value);
                    }
                    var namespaceName = string.Join(".", namespaceParts);
                    bool fileScopedNamespace = walker.ProcedureFront?.Is(TokenType.TerminatorSymbol) == true;
                    if (fileScopedNamespace)
                    {
                        walker.WalkProcedure();
                        Engine.EnterNamespace(namespaceName);
                        return Engine.CreateNamespaceNode(Engine.Namespace, null);
                    }

                    var previousNamespace = Engine.EnterNamespace(namespaceName);
                    var fullNamespace = Engine.Namespace;
                    Node namespaceBody;
                    try
                    {
                        if (walker.ProcedureFront?.Is("{") == true)
                        {
                            IsNamespaceBodyNext = true;
                            namespaceBody = AssembleNode(walker);
                        }
                        else namespaceBody = NormalSectionAssembleNode(walker);
                    }
                    finally
                    {
                        Engine.ExitNamespace(previousNamespace);
                    }
                    return Engine.CreateNamespaceNode(fullNamespace, namespaceBody);

                case "#":
                case "##":
                case "###":
                case "####":
                case "#####":
                case "######":
                    var name = walker.Walk();
                    MoveToStartProcedure(ref walker);
                    Engine.SetActionCommand(name.Update(Location));
                    var actionCall = Engine.CreateLineNode(
                        Engine.CreateCallNode(
                            Engine.CreatePackNode(
                                Engine.CreateDefineIdentifierNode(
                                    AccessibleName(name.Value, true),
                                    Engine.CreateCallableNode(
                                        AssembleWithoutAccessibility(walker)
                                    ), null
                                )
                            )
                        ).Update(NodeType.Region | NodeType.Line)
                    );
                    PreAccessibleDefinitions.Add(actionCall);
                    return actionCall;

                case "function":
                case "command":
                case "def":
                    node.Token.Value = "function";
                    while (next?.Is("*", "async") == true)
                    {
                        if (next?.Is("*") == true) node.Token.Value += walker.WalkProcedure().Value;
                        else if (next?.Is("async") == true) node.Token.Value = walker.WalkProcedure().Value + " " + node.Token.Value;
                        next = walker.ProcedureFront;
                    }
                    if (next?.Is("(") == true)
                        return node.Update(NodeType.DefineStructure | NodeType.Region | NodeType.Line | NodeType.Prepend).AddRange(
                            AssembleNode(walker),
                            walker.ProcedureFront?.Is(AssignSigns) == true ?
                            Engine.CreateReturnedBlockNode(
                                AssembleWithoutAccessibility(MoveToStartProcedure(ref walker))
                            ) : AssembleWithoutAccessibility(walker, false)
                        );
                    if (next?.Is("{") == true)
                        return node.Update(NodeType.DefineStructure | NodeType.Region | NodeType.Line | NodeType.Prepend).AddRange(
                            Engine.CreatePackNode(),
                            walker.ProcedureFront?.Is(AssignSigns) == true ?
                            Engine.CreateReturnedBlockNode(
                                AssembleWithoutAccessibility(MoveToStartProcedure(ref walker))
                            ) : AssembleWithoutAccessibility(walker, false)
                        );
                    var cname = walker.WalkProcedure();
                    next = walker.ProcedureFront;
                    while (next?.Is("*", "async") == true)
                    {
                        if (next?.Is("*") == true) node.Token.Value += walker.WalkProcedure().Value;
                        else if (next?.Is("async") == true) node.Token.Value = walker.WalkProcedure().Value + " " + node.Token.Value;
                        next = walker.ProcedureFront;
                    }
                    object metadata = null;
                    Node m;
                    if (next?.Is("(") == true) // To detect structural functions
                    {
                        var parameterList = AssembleNode(walker);
                        metadata = CreateFunctionMetadata(cname.Token.Value, parameterList);
                        if (lname == "function") Engine?.SetKeyword(cname.Update(Location).Update(cname.Token.Type | TokenType.FunctionKeyword), metadata);
                        else if (lname == "def") Engine?.SetKeyword(cname.Update(Location).Update(cname.Token.Type | TokenType.IdentifierKeyword), metadata);
                        else Engine?.SetFunctionCommand(cname.Update(Location).Update(cname.Token.Type | TokenType.FunctionKeyword), metadata);
                        if (!cname.Value.Contains("."))
                        {
                            var commandName = cname.Value;
                            var declaration = node.Update(NodeType.DefineStructure | NodeType.Region | NodeType.Line | NodeType.Prepend).AddRange(
                                cname.Add(parameterList),
                                cname.LastProcedure.Count > 1 && walker.ProcedureFront?.Is(AssignSigns) != true ? null :
                                        walker.ProcedureFront?.Is(AssignSigns) == true ?
                                            Engine.CreateReturnedBlockNode(
                                                AssembleWithoutAccessibility(MoveToStartProcedure(ref walker))
                                            ) :
                                            AssembleNode(walker)
                            );
                            // Named DEAL declarations are assignments to an accessibility target.
                            // The function expression itself is anonymous; its command metadata
                            // keeps the original source name for DEAL invocation.
                            cname.Token.Value = "";
                            return Engine.CreateDefineIdentifierNode(
                                AccessibleName(commandName, lname == "command"),
                                declaration,
                                ""
                            );
                        }
                        else
                        {
                            m = AssembleWithoutAccessibility(walker);
                            if (m.Count > 0)
                                if (m.Top.Is("{"))
                                    m = Engine.CreateNode(node.Token.Value, TokenType.Statement, NodeType.Region | NodeType.Line, parameterList, m);
                                else if (m.Top.Is(EqualSigns) && !m.Top.Top.Is("{"))
                                {
                                    m.Top.Update(
                                        "{",
                                        TokenType.Scope,
                                        NodeType.BlockStructure,
                                        Engine.CreateNode(
                                            System.Text.RegularExpressions.Regex.IsMatch(m.Top.Value, "return|yield") ? null : node.Token.Value.EndsWith("*") ? "yield" : "return",
                                            TokenType.Statement,
                                            NodeType.Line,
                                            m.Top.Children.ToArray()
                                        )
                                    );
                                    m = Engine.CreateNode(node.Token.Value, TokenType.Statement, NodeType.Region | NodeType.Line, parameterList, m);
                                }
                        }
                    }
                    else // Detect variable functions
                    {
                        if (next?.Is(TokenType.Middle | TokenType.Symbol) == true)
                            walker.Walk();
                        m = AssembleWithoutAccessibility(walker);
                        if (m.Is("function")) // Detect functions
                        {
                            foreach (var item in m.Children)
                                if (item.Is("("))
                                {
                                    metadata = CreateFunctionMetadata(cname.Token.Value, item);
                                    break;
                                }
                        }
                        else if (m.Count > 1 && m.Child(0).Is("(")) // Detect arrow functions
                            if (m.Child(1).Is("{"))
                            {
                                metadata = CreateFunctionMetadata(cname.Token.Value, m.Child(0));
                                m = Engine.CreateNode(node.Token.Value, TokenType.Statement, NodeType.Region | NodeType.Line, m);
                            }
                            else if (m.Child(1).Is(EqualSigns) && !m.Child(1).Child(0).Is("{"))
                            {
                                metadata = CreateFunctionMetadata(cname.Token.Value, m.Child(0));
                                m.Children[1].Update(
                                    "{",
                                    TokenType.Scope,
                                    NodeType.BlockStructure,
                                    Engine.CreateNode(
                                        System.Text.RegularExpressions.Regex.IsMatch(m.Children[1].Value, "return|yield") ? null : node.Token.Value.EndsWith("*") ? "yield" : "return",
                                        TokenType.Statement,
                                        NodeType.Line,
                                        m.Children[1].Children.ToArray()
                                    )
                                );
                                m = Engine.CreateNode(node.Token.Value, TokenType.Statement, NodeType.Region | NodeType.Line, m);
                            }
                        if (metadata == null)
                        {
                            if (lname == "function") Engine?.SetKeyword(cname.Update(Location).Update(cname.Token.Type | TokenType.FunctionKeyword));
                            else if (lname == "def") Engine?.SetKeyword(cname.Update(Location).Update(cname.Token.Type | TokenType.IdentifierKeyword));
                            else Engine?.SetDefinitionCommand(cname.Update(Location));
                        }
                        else
                        {
                            if (lname == "function") Engine?.SetKeyword(cname.Update(Location).Update(cname.Token.Type | TokenType.FunctionKeyword), metadata);
                            else if (lname == "def") Engine?.SetKeyword(cname.Update(Location).Update(cname.Token.Type | TokenType.IdentifierKeyword), metadata);
                            else Engine?.SetFunctionCommand(cname.Update(Location).Update(cname.Token.Type | TokenType.FunctionKeyword), metadata);
                        }
                    }
                    var definition = Engine.CreateDefineIdentifierNode(
                        AccessibleName(cname.Value, lname == "command"),
                        m,
                        ""
                    );
                    return definition;

                case "implements":
                case "extends":
                    MoveToStartProcedure(ref walker);
                    return node.Update(NodeType.DefineStructure).AddRange(walker.Walk(), AssembleNode(walker));

                case "do":
                case "begin":
                case "doing":
                    if (node.Token.Is("do") && next?.Is("{") == true)
                        return node.AddRange(AssembleNode(walker), walker.WalkProcedure().Add(Engine.CreatePackNode(TrimmedCompactAssembleNode(walker))));
                    MoveToStartProcedure(ref walker);

                    Location++;
                    var doChildren = new List<Node>();
                    while (walker.IsRunning && !walker.Front.Is("end"))
                    {
                        var n = NormalSectionAssembleNode(walker);
                        if (!n.Is(NodeType.None)) doChildren.Add(n);
                    }
                    if (walker.IsRunning && walker.Front.Is("end")) walker.Walk();
                    Engine.RemoveScopedRegistrations(Location);
                    Location--;
                    //if (Engine.IsSeparators(walker.Current))
                    //{
                    //    BreakSequenceSwitch++;
                    //    walker.Walk();
                    //}
                    if (node.Token.Is("doing"))
                        return Engine.CreateCallableNode(Engine.CreateBlockNode(doChildren.ToArray()));
                    else return Engine.CreateBlockNode(doChildren.ToArray());

                case "if":
                    if (next?.Is("(") == true) break;
                    MoveToStartProcedure(ref walker);

                    var cond = Engine.CreatePackNode(TrimmedCompactAssembleNode(walker));
                    var onTrue = NormalSectionAssembleNode(MoveToStartProcedure(ref walker));
                    Node onFalse = null;
                    if (TrimSeparators(walker).ProcedureFront?.Is("else") == true)
                    {
                        walker.MoveProcedure();
                        MoveToStartProcedure(ref walker);
                        onFalse = NormalSectionAssembleNode(walker);
                    }
                    bool isnormal = onFalse == null || (
                        Engine.IsGlobalNeeder(onTrue) ||
                        Engine.IsGlobalNeeder(onFalse) ||
                        before == null ||
                        Engine.IsFlag(before) ||
                        before.Is("{", "do", "begin", "end", "else") ||
                        before.Is(TokenType.TerminatorSymbol)
                    );
                    if (isnormal)
                        if (onFalse == null) return node.Update(NodeType.ConditionStructure).AddRange(
                             cond, Engine.CreateLineNode(onTrue)
                         );
                        else return node.Update(NodeType.ConditionStructure).AddRange(
                            cond, Engine.CreateLineNode(onTrue), Engine.CreateLineNode(Engine.CreateNode("else", TokenType.Statement, NodeType.ConditionStructure, onFalse))
                         );
                    else return Engine.CreatePackNode(
                        cond.AddRange(Engine.CreateNode("?", TokenType.Symbol | TokenType.Middle, NodeType.Depend, Engine.TrimSeparators(onTrue), Engine.CreateNode(":", TokenType.Symbol | TokenType.Middle, NodeType.Depend, Engine.TrimSeparators(onFalse))))
                    );

                case "else":
                    if (TernariesStack.Count > 0 && TernariesStack.First() == Location)
                    {
                        node.Update(TokenType.Symbol, ":", NodeType.Depend);
                        TernariesStack.Pop();
                        return node.Add(CompactAssembleNode(walker));
                    }
                    else break;

                case "for":
                    if (next?.Is("(") == true) break;
                    MoveToStartProcedure(ref walker);
                    if (
                        walker.ProcedureAfter?.Is("of", "in") == true ||
                        walker.PeekProcedure(2)?.Is("of", "in") == true ||
                        walker.PeekProcedure(3)?.Is("of", "in") == true
                    )
                    {
                        if (walker.ProcedureFront.Is("var", "const", "let"))
                            return node.Update(NodeType.IterationStructure).AddRange(
                                 Engine.CreatePackNode(TrimmedCompactAssembleNode(walker)),
                                 NormalSectionAssembleNode(MoveToStartProcedure(ref walker))
                            );
                        else return node.Update(NodeType.IterationStructure).AddRange(
                            Engine.CreatePackNode(
                                Engine.CreateNode(
                                    "const",
                                    TokenType.Statement, NodeType.DefineStructure,
                                    TrimmedCompactAssembleNode(walker)
                                )
                            ),
                            NormalSectionAssembleNode(MoveToStartProcedure(ref walker))
                        );
                    }
                    else
                        return node.Update(NodeType.IterationStructure).AddRange(
                        Engine.CreatePackNode(
                            Engine.CreateNode("", TrimmedCompactAssembleNode(walker), Engine.CreateNode(";", TokenType.TerminatorSymbol)),
                            Engine.CreateNode("", TrimmedCompactAssembleNode(MoveToStartProcedure(ref walker)), Engine.CreateNode(";", TokenType.TerminatorSymbol)),
                            TrimmedCompactAssembleNode(MoveToStartProcedure(ref walker))
                        ),
                        NormalSectionAssembleNode(MoveToStartProcedure(ref walker))
                    );

                case "while":
                    if (next?.Is("(") == true) break;
                    MoveToStartProcedure(ref walker);

                    return node.Update(NodeType.IterationStructure).AddRange(
                        Engine.CreatePackNode(TrimmedCompactAssembleNode(walker)),
                         NormalSectionAssembleNode(MoveToStartProcedure(ref walker))
                     );

                case "var":
                case "let":
                case "const":
                    // Register every top-level declarator before assembling initializers.
                    // This makes later bindings in a multi-declaration visible while
                    // preventing identifiers used only by an initializer from becoming locals.
                    RegisterLocalDeclarationIdentifiers(walker);
                    return node.Add(CompactAssembleNode(walker));

                case "consider":
                    string ntype = "";
                    if (next?.Is("const", "constant") == true)
                    {
                        node = walker.Walk();
                        ntype = "const";
                    }
                    else if (next?.Is("var", "variable") == true)
                    {
                        node = walker.Walk();
                        ntype = "var";
                    }
                    else if (next?.Is("let") == true)
                    {
                        node = walker.Walk();
                        ntype = "let";
                    }
                    MoveToStartProcedure(ref walker);

                    var nname = walker.Walk();
                    next = walker.ProcedureFront;

                    if (next?.Is("const", "constant") == true)
                    {
                        node = walker.Walk();
                        ntype = "const";
                    }
                    else if (next?.Is("var", "variable") == true)
                    {
                        node = walker.Walk();
                        ntype = "var";
                    }
                    else if (next?.Is("let") == true)
                    {
                        node = walker.Walk();
                        ntype = "let";
                    }
                    MoveToStartProcedure(ref walker);

                    Engine.SetKeyword(nname.Update(Location));
                    var assignedValue = NormalSectionAssembleNode(walker);
                    if (string.IsNullOrEmpty(ntype))
                        return Engine.CreateDefineIdentifierNode(
                            AccessibleName(nname.Value, false),
                            assignedValue,
                            ""
                        );
                    return node.Update(TokenType.Statement, ntype).AddRange(
                            nname,
                            Engine.CreateNode("=", TokenType.Symbol, NodeType.Depend, assignedValue)
                        );

                case "try":
                    if (next?.Is("{") == true) break;
                    MoveToStartProcedure(ref walker);

                    var children = new List<Node>();
                    while (walker.Front != null && !walker.Front.Is("catch", "finally"))
                    {
                        var n = NormalSectionAssembleNode(walker);
                        if (!n.Is(NodeType.None)) children.Add(n);
                    }
                    return node.AddRange(Engine.CreateBlockNode(children.ToArray()), AssembleNode(walker));
                case "catch":
                    if (next?.Is("(", "{") == true) break;
                    MoveToStartProcedure(ref walker);
                    next = walker.ProcedureFront;
                    next2 = walker.ProcedureAfter;
                    if (next == null) return node;
                    if (next.Is(TokenType.Keyword) && Engine.IsDelimiters(next2))
                        return node.AddRange(
                                Engine.CreatePackNode(TrimmedCompactAssembleNode(walker)),
                                Engine.CreateBlockNode(NormalSectionAssembleNode(MoveToStartProcedure(ref walker))),
                                walker.ProcedureFront?.Is("finally", "catch") == true ? AssembleNode(walker) : null);
                    else return node.AddRange(
                             (next.Is("(") ? new[] {
                                AssembleNode(walker),
                                Engine.CreateBlockNode(NormalSectionAssembleNode(walker)),
                                walker.ProcedureFront?.Is("finally", "catch") == true ? AssembleNode(walker) : null
                             } : new[] {
                                Engine.CreateBlockNode(NormalSectionAssembleNode(walker)),
                                walker.ProcedureFront?.Is("finally", "catch") == true ? AssembleNode(walker) : null}
                             )
                     );
                case "finally":
                    if (next?.Is("{") == true) break;
                    MoveToStartProcedure(ref walker);

                    return node.AddRange(
                        Engine.CreateBlockNode(NormalSectionAssembleNode(walker)),
                        walker.ProcedureFront?.Is("finally", "catch") == true ? AssembleNode(walker) : null
                    );

                case "private":
                case "protected":
                case "internal":
                case "public":
                    var previousAccessibility = CurrentAccessibility;
                    var previousEngineAccessibility = Engine.Accessibility;
                    CurrentAccessibility = lname == "private" ? AccessType.Private
                        : lname == "protected" ? AccessType.Protected
                        : lname == "internal" ? AccessType.Internal
                        : AccessType.Public;
                    Engine.Accessibility = CurrentAccessibility.ToString();
                    Node accessibleDefinition;
                    try
                    {
                        accessibleDefinition = SectionAssembleNode(walker);
                        if (!ContainsPreAccessibleDefinition(accessibleDefinition))
                            accessibleDefinition = ApplyAccessibilityToAssignment(accessibleDefinition);
                    }
                    finally
                    {
                        CurrentAccessibility = previousAccessibility;
                        Engine.Accessibility = previousEngineAccessibility;
                    }
                    // Accessibility is a declaration modifier, not emitted JavaScript.
                    return accessibleDefinition ?? node;
            }

            return base.AssembleStatementNode(node, walker);
        }
        protected override Node AssembleSymbolNode(Node node, NodeWalker walker)
        {
            // Any BY token not consumed by its owning instruction is a separator.
            if (node.Is("by"))
                return node.Update(TokenType.DelimiterSymbol, ",", NodeType.Append);

            var before = walker.ProcedureBefore;
            var next = walker.ProcedureFront;

            if (
                before?.Is(TokenType.Keyword) == true &&
                node.Is("=") &&
                !Engine.HasCommand(before.Token.Value) &&
                !before.Token.Value.Contains(".") &&
                before.Ancestor(n => n?.Token?.Is(TokenType.ConcatenatorSymbol) == true) == null
            )
                Engine.SetKeyword(before.Update(Location));

            if (node.Is("is"))
                if (node.Count <= 0 && before?.Is(TokenType.Keyword) == true && next?.Is(TokenType.Keyword) == true)
                    return AssembleSuffixNode(node.Update(TokenType.Suffix, "." + node.Token.Value + next.Value, NodeType.Append), walker.MoveProcedure());
                else return AssembleSymbolNode(node.Update("=="), walker);
            else if (Engine.IsSeparators(node))
            {
                if (next?.Token?.Type == TokenType.Statement)
                    return node.Update(TokenType.TerminatorSymbol, ";", NodeType.Append);
                else if (node.Is(TokenType.DelimiterSymbol) && next?.Is(TokenType.DelimiterSymbol) == true)
                {
                    BreakSequenceSwitch++;
                    return new Node();
                }
                else if (node.Is(TokenType.TerminatorSymbol) && next?.Is(TokenType.DelimiterSymbol) == true)
                {
                    BreakSectionSwitch++;
                    return new Node();
                }
                else if (Engine.IsComplementors(next) || Engine.IsMediators(next))
                    return new Node();
            }
            else if (
                (Engine.IsAcceptors(before) || Engine.IsDelimiters(before)) &&
                !IsJavaScriptOperator(node.Token.Value) &&
                !node.Is(BreakSigns) &&
                (Engine.IsSeparators(next) || Engine.IsComplementors(next) || Engine.IsMediators(next) || Engine.IsFinalizers(next) || Engine.IsOrganizers(next))
            )
                return node.Update(TokenType.StringData, Newtonsoft.Json.JsonConvert.ToString(node.Token.Value), NodeType.Chunk);
            else if (Engine.IsMediators(node) && (Engine.IsSeparators(next) || next?.Is(BreakSigns) == true))
                return AssembleSymbolNode(node, walker.MoveProcedure());
            else if (node.Is(":") && ByArgumentSwitch <= 0 && !Inwrap() && !(TernariesStack.Count > 0 && TernariesStack.First() == Location))
            {
                //BreakSequenceSwitch++;
                //return new Node();
                return node.Update(TokenType.TerminatorSymbol);
            }
            //if (next?.Is(TokenType.Symbol) == true && !Engine.IsSeparators(next)  && !Engine.IsInitializers(next))
            //    return AssembleSymbolNode(node.Update(node.Token.Type | next.Token.Type, node.Value + next.Value), walker.MoveToProcedure());
            return base.AssembleSymbolNode(node, walker);
        }
     
        protected override Node AssembleKeywordNode(Node node, NodeWalker walker)
        {
            var before = walker.ProcedureBefore;
            if (before?.Is("class", "interface", "enum", "implements", "extends", "static") == true)
                return node;

            var next = walker.ProcedureFront;
            if (next?.Is(":") == true && Inwrap())
                return node;

            bool isDetectable = before?.Is(TokenType.IdentifierKeyword, TokenType.NamespaceKeyword, TokenType.ConcatenatorSymbol) == true ||
                next?.Is(EqualSigns) == true;
            bool isDirect = node.Value.Contains(".");

            int commandLength = -1;
            var pfKeyword = isDetectable ? null : Engine.GetKeyword(node.Token.Value, TokenType.FunctionKeyword);
            bool isPureFunction = pfKeyword != null;
            if (isPureFunction) node.Token.Update(node.Token.Type | pfKeyword.Type, pfKeyword.Namespace(0, "."));
            var piKeyword = isPureFunction ? null : isDetectable ? null : FindHierarchicalKeyword(Engine?.Keywords, node.Token.Value, false, walker, ref commandLength);
            bool isPureIdentifier = piKeyword != null;
            if (isPureIdentifier) node.Token.Update(piKeyword.Type, piKeyword.Namespace(0, "."));

            var acKeyword = isDetectable ? null : FindHierarchicalKeyword(Engine?.ActionCommands, node.Token.Value, true, walker, ref commandLength);
            bool isActionCommand = acKeyword != null;
            if (isActionCommand) node.Token.Update(acKeyword.Type, acKeyword.Namespace(0, "."));
            var dcKeyword = isDetectable ? null : FindHierarchicalKeyword(Engine?.DefinitionCommands, node.Token.Value, true, walker, ref commandLength);
            bool isDefinitionCommand = dcKeyword != null;
            if (isDefinitionCommand) node.Token.Update(dcKeyword.Type, dcKeyword.Namespace(0, "."));
            var fcKeyword = isDetectable ? null : FindHierarchicalKeyword(Engine?.FunctionCommands, node.Token.Value, true, walker, ref commandLength);
            bool isFunctionCommand = fcKeyword != null;
            if (isFunctionCommand) node.Token.Update(fcKeyword.Type, fcKeyword.Namespace(0, "."));

            next = walker.ProcedureFront;
            var next2 = walker.ProcedureAfter;

            isPureFunction = isPureFunction && node.Token.Is(TokenType.FunctionKeyword);
            isPureIdentifier = isPureIdentifier && node.Token.Is(TokenType.Keyword);
            isActionCommand = isActionCommand && node.Token.Is(TokenType.Keyword);
            isDefinitionCommand = isDefinitionCommand && node.Token.Is(TokenType.Keyword);
            isFunctionCommand = (isFunctionCommand || isDefinitionCommand) && node.Token.Is(TokenType.FunctionKeyword);

            bool isIdentifier = isPureIdentifier || isDefinitionCommand;
            bool isFunction = isPureFunction || isFunctionCommand;
            bool isDetected = isActionCommand || isIdentifier || isFunction;
            bool isEnclosed = before?.Is("(") == true && next?.Is(")") == true;
            bool isArgumentStart =
                next?.Is(TokenType.Data) == true ||
                next?.Is("{", "(", "...") == true ||
                (
                    isFunction &&
                    next?.Is(TokenType.Keyword) == true
                );
            bool isBounded = next == null || Engine.IsSeparators(next) || Engine.IsComplementors(next) || Engine.IsMediators(next) || Engine.IsFinalizers(next) || Engine.IsOrganizers(next);
            bool isDelimiterContinuation =
                next2?.Is(TokenType.Keyword) == true || Engine.IsConnectors(next2) ||
                Engine.IsComplementors(next2) || Engine.IsMediators(next2) ||
                Engine.IsFinalizers(next2) || Engine.IsOrganizers(next2);

            // BY immediately after a callable starts an argument list. When an
            // unmatched opening parenthesis belongs to an existing call, BY is an
            // argument separator instead (for example, FROM in all(predicate from source)).
            bool isInsideCallArguments = IsInsideCallArguments(walker);
            if (!IsSelectProjection && !isInsideCallArguments && next?.Is("by") == true)
                return AssembleByInvocation(
                    node,
                    walker,
                    GetMemberReceiverName(node, walker),
                    NodesStack.Any(parent => parent?.Token?.Is("new") == true)
                );

            if (isDetected)
            {
                if (isActionCommand)
                    if (next?.Is(TokenType.Keyword) == true)
                        return node
                            .Update(TokenType.NamespaceKeyword, NodeType.CallStructure)
                            .AddRange(
                                Engine.CreatePackNode(),
                                Engine.IsComplementors(next) ? null : Engine.CreateDotNode(),
                                NormalCompactAssembleNode(walker)
                            );
                    else return node.Add(Engine.CreatePackNode()).Update(TokenType.Data, NodeType.Chunk);
                else if (isEnclosed)
                    return node;
                else if (isArgumentStart && isFunctionCommand)
                {
                    var receiverName = GetMemberReceiverName(node, walker);
                    var argumentsNode = next.Is("(")
                        ? AssembleNode(walker)
                        : Engine.CreatePackNode(NormalSequenceAssembleNode(walker));
                    return AssembleFunctionInvocation(node.Update(NodeType.CallStructure), argumentsNode, receiverName);
                }
                //else if (!isDirect && isBounded && isFunctionCommand)
                //    return node.Add(Engine.CreatePackNode());
            }

            if (node.Is(TokenType.NamespaceKeyword))
                if (next?.Is(TokenType.ConcatenatorSymbol) == true || next?.Is(TokenType.Keyword) != true)
                    return node.Add(CompactAssembleNode(walker));
                else return node.Add(Engine.CreateDotNode(CompactAssembleNode(walker)));
            else if (node.Is(TokenType.FunctionKeyword))
            {
                if (next?.Is("(") == true)
                {
                    var receiverName = GetMemberReceiverName(node, walker);
                    var argumentsNode = AssembleNode(walker);
                    if (walker.ProcedureFront?.Is("{") == true)
                        return node.Add(argumentsNode).Update(NodeType.DefineStructure).Add(AssembleNode(walker));
                    return AssembleFunctionInvocation(node, argumentsNode, receiverName);
                }
                else if (before?.Is(TokenType.ConcatenatorSymbol) == true) return node;
                else if (next?.Is(TokenType.ConcatenatorSymbol) == true)
                    return node.Update(TokenType.NamespaceKeyword);
                else if (isBounded && next?.Is(TokenType.Symbol) != true && !isDirect && before?.Is(":") != true && before?.Is(TokenType.Symbol) != true)
                    return node.Add(Engine.CreatePackNode(TrimmedSequenceAssembleNode(walker)));
            }
            if (!node.Is("this") && isArgumentStart && !isBounded)
            {
                var receiverName = GetMemberReceiverName(node, walker);
                var argumentsNode = next.Is("(")
                    ? AssembleNode(walker)
                    : Engine.CreatePackNode(NormalSequenceAssembleNode(walker));
                return AssembleFunctionInvocation(node.Update(TokenType.FunctionKeyword, NodeType.CallStructure), argumentsNode, receiverName);
            }
            else if (next?.Is(TokenType.Keyword) == true)
            {
                var qualifiedChild = NormalCompactAssembleNode(walker);

                // A whitespace-qualified named call is rewritten while its
                // final member is assembled. Do not leave the outer namespace
                // nodes in front of that standalone DEAL.invoke expression:
                // the invocation already contains the complete bound callee.
                // The namespace assembler can wrap a rewritten invocation in
                // intermediate namespace nodes. Find the invocation within that
                // qualified expression before prefixing it with the namespace.
                var rewrittenInvocation = qualifiedChild?.Seek(n =>
                    n.Is(NodeType.CallStructure) &&
                    string.Equals(n.Token?.Value, "DEAL.invoke", StringComparison.Ordinal));
                if (rewrittenInvocation != null)
                    return ExtractRewrittenInvocationExpression(qualifiedChild) ?? qualifiedChild;

                node.Update(TokenType.NamespaceKeyword, NodeType.CallStructure).AddRange(
                    Engine.IsComplementors(next) ? null : Engine.CreateDotNode(),
                    qualifiedChild
                );
                if (
                    before?.Is(TokenType.NamespaceKeyword) == true &&
                    before?.Count < 1 &&
                    walker.Front?.Is(TokenType.Keyword) == true
                )
                    return base.AssembleKeywordNode(node, walker);
                else return node;
            }
            else if (Engine.IsDelimiters(next) && isDelimiterContinuation)
                return node.Update(NodeType.CallStructure);
            else return node.Update(node.Token.Type | TokenType.IdentifierKeyword, NodeType.CallStructure);
            //return base.AssembleKeywordNode(node, walker);
        }
        /// <summary>
        /// Converts a call's argument AST to DEAL.invoke only when the argument
        /// list contains a top-level named argument. Positional calls retain
        /// their original AST and generated JavaScript.
        /// </summary>
        /// <summary>
        /// Removes namespace wrappers before a rewritten DEAL.invoke node while
        /// retaining any expression nodes that follow that invocation (for
        /// example, a comparison operator and its right-hand operand).
        /// </summary>
        private Node ExtractRewrittenInvocationExpression(Node node)
        {
            if (node == null) return null;
            if (node.Is(NodeType.CallStructure) &&
                string.Equals(node.Token?.Value, "DEAL.invoke", StringComparison.Ordinal))
                return node.Clone();

            for (int i = 0; i < node.Count; i++)
            {
                var extracted = ExtractRewrittenInvocationExpression(node.Child(i));
                if (extracted == null) continue;

                var expression = new List<Node> { extracted };
                for (int j = i + 1; j < node.Count; j++)
                    if (node.Child(j) != null)
                        expression.Add(node.Child(j).Clone());

                return expression.Count == 1
                    ? extracted
                    : new Node(null, NodeType.Chunk, Location, expression.ToArray());
            }

            return null;
        }
        private Node AssembleFunctionInvocation(Node callee, Node argumentList, string receiverName)
        {
            if (callee == null || argumentList == null || !argumentList.Is(NodeType.BlockStructure) || !argumentList.Token.Is("("))
                return callee?.Add(argumentList);

            var items = argumentList.Children.ToList();
            var properties = new List<Node>();
            var positionalIndex = 0;
            var hasNamed = false;
            var colon = Engine.CreateNode(":", NodeType.Append, TokenType.Symbol);
            var comma = Engine.CreateNode(",", NodeType.Append, TokenType.DelimiterSymbol);

            for (int i = 0; i < items.Count; i++)
            {
                // Inspect a clone: TrimSeparators may mutate its node, and the original
                // argument list must remain untouched when this is an ordinary JS call.
                var item = Engine.TrimSeparators(items[i]?.Clone());
                if (item == null || item.Is(TokenType.DelimiterSymbol, TokenType.TerminatorSymbol, TokenType.Comment))
                    continue;
                if (TryGetCompleteNamedArgument(item, out var completeKey, out var completeValue))
                {
                    properties.Add(Engine.CreateNode(completeKey.Token.Value, TokenType.IdentifierKeyword, NodeType.DefineStructure, colon.Clone(), completeValue.Clone(), comma.Clone()));
                    hasNamed = true;
                    continue;
                }
                if (IsNamedArgumentKey(item) &&
                    i + 1 < items.Count &&
                    TryGetNamedArgumentValue(items[i + 1], out var namedValue))
                {
                    properties.Add(Engine.CreateNode(item.Token.Value, TokenType.IdentifierKeyword, NodeType.DefineStructure, colon.Clone(), namedValue.Clone(), comma.Clone()));
                    hasNamed = true;
                    i++;
                    continue;
                }
                properties.Add(Engine.CreateNode(
                    positionalIndex.ToString(System.Globalization.CultureInfo.InvariantCulture),
                    TokenType.NumberData,
                    NodeType.DefineStructure,
                    colon.Clone(),
                    item.Clone(), comma.Clone()));

                positionalIndex++;
            }

            if (!hasNamed)
                return callee.Add(argumentList);

            Node callable;
            Node receiver;
            string metadataName;
            if (!string.IsNullOrEmpty(receiverName))
            {
                metadataName = callee.Token.Value.Contains(".") ? callee.Token.Value : receiverName + "." + callee.Token.Value;
                callable = Engine.CreateCallFunctionNode(metadataName + ".bind", Engine.CreateNode(receiverName, TokenType.IdentifierKeyword));
                receiver = Engine.CreateNode("undefined", TokenType.Keyword);
            }
            else
            {
                metadataName = callee.Token.Value;
                callable = callee.Clone();
                receiver = Engine.CreateNode("this", TokenType.Keyword);
            }

            if (properties.Count > 0) properties[properties.Count - 1] = Engine.TrimSeparators(properties[properties.Count - 1]);

            var argumentObject = Engine.CreateBlockNode(properties.ToArray());
            var metadataNameNode = Engine.CreateNode(string.IsNullOrWhiteSpace(metadataName)? metadataName : $"\"{metadataName}\"", TokenType.StringData);
            return Engine.CreateCallFunctionNode("DEAL.invoke", callable, argumentObject, receiver, metadataNameNode);
        }
        private bool IsInsideCallArguments(NodeWalker walker)
        {
            int depth = 0;
            for (int i = walker.Index - 2; i >= 0; i--)
            {
                var current = walker.Content[i];
                if (current == null) continue;

                if (current.Is(")"))
                {
                    depth++;
                    continue;
                }
                if (current.Is("("))
                {
                    if (depth > 0)
                    {
                        depth--;
                        continue;
                    }

                    var callable = i > 0 ? walker.Content[i - 1] : null;
                    return callable?.Is(
                        TokenType.FunctionKeyword,
                        TokenType.IdentifierKeyword,
                        TokenType.NamespaceKeyword,
                        TokenType.Keyword
                    ) == true;
                }

                if (depth == 0 && current.Is(";", "{", "}"))
                    return false;
            }
            return false;
        }

        private Node AssembleByInvocation(Node node, NodeWalker walker, string receiverName, bool isConstructor = false)
        {
            // The preposition is a delimiter token, but the first argument may be a
            // literal. Advance exactly one raw token so separator trimming cannot skip it.
            var argumentStart = walker.Peek(1);
            walker.Move(1);
            Node argumentList;
            if (argumentStart == null ||
                argumentStart.Is(TokenType.Symbol) ||
                Engine.IsSeparators(argumentStart) ||
                Engine.IsComplementors(argumentStart) ||
                Engine.IsMediators(argumentStart) ||
                Engine.IsFinalizers(argumentStart) ||
                Engine.IsOrganizers(argumentStart))
                argumentList = Engine.CreatePackNode();
            else
            {
                Node arguments;
                ByArgumentSwitch++;
                try { arguments = NormalSequenceAssembleNode(walker); }
                finally { ByArgumentSwitch--; }
                var argumentItems = arguments != null && arguments.Is(NodeType.Chunk)
                    ? arguments.Children.ToArray()
                    : new[] { arguments };
                argumentList = Engine.CreatePackNode(argumentItems);
            }

            // Preserve FunctionKeyword so the JavaScript generator emits callee(...)
            // rather than inserting whitespace before the argument pack.
            var callee = node.Update(TokenType.FunctionKeyword, NodeType.CallStructure);
            return isConstructor
                ? callee.Add(argumentList)
                : AssembleFunctionInvocation(callee, argumentList, receiverName);
        }
        private bool IsNamedArgumentKey(Node node)
        {
            return node?.Token != null &&
                System.Text.RegularExpressions.Regex.IsMatch(
                    node.Token.Value ?? "",
                    @"^[A-Za-z_$][A-Za-z0-9_$]*$");
        }
        private bool ContainsTernaryOperator(Node node)
        {
            if (node == null) return false;
            if (node.Is("?")) return true;
            return node.Children != null && node.Children.Any(ContainsTernaryOperator);
        }
        private bool TryGetNamedArgumentValue(Node node, out Node value)
        {
            value = null;
            if (node == null) return false;

            if (node.Is(":") && node.Count > 0)
            {
                value = node.LastProcedure;
                return true;
            }

            if (node.Is(NodeType.Depend) && node.Count > 1 && node.FirstProcedure.Is(":"))
            {
                value = node.LastProcedure;
                return true;
            }

            return false;
        }
        private bool TryGetCompleteNamedArgument(Node node, out Node key, out Node value)
        {
            key = null;
            value = null;
            if (node == null || !node.Is(NodeType.Chunk) || node.Count < 2)
                return false;

            for (int i = 1; i < node.Count; i++)
            {
                var candidateKey = node.Child(i - 1);
                // A named-argument key must be a plain identifier. In
                // particular, the expression before a ternary ':' (such as
                // the number 2 in "true ? 2 : 3") is never a valid key.
                if (!IsNamedArgumentKey(candidateKey))
                    continue;

                // Only inspect the expression prefix. A ternary inside the
                // value of a real named argument is valid and must not hide it.
                bool isTernaryColon = false;
                for (int j = 0; j < i; j++)
                    if (ContainsTernaryOperator(node.Child(j)))
                    {
                        isTernaryColon = true;
                        break;
                    }

                if (!isTernaryColon && TryGetNamedArgumentValue(node.Child(i), out value))
                {
                    key = candidateKey;
                    return true;
                }
            }

            return false;
        }
        private string GetMemberReceiverName(Node callee, NodeWalker walker)
        {
            if (callee == null) return null;
            var name = callee.Token.Value ?? "";
            int dot = name.LastIndexOf('.');
            if (dot > 0 && dot < name.Length - 1)
                return name.Substring(0, dot);

            // The token immediately before the callee may be either a dot
            // (h.j.k.f) or another identifier (h j k f). Normalize both
            // forms to a dotted receiver path.
            var parts = new List<string>();
            var previousToken = walker?.ProcedureBefore;
            int offset;

            if (previousToken?.Is(TokenType.ConcatenatorSymbol) == true || previousToken?.Is(".") == true)
            {
                var previousName = walker.PeekProcedure(-3);
                if (previousName == null || !previousName.Is(TokenType.Keyword, TokenType.IdentifierKeyword, TokenType.FunctionKeyword))
                    return null;
                parts.Insert(0, previousName.Token.Value);
                offset = 4;
            }
            else if (previousToken != null &&
                previousToken.Is(TokenType.Keyword, TokenType.IdentifierKeyword, TokenType.FunctionKeyword))
            {
                parts.Insert(0, previousToken.Token.Value);
                offset = 3;
            }
            else
                return null;

            while (true)
            {
                var candidate = walker.PeekProcedure(-offset);
                if (candidate == null)
                    break;

                if (candidate.Is(TokenType.ConcatenatorSymbol) || candidate.Is("."))
                {
                    var nameNode = walker.PeekProcedure(-(offset + 1));
                    if (nameNode == null || !nameNode.Is(TokenType.Keyword, TokenType.IdentifierKeyword, TokenType.FunctionKeyword))
                        break;
                    parts.Insert(0, nameNode.Token.Value);
                    offset += 2;
                    continue;
                }

                // Whitespace-separated namespace components have no explicit
                // separator token, so consecutive identifier tokens form the
                // receiver chain.
                if (candidate.Is(TokenType.Keyword, TokenType.IdentifierKeyword, TokenType.FunctionKeyword))
                {
                    parts.Insert(0, candidate.Token.Value);
                    offset++;
                    continue;
                }

                break;
            }

            return string.Join(".", parts);
        }
        private object CreateFunctionMetadata(string name, Node parameterList)
        {
            var parameters = new List<Dictionary<string, object>>();
            if (parameterList != null)
            {
                var items = parameterList.Is(NodeType.BlockStructure) && parameterList.Token.Is("(")
                    ? parameterList.Children
                    : new[] { parameterList };
                foreach (var item in items)
                {
                    if (item == null || item.Is(TokenType.DelimiterSymbol, TokenType.TerminatorSymbol)) continue;

                    // An identifier can itself own separator nodes in this AST.
                    // Do not require Count == 0: for example, the first parameter
                    // may be represented as IdentifierKeyword("a") -> comma.
                    var nameNode = item.Token != null &&
                        System.Text.RegularExpressions.Regex.IsMatch(
                            item.Token.Value,
                            @"^\*?[A-Za-z_$][A-Za-z0-9_$]*$")
                        ? item
                        : item.Seek(n =>
                            n.Token != null &&
                            System.Text.RegularExpressions.Regex.IsMatch(
                                n.Token.Value,
                                @"^\*?[A-Za-z_$][A-Za-z0-9_$]*$"));

                    if (nameNode == null || nameNode.Token == null)
                        continue;

                    var parameter = new Dictionary<string, object> { ["name"] = nameNode.Token.Value.TrimStart('*') };
                    var assignment = item.Seek(n => n.Token != null && n.Token.Is("="));
                    var tkn = assignment?.LastProcedureLeaf?.Token;
                    if (tkn != null)
                    {
                        if (tkn.Is(TokenType.StringData))
                            parameter["default"] = tkn.Value.Trim('"', '\'');
                        else if (bool.TryParse(tkn.Value, out var booleanValue))
                            parameter["default"] = booleanValue;
                        else if (tkn.Value == "null")
                            parameter["default"] = null;
                        else if (double.TryParse(tkn.Value, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var numberValue))
                            parameter["default"] = numberValue;
                        else
                            parameter["default"] = tkn.Value;
                    }
                    parameters.Add(parameter);
                }
            }
            return new Dictionary<string, object>
            {
                ["name"] = name,
                ["parameters"] = parameters
            };
        }
        private Keywords FindHierarchicalKeyword(Keywords keyword, string name, bool ignoreCase, NodeWalker walker, ref int consumed)
        {
            if (keyword == null || string.IsNullOrWhiteSpace(name)) return null;

            var names = (ignoreCase ? name.ToLower() : name).Split(new[] { '.', ' ' }, System.StringSplitOptions.RemoveEmptyEntries).ToList();
            int c = walker.Index;
            Keywords current = keyword.Get(names.ToArray());
            if (consumed < 0) consumed = names.Count - 1;
            if (current != null && names.Count <= 1) // Continue if it is commands
                while (walker.ProcedureFront?.Is(TokenType.Keyword, TokenType.ConcatenatorSymbol) == true)
                {
                    names.AddRange((ignoreCase ? walker.WalkProcedure().Token.Value.ToLower() : walker.WalkProcedure().Token.Value).Split(new[] { '.' }, System.StringSplitOptions.RemoveEmptyEntries));
                    var m = keyword.Get(names.ToArray());
                    var next = walker.ProcedureFront;
                    if (next?.Is(EqualSigns) == true)
                    {
                        current = null;
                        break;
                    }
                    if (m == null || (next?.Is(":") == true && Inwrap()))
                    {
                        walker.MoveProcedure(-1);
                        break;
                    }
                    else current = m;
                }
            if (current != null)
            {
                int d = current.Depth();
                var k = current.FirstLeaf();
                if (d > consumed && k != null)
                {
                    consumed = d;
                    var l = k.LastLeaf();
                    k.Type = l.Type;
                    k.Locality = l.Locality;
                    return k;
                }
            }
            walker.Index = c;
            return null;
        }
     
        protected override Node AssembleCommentNode(Node node, NodeWalker walker)
        {
            var type = node.Token.Value.Contains("\n") ? NodeType.Region | NodeType.Line :
                (node.Token.Value.StartsWith("/*") ? NodeType.Chunk : NodeType.Line);
            if (node.Token.Value.StartsWith("//") || Engine.IsFlag(walker.Front))
                return node.Update(node.Type | type);
            return new Node(new Token(TokenType.Unknown), type, node, NormalCompactAssembleNode(walker));
        }
        protected override Node AssemblePrefixNode(Node node, NodeWalker walker)
        {
            if (walker.ProcedureFront?.Is(":") == true)
                return new Node(node.Token.Update(TokenType.IdentifierKeyword), NodeType.DefineStructure);
            return base.AssemblePrefixNode(node, walker);
        }
        protected override Node AssembleStartNode(Node node, NodeWalker walker)
        {
            var next = walker.ProcedureFront;
            var next2 = walker.ProcedureAfter;
            if (next?.Is(":") == true)
                return new Node(node.Token.Update(TokenType.IdentifierKeyword), NodeType.DefineStructure);
            switch (node.Token.Value.ToLower())
            {
                case "insert":
                    node.Token.Update(TokenType.FunctionKeyword, "Insert.insert");
                    return node.Update(NodeType.CallStructure).Add(AssembleMutationArguments(walker));
                case "delete":
                    // The parser marks native JavaScript DELETE as Keyword;
                    // only a Start token is the DEAL mutation instruction.
                    if (node.Token.Is(TokenType.Keyword))
                        return base.AssembleStartNode(node, walker);
                    node.Token.Update(TokenType.FunctionKeyword, "Delete.delete");
                    return node.Update(NodeType.CallStructure).Add(AssembleMutationArguments(walker));
                case "update":
                    node.Token.Update(TokenType.FunctionKeyword, "Update.update");
                    return node.Update(NodeType.CallStructure).Add(AssembleMutationArguments(walker));
                case "select":
                    if (next == null) return new Node();
                    if (next.Is(TokenType.Keyword) && Engine.GetFunctionCommand("Select", next.Token.Value.ToLowerInvariant()) != null)
                    {
                        string extension = walker.WalkProcedure().Token.Value;
                        node.Token.Update(TokenType.FunctionKeyword, "Select." + extension);
                        next = walker.ProcedureFront;
                        var extensionArguments = next?.Is("(") == true
                            ? AssembleNode(walker)
                            : Engine.CreatePackNode(NormalSequenceAssembleNode(walker));
                        return node.Update(NodeType.CallStructure).Add(extensionArguments);
                    }
                    node.Token.Update(TokenType.FunctionKeyword, "Select.select");
                    var selectArguments = next.Is("(")
                        ? AssembleNode(walker)
                        : AssembleSelectArguments(walker);
                    return node.Update(NodeType.CallStructure).Add(PrepareSelectArguments(selectArguments));

                case "collect":
                    if (next == null) return new Node();
                    node.Token.Update(TokenType.FunctionKeyword, "Select.collect");
                    var collectArguments = next.Is("(")
                        ? AssembleNode(walker)
                        : Engine.CreatePackNode(NormalSequenceAssembleNode(walker));
                    return node.Update(NodeType.CallStructure).Add(collectArguments);

                case "will":
                    node.Token.Update(TokenType.FunctionKeyword, "new Promise");
                    if (next == null) return new Node();
                    MoveToStartProcedure(ref walker);
                    next = walker.ProcedureFront;
                    next2 = walker.ProcedureAfter;
                    if (next == null) return new Node();
                    if (next.Is("("))
                        return node.Update(NodeType.CallStructure).Add(AssembleNode(walker));
                    else if (next.Is(TokenType.Keyword) && (Engine.IsDelimiters(next2) || Engine.IsComplementors(next2) || Engine.IsOrganizers(next2)))
                        return node.Update(NodeType.CallStructure).Add(Engine.CreatePackNode(NormalCompactAssembleNode(walker)));
                    else
                    {
                        var child = NormalCompactAssembleNode(walker);
                        if (child != null)
                            if (child.Is(NodeType.BlockStructure)) child = Engine.CreateCallableNode(child, Engine.CreateNode("resolve, reject", NodeType.Chunk));
                            else if (!child.Is(NodeType.CallStructure) || child.Count > 0)
                                child = Engine.CreateCallableNode(
                                    child.Value.ToLower().Contains("resolve") ||
                                    child.Value.ToLower().Contains("reject") ?
                                        child :
                                        Engine.CreateCallNode("resolve", child),
                                        Engine.CreateNode("resolve, reject", NodeType.Chunk)
                                );
                        return node.Update(NodeType.CallStructure).Add(child);
                    }
            }
            return base.AssembleStartNode(node, walker);
        }
        private Node AssembleSelectProjection(NodeWalker walker)
        {
            Node projection;
            bool previous = IsSelectProjection;
            IsSelectProjection = true;
            try
            {
                // Keep SELECT's AS syntax out of the general expression alias
                // assembler. SELECT needs a field mapping, not a callable block.
                projection = NormalCompactAssembleNode(walker);
            }
            finally
            {
                IsSelectProjection = previous;
            }

            if (walker.ProcedureFront?.Is("as") != true)
                return projection;

            walker.WalkProcedure();
            var alias = walker.WalkProcedure();
            if (alias?.Token == null)
                return projection;

            var aliasNode = Engine.CreateNode(
                Newtonsoft.Json.JsonConvert.ToString(alias.Token.Value),
                TokenType.StringData
            );

            // A plain identifier on the right side of AS is a source property,
            // just like a bare identifier without an alias. Preserve expressions,
            // quoted selectors, arrays, and object mappings as assembled.
            if (projection != null && projection.Count == 0 &&
                projection.Token != null &&
                projection.Token.Is(TokenType.Keyword, TokenType.IdentifierKeyword) &&
                System.Text.RegularExpressions.Regex.IsMatch(
                    projection.Token.Value, @"^[A-Za-z_$][A-Za-z0-9_$]*$"))
            {
                projection.Update(
                    TokenType.StringData,
                    Newtonsoft.Json.JsonConvert.ToString(projection.Token.Value),
                    NodeType.Chunk
                );
            }

            return Engine.CreatePairBlockNode(aliasNode, projection);
        }
        private Node AssembleSelectArguments(NodeWalker walker)
        {
            var arguments = new List<Node>();
            bool hasFrom = false;
            bool hasArgument = false;
            void AddArgument(Node argument)
            {
                if (argument == null || argument.IsEmpty()) return;
                if (hasArgument)
                    arguments.Add(Engine.CreateNode(",", NodeType.Depend, TokenType.DelimiterSymbol));
                arguments.Add(argument);
                hasArgument = true;
            }

            // Parse the projection list up to BY (the normalized FROM alias),
            // handling SELECT aliases as explicit { key, value } mappings.
            while (!walker.IsEnded)
            {
                var next = walker.ProcedureFront;
                if (next == null || Engine.IsFinalizers(next) || Engine.IsOrganizers(next))
                    break;
                if (next.Is("by"))
                {
                    walker.WalkProcedure();
                    hasFrom = true;
                    break;
                }

                AddArgument(AssembleSelectProjection(walker));

                next = walker.ProcedureFront;
                if (next?.Is("by") == true)
                {
                    walker.WalkProcedure();
                    hasFrom = true;
                    break;
                }
                if (next != null && Engine.IsDelimiters(next))
                {
                    walker.WalkProcedure();
                    continue;
                }
                break;
            }

            AddArgument(hasFrom ? NormalCompactAssembleNode(walker) : null);
            return Engine.CreatePackNode(arguments.ToArray());
        }
        private Node AssembleWherePredicate(NodeWalker walker)
        {
            MoveToStartProcedure(ref walker);
            var conditions = TrimmedSequenceAssembleNode(walker);
            var argument = Engine.CreateNode(MainArgumentName, TokenType.IdentifierKeyword);
            if (conditions.Is(NodeType.Append))
                return Engine.CreateCallableNode(argument.Clone().Add(conditions));

            Node qualifyCondition(Node key, string prefix)
            {
                if (key == null || key.IsEmpty())
                    return Engine.CreateNode(prefix, TokenType.IdentifierKeyword);
                if (key.Is(TokenType.IdentifierKeyword) && !key.Is("this", "self", "parent", prefix))
                    key.Update(prefix + "." + key.Value);
                if (key.Count > 0)
                    for (int i = 0; i < key.Count; i++)
                        key.Children[i] = qualifyCondition(key.Children[i], prefix);
                return key;
            }
            return Engine.CreateCallableNode(qualifyCondition(conditions, argument.Token.Value));
        }

        private Node AssembleMutationArguments(NodeWalker walker)
        {
            var arguments = new List<Node>();
            bool hasArgument = false;
            void AddArgument(Node argument)
            {
                if (argument == null || argument.IsEmpty()) return;
                if (hasArgument)
                    arguments.Add(Engine.CreateNode(",", NodeType.Depend, TokenType.DelimiterSymbol));
                arguments.Add(argument);
                hasArgument = true;
            }

            // Keep this context active throughout recursive assembly. CompactAssembleNodes
            // may consume a suffix after the first argument's AssembleNode call returns.
            var previousMutationArguments = IsMutationArguments;
            IsMutationArguments = true;
            try
            {
                while (!walker.IsEnded)
                {
                    var next = walker.ProcedureFront;
                    if (next == null || Engine.IsFinalizers(next) || Engine.IsOrganizers(next))
                        break;
                    if (next.Is("where"))
                    {
                        walker.WalkProcedure();
                        AddArgument(AssembleWherePredicate(walker));
                        break;
                    }
                    if (Engine.IsDelimiters(next))
                    {
                        walker.WalkProcedure();
                        continue;
                    }
                    AddArgument(AssembleNode(walker));
                    next = walker.ProcedureFront;
                    if (next?.Is("where") == true)
                        continue;
                    if (next != null && Engine.IsDelimiters(next))
                    {
                        walker.WalkProcedure();
                        continue;
                    }
                    break;
                }
            }
            finally
            {
                IsMutationArguments = previousMutationArguments;
            }
            return Engine.CreatePackNode(arguments.ToArray());
        }

        private Node PrepareSelectArguments(Node arguments)
        {
            if (arguments == null) return arguments;

            var sequence = arguments;
            if (sequence.Count == 1
                && sequence.Children[0]?.Token?.IsEmpty() == true
                && sequence.Children[0].Count > 0)
                sequence = sequence.Children[0];

            var items = sequence.Children.Where(item => item != null && !item.Is(TokenType.DelimiterSymbol)).ToList();
            if (items.Count < 2) return arguments;

            // Every argument except the final BY source is a projection.
            // Bare identifiers are field names; quoted and structured selectors
            // retain the behavior provided by deal/select.
            for (int i = 0; i < items.Count - 1; i++)
            {
                var item = items[i];
                if (item.Token == null || item.Count > 0) continue;

                if (item.Token.Value == "*")
                    item.Update(TokenType.StringData, "\"*\"", NodeType.Chunk);
                else if (item.Token.Is(TokenType.Keyword, TokenType.IdentifierKeyword)
                    && System.Text.RegularExpressions.Regex.IsMatch(item.Token.Value, @"^[A-Za-z_$][A-Za-z0-9_$]*$"))
                    item.Update(TokenType.StringData, Newtonsoft.Json.JsonConvert.ToString(item.Token.Value), NodeType.Chunk);
            }

            return arguments;
        }

        protected override Node AssembleMiddleNode(Node node, NodeWalker walker)
        {
            if (walker.ProcedureFront?.Is(":") == true)
                return new Node(node.Token.Update(TokenType.IdentifierKeyword), NodeType.DefineStructure);
            return base.AssembleMiddleNode(node, walker);
        }
        protected override Node AssembleEndNode(Node node, NodeWalker walker)
        {
            if (walker.ProcedureFront?.Is(":") == true)
                return new Node(node.Token.Update(TokenType.IdentifierKeyword), NodeType.DefineStructure);
            return base.AssembleEndNode(node, walker);
        }
        protected override Node AssembleSuffixNode(Node node, NodeWalker walker)
        {
            var before = walker.ProcedureBefore;
            var next = walker.ProcedureFront;
            var next2 = walker.ProcedureAfter;
            string dot = before == null || before.Token.Value != "." ? "." : null;
            if (
                before != null &&
                (
                    (
                        !before.Is(TokenType.Start | TokenType.Scope)
                    )
                    &&
                    (
                        next == null ||
                        !next.Is(AssignSigns) &&
                        !next.Is(TokenType.ConcatenatorSymbol)
                    )
                )
            )
                switch (node.Token.Value.ToLower())
                {
                    case "then":
                    case "otherwise":
                    case "anyway":
                        if (node.Token.Is("otherwise"))
                            node.Token.Update(TokenType.FunctionKeyword, $"{dot}catch");
                        else if (node.Token.Is("anyway"))
                            node.Token.Update(TokenType.FunctionKeyword, $"{dot}finally");
                        else if (NodesStack.ElementAtOrDefault(1)?.Is("if", "for", "while", "switch", "function", "command", "def") == true)
                            return TrimmedCompactAssembleNode(walker.Move(1));
                        else node.Token.Update(TokenType.FunctionKeyword, $"{dot}then");
                        if (next == null) return new Node();
                        if (Engine.IsDelimiters(next) || next.Is(BreakSigns))
                        {
                            walker.Walk();
                            next = walker.ProcedureFront;
                            next2 = walker.ProcedureAfter;
                        }
                        if (next == null) return new Node();
                        if (next.Is("("))
                            return node.Update(NodeType.CallStructure).Add(AssembleNode(walker));
                        else if (next.Is(TokenType.Keyword) && (next2 == null || Engine.IsSeparators(next2) || Engine.IsComplementors(next2) || Engine.IsFinalizers(next2) || Engine.IsOrganizers(next2)))
                            return node.Update(NodeType.CallStructure).Add(Engine.CreatePackNode(NormalCompactAssembleNode(walker)));
                        else
                        {
                            var child = NormalCompactAssembleNode(walker);
                            if (child != null)
                                if (child.Is(NodeType.BlockStructure))
                                    child = Engine.CreateCallableNode(child);
                                else if (!child.Is(NodeType.CallStructure) || child.Count > 0)
                                    child = Engine.CreateCallableNode(Engine.CreateBlockNode(Engine.CreateLineNode(child)));
                            return node.Update(NodeType.CallStructure).Add(child);
                        }
                    // Example: [{a:2,b:22,c:230},{a:1,b:23,c:301}, {a:1,b:21, c:130}] where a is 1
                    // Example: [7,5,1,3,6,5,9,1] where > 5
                    case "where":
                        if (IsMutationArguments)
                        {
                            // Leave the mutation WHERE clause for AssembleMutationArguments.
                            walker.MoveProcedure(-1);
                            return new Node();
                        }
                        if (NodesStack.Any(parent => parent?.Is("function") == true))
                            return node;
                        return Engine.CreateCallFunctionNode($"{dot}filter", AssembleWherePredicate(walker));
                    // Example: [7,5,1,3,6,5,9,1] distinct
                    // Example: [{a:2,b:22},{a:1,b:23},{a:1,b:21}] distinct by a, b
                    case "distinct":
                        bool hasDistinctKeys = walker.ProcedureFront?.Is("by") == true;
                        var distinctItems = new List<Node>();
                        if (hasDistinctKeys)
                        {
                            MoveToStartProcedure(ref walker);
                            if (walker.ProcedureFront?.Is("by") == true)
                                walker.WalkProcedure();

                            while (!walker.IsEnded)
                            {
                                var key = NormalCompactAssembleNode(walker);
                                if (key != null && !key.IsEmpty())
                                    distinctItems.Add(key);

                                var nextKey = walker.ProcedureFront;
                                if (nextKey != null && Engine.IsDelimiters(nextKey))
                                {
                                    walker.WalkProcedure();
                                    continue;
                                }
                                break;
                            }
                        }

                        string DistinctKeyAccess(Node key, string prefix)
                        {
                            if (key == null || key.IsEmpty()) return prefix;
                            if (key.Token != null && !string.IsNullOrEmpty(key.Token.Value) && key.Count == 0)
                            {
                                if (key.Is(TokenType.StringData))
                                    return $"{prefix}[{Newtonsoft.Json.JsonConvert.ToString(key.Token.Value)}]";
                                if (key.Is(TokenType.NumberData))
                                    return $"{prefix}[{key.Token.Value}]";
                                return $"{prefix}.{key.Token.Value}";
                            }

                            var parts = new List<string>();
                            if (!string.IsNullOrEmpty(key.Token?.Value)) parts.Add(key.Token.Value);
                            parts.AddRange(key.Children.Select(child => child.Token?.Value ?? child.ToString()));
                            return parts.Count <= 0
                                ? prefix
                                : $"{prefix}.{string.Join("", parts.Where(part => !string.IsNullOrEmpty(part)))}";
                        }

                        var distinctComparisons = distinctItems.Select(key =>
                            DistinctKeyAccess(key, "item") + " === " + DistinctKeyAccess(key, MainArgumentName));
                        var distinctCondition = distinctItems.Count <= 0
                            ? $"arguments[2].indexOf({MainArgumentName}) === arguments[1]"
                            : $"arguments[2].findIndex(item => {string.Join(" && ", distinctComparisons)}) === arguments[1]";

                        node.Token.Update(TokenType.FunctionKeyword, $"{dot}filter");
                        return node.Update(NodeType.CallStructure).Add(
                            Engine.CreatePackNode(
                                Engine.CreateCallableNode(
                                    Engine.CreateProceduresNode("", Engine.CreateNode(distinctCondition))
                                )
                            )
                        );

                    // Example: [{a:2,b:22,c:230},{a:1,b:23,c:301}, {a:1,b:21, c:130}, {a:11,b:254, c:132}] offset 1, 2 // To get two result from the 1st offset
                    case "offset":
                        MoveToStartProcedure(ref walker);
                        node.Token.Update(TokenType.FunctionKeyword, $"{dot}.slice");
                        var noffset = TrimmedSequenceAssembleNode(walker);
                        return node.Update(NodeType.CallStructure).Add(
                            Engine.CreatePackNode(
                                noffset.Count > 1 ? noffset.Children.Concat(new Node[] { Engine.CreateNode("+", noffset.Children.First()) }).ToArray() : new[] { noffset }
                            )
                        );

                    // Example: [{a:2,b:22,c:230},{a:1,b:23,c:301}, {a:1,b:21, c:130}, {a:11,b:254, c:132}] limit 2, 1 // To get two result from the 1st offset
                    case "limit":
                        MoveToStartProcedure(ref walker);
                        node.Token.Update(TokenType.FunctionKeyword, $"{dot}slice");
                        var nlimit = TrimmedSequenceAssembleNode(walker);
                        return node.Update(NodeType.CallStructure).Add(
                            Engine.CreatePackNode(
                                nlimit.Count > 1 ? nlimit.Children.Reverse().Concat(new Node[]{Engine.CreateNode("+", nlimit.Children.Last()) }).ToArray() : new[] { Engine.CreateNode("0", NodeType.Chunk, TokenType.NumberData), Engine.CreateNode(",", NodeType.Append, TokenType.DelimiterSymbol), nlimit }
                            )
                        );
                    // Example: [{a:2,b:22,c:230},{a:1,b:23,c:301}, {a:1,b:21, c:130}]  order by a, b
                    case "order":
                        MoveToStartProcedure(ref walker);
                        var norders = TrimmedSequenceAssembleNode(walker);
                        var orderItems = norders.Is(NodeType.BlockStructure) || (norders.Token.IsEmpty() && norders.Count > 0) ?
                            norders.Children.Where(c => !c.Is(TokenType.Symbol)) :
                            new List<Node> { norders };
                        var childrenOrder = new List<Node>();

                        string KeyAccess(Node key, string prefix, out bool desc)
                        {
                            desc = false;
                            if (key == null) return $"`${{{prefix}}}`";
                            if (key.Token != null && !string.IsNullOrEmpty(key.Token.Value) && key.Count == 0)
                            {
                                if ((desc = key.Token.Is("des", "desc", "descending")) || key.Token.Is("asc", "ascending"))
                                    return $"`${{{prefix}}}`";
                                if (key.Is(TokenType.Data)) return $"`${{{prefix + "[" + key.Token.Value + "]"}}}`";
                                else return $"`${{{prefix + "." + key.Token.Value}}}`";
                            }
                            // fallback: join child token values by dot
                            var parts = new List<string>();
                            if (!string.IsNullOrEmpty(key.Token?.Value)) parts.Add(key.Token.Value);
                            parts.AddRange(key.Children.Select(c => c.Token?.Value ?? c.ToString("")));
                            var last = (parts.LastOrDefault() ?? "").ToLower();
                            if ((desc = new string[] { "des", "desc", "descending" }.Contains(last)) || new string[] { "asc", "ascending" }.Contains(last))
                                parts.RemoveAt(parts.Count - 1);
                            if((parts.LastOrDefault() ?? "") == ".")
                                parts.RemoveAt(parts.Count - 1);
                            if (parts.Count <= 0) return $"`${{{prefix}}}`";
                            return $"`${{{$"{prefix}." + string.Join("", parts.Where(p => !string.IsNullOrEmpty(p)))}}}`";
                        }

                        var otherArgs = ", undefined, { numeric: true, sensitivity: 'base' }";
                        // Apply stable sorts from the least significant key to the primary key.
                        foreach (var item in orderItems.Reverse())
                        {
                            var keyExprA = KeyAccess(item, MainArgumentName, out bool desc);
                            var keyExprB = KeyAccess(item, AlternativeArgumentName, out desc);
                            var comparatorNode = Engine.CreateNode($"function () {{ return {(desc ? keyExprB : keyExprA)}.localeCompare({(desc ? keyExprA : keyExprB)}{otherArgs}); }}", NodeType.Chunk, TokenType.Unknown);
                            childrenOrder.Add(Engine.CreateCallFunctionNode($"{dot}sort", comparatorNode));
                        }

                        return Engine.CreateNode(childrenOrder.Count > 0 ? "" : $"{dot}sort(function () {{ return ({MainArgumentName}+'').localeCompare({AlternativeArgumentName}+''{otherArgs}); }})", NodeType.Line, TokenType.Unknown, childrenOrder.ToArray());
                }

            // Built-in suffix instructions (notably DISTINCT BY and ORDER BY)
            // must consume their own BY grammar before generic invocation syntax.
            if (next?.Is("by") == true && !IsInsideCallArguments(walker))
                return AssembleByInvocation(node, walker, GetMemberReceiverName(node, walker));

            return base.AssembleSuffixNode(node, walker);
        }
      
        private NodeWalker MoveToStartProcedure(ref NodeWalker walker)
        {
            if (!walker.IsEnded)
            {
                walker.Move(n => !n.Is(BreakSigns) && !n.Is(TokenType.DelimiterSymbol, TokenType.TerminatorSymbol));
                walker.Move(-1);
            }
            return walker;
        }
        public virtual NodeWalker TrimSeparators(NodeWalker walker)
        {
            return walker?.Front?.Is(TokenType.DelimiterSymbol, TokenType.TerminatorSymbol) == true ? walker.MoveProcedure() : walker;
        }
        public virtual bool Inwrap() => NodesStack.Skip(1).FirstOrDefault(n => n.Token.Type == TokenType.Statement || n.Is(TokenType.Scope, TokenType.ObjectData, TokenType.Symbol))?.Is(TokenType.Scope, TokenType.DelimiterSymbol, TokenType.ObjectData) == true;
    }
}
