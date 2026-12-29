using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using MiMFa.Engine.Model;
using MiMFa.Engine.Walker;

namespace MiMFa.Engine.DEAL.JS
{
    /// <summary>JavaScript token-to-independent-node parser.</summary>
    public class Parser : MiMFa.Engine.JavaScript.Parser
    {
        public new Engine Engine { get; set; }

        public override bool Initialize(MiMFa.Engine.Engine engine)
        {
            if (engine != null) base.Initialize(Engine = engine as Engine);
            return true;
        }

        public override List<Node> ExtractKeywordToken(Token token, TokenWalker walker, bool flexible = false)
        {
            // Command roots are registered separately from ordinary JavaScript
            // keywords. Recognize them even when the next word is separated by
            // whitespace (for example: "make StRing").
            var keywords = base.ExtractKeywordToken(token, walker, flexible);
            if (keywords.Count > 0) return keywords;
            var before = walker.Peek(-2);
            if (Engine != null &&
                (
                    (
                        !flexible && before != null && (
                            before.Is(TokenType.IdentifierKeyword, TokenType.NamespaceKeyword) ||
                            Engine.GetKeyword(before.Value) != null ||
                            Engine.HasCommand(before.Value)
                        )
                    ) || 
                    Engine.GetKeyword(token.Value) != null ||
                    Engine.HasCommand(token.Value)
                ))
                return ParseKeywordToken(token.Update(TokenType.Keyword), walker).ToList();

            return keywords;
        }

        protected override IEnumerable<Node> ParseStatementToken(Token token, TokenWalker walker)
        {
            List<Node> keywords;
            var next = walker.PeekProcedure();
            var lv = token.Value.ToLower();
            switch (lv)
            {
                case "#":
                case "##":
                case "###":
                case "####":
                case "#####":
                case "######":
                    keywords = ExtractKeywordToken(token, walker, true);
                    if (keywords.Count > 0)
                    {
                        foreach (var item in keywords)
                            yield return item;
                        yield break;
                    }
                    yield return new Node(token, NodeType.DefineStructure | NodeType.Prepend | NodeType.Line);
                    yield break;

                // A JavaScript function declaration is syntax, not a registered DEAL keyword.
                // Handle it before ExtractKeywordToken can reinterpret it as a callable name.
                case "function":
                    yield return new Node(token, NodeType.DefineStructure | NodeType.Prepend | NodeType.Line);
                    yield break;

                case "command":
                case "def":
                    keywords = ExtractKeywordToken(token, walker, true);
                    if (keywords.Count > 0)
                    {
                        foreach (var item in keywords)
                            yield return item;
                        yield break;
                    }
                    yield return new Node(token, NodeType.DefineStructure | NodeType.Prepend | NodeType.Line);
                    yield break;

                case "async":
                    keywords = ExtractKeywordToken(token, walker, true);
                    if (keywords.Count > 0)
                    {
                        foreach (var item in keywords)
                            yield return item;
                        yield break;
                    }
                    if(next.Is("function", "command")) yield return new Node(walker.WalkProcedure(), NodeType.DefineStructure | NodeType.Prepend | NodeType.Line);
                    yield return new Node(token, NodeType.DefineStructure | NodeType.Prepend);
                    yield break;

                case "consider":
                    keywords = ExtractKeywordToken(token, walker, true);
                    if (keywords.Count > 0)
                    {
                        foreach (var item in keywords)
                            yield return item;
                        yield break;
                    }
                    yield return new Node(token, NodeType.DefineStructure | NodeType.Prepend | NodeType.Line);
                    yield break;

                case "do":
                case "begin":
                case "doing":
                    if (token.Is("do") && next?.Is("{") == true) break;
                    keywords = ExtractKeywordToken(token, walker, true);
                    if (keywords.Count > 0)
                    {
                        foreach (var item in keywords)
                            yield return item;
                        yield break;
                    }
                    yield return new Node(token, NodeType.BlockStructure | NodeType.Region | NodeType.Line);
                    yield break;
                case "end":
                    keywords = ExtractKeywordToken(token, walker, true);
                    if (keywords.Count > 0)
                    {
                        foreach (var item in keywords)
                            yield return item;
                        yield break;
                    }
                    yield return new Node(token, NodeType.BlockStructure | NodeType.Line);
                    yield break;

                case "variable":
                case "constant":
                    keywords = ExtractKeywordToken(token, walker, false);
                    if (keywords.Count > 0)
                    {
                        foreach (var item in keywords)
                            yield return item;
                        yield break;
                    }
                    if(lv == "constant") token.Value = "const";
                    else token.Value = "var";
                    break;

                case "namespace":
                    yield return new Node(token, NodeType.DefineStructure | NodeType.Prepend | NodeType.Line);
                    yield break;

                case "private":
                case "protected":
                case "internal":
                case "public":
                    keywords = ExtractKeywordToken(token, walker, false);
                    if (keywords.Count > 0)
                    {
                        foreach (var item in keywords)
                            yield return item;
                        yield break;
                    }
                    yield return new Node(token, NodeType.DefineStructure | NodeType.Prepend);
                    yield break;
            }

            foreach (var node in base.ParseStatementToken(token, walker))
                yield return node;
        }
        protected override IEnumerable<Node> ParseSymbolToken(Token token, TokenWalker walker)
        {
            var before = walker.PeekProcedure(-2);
            var next = walker.PeekProcedure();
            var next2 = walker.PeekProcedure(1);

            switch (token.Value.ToLower())
            {
                case "be":
                    if (next?.Is("equals", "===") == true)
                    {
                        walker.MoveToProcedure(); return ParseSymbolToken(token.Clone(TokenType.Middle | TokenType.Symbol, "==="), walker);
                    }
                    else if (next?.Is("equal", "==", "=") == true)
                    {
                        walker.MoveToProcedure(); return ParseSymbolToken(token.Clone(TokenType.Middle | TokenType.Symbol, "=="), walker);
                    }
                    else if (next?.Is("lesser", "less", "<") == true)
                    {
                        if (next2?.Is("than") == true) walker.MoveToProcedure();
                        walker.MoveToProcedure(); return ParseSymbolToken(token.Clone(TokenType.Middle | TokenType.Symbol, "<"), walker);
                    }
                    else if (next?.Is("greater", "great", ">") == true)
                    {
                        if (next2?.Is("than") == true) walker.MoveToProcedure();
                        walker.MoveToProcedure(); return ParseSymbolToken(token.Clone(TokenType.Middle | TokenType.Symbol, ">"), walker);
                    }
                    else if (next?.Is(TokenType.StringData) == true && next?.Is("", "empty") == true)
                    {
                        walker.MoveToProcedure(); return ParseSymbolToken(token.Clone(TokenType.Symbol, " = \"\"", null), walker);
                    }
                    else return ParseSymbolToken(token.Clone(TokenType.Middle | TokenType.Symbol, "="), walker);

                case "is":
                    if (next?.Is("not") == true)
                    {
                        if (next2?.Is("equal", "equals", "be", "===") == true)
                        {
                            walker.MoveToProcedure(); walker.MoveToProcedure();
                            return ParseSymbolToken(token.Clone(TokenType.Middle | TokenType.Symbol, "!=="), walker);
                        }
                        else if (next2?.Is(TokenType.StringData) == true && next2?.Is("", "empty") == true)
                        {
                            walker.MoveToProcedure(); walker.MoveToProcedure();
                            return ParseSymbolToken(token.Clone(TokenType.Middle | TokenType.Symbol, "+ \"\" != \"\""), walker);
                        }
                        else if (next?.Is("==", "=") == true)
                        {
                            walker.MoveToProcedure(); walker.MoveToProcedure();
                            return ParseSymbolToken(token.Clone(TokenType.Middle | TokenType.Symbol, "!="), walker);
                        }
                        else
                        {
                            walker.MoveToProcedure();
                            return ParseSymbolToken(token.Clone(TokenType.Middle | TokenType.Symbol, "!="), walker);
                        }
                    }
                    else if (next?.Is("equals", "be", "===") == true)
                    {
                        walker.MoveToProcedure(); return ParseSymbolToken(token.Clone(TokenType.Middle | TokenType.Symbol, "==="), walker);
                    }
                    else if (next?.Is("equal", "==", "=") == true)
                    {
                        walker.MoveToProcedure(); return ParseSymbolToken(token.Clone(TokenType.Middle | TokenType.Symbol, "=="), walker);
                    }
                    else if (next?.Is("lesser", "less", "<") == true)
                    {
                        if (next2?.Is("than") == true) walker.MoveToProcedure();
                        walker.MoveToProcedure(); return ParseSymbolToken(token.Clone(TokenType.Middle | TokenType.Symbol, "<"), walker);
                    }
                    else if (next?.Is("greater", "great", ">") == true)
                    {
                        if (next2?.Is("than") == true) walker.MoveToProcedure();
                        walker.MoveToProcedure(); return ParseSymbolToken(token.Clone(TokenType.Middle | TokenType.Symbol, ">"), walker);
                    }
                    
                    else if (next?.Is("instance") == true && next2?.Is("of") == true) return ParseEndToken(token.Clone(TokenType.Middle | TokenType.Symbol, " instanceof "), walker.MoveToProcedure(2));
                    else if (next?.Is("instance") == true) return ParseEndToken(token.Clone(TokenType.Middle | TokenType.Symbol, " instanceof "), walker.MoveToProcedure());
                    
                    else if (next?.Is("nan") == true) return ParseEndToken(token.Clone(TokenType.End | TokenType.Symbol, " === NaN"), walker.MoveToProcedure());
                    else if (next?.Is("infinity") == true) return ParseEndToken(token.Clone(TokenType.End | TokenType.Symbol, " === Infinity"), walker.MoveToProcedure());
                    else if (next?.Is("-") == true && next2?.Is("infinity") == true) return ParseEndToken(token.Clone(TokenType.End | TokenType.Symbol, " === -Infinity"), walker.MoveToProcedure(2));
                    else if (next?.Is("null") == true) return ParseEndToken(token.Clone(TokenType.End | TokenType.Symbol, " === null"), walker.MoveToProcedure());
                    else if (next?.Is("", "empty") == true) 
                        if(before?.Is(TokenType.StringData) == true) return ParseSymbolToken(token.Clone(TokenType.Middle | TokenType.Symbol, " == \"\"", null), walker.MoveToProcedure());
                        else return ParseSymbolToken(token.Clone(TokenType.Middle | TokenType.Symbol, "+ \"\" == \"\"", null), walker.MoveToProcedure());

                    else return base.ParseSymbolToken(token.Clone(TokenType.Middle | TokenType.Symbol), walker);

                case "equal":
                    if (Engine.IsDelimiters(next))
                    {
                        walker.MoveToProcedure();
                        return ParseSymbolToken(token.Clone(TokenType.Middle | TokenType.Symbol, "=="), walker);
                    }
                    else if (next?.Is("lesser", "less", "<") == true)
                    {
                        if (next2?.Is("than") == true) walker.MoveToProcedure();
                        walker.MoveToProcedure(); return ParseSymbolToken(token.Clone(TokenType.Middle | TokenType.Symbol, "<="), walker);
                    }
                    else if (next?.Is("greater", "great", ">") == true)
                    {
                        if (next2?.Is("than") == true) walker.MoveToProcedure();
                        walker.MoveToProcedure(); return ParseSymbolToken(token.Clone(TokenType.Middle | TokenType.Symbol, ">="), walker);
                    }
                    else return ParseSymbolToken(token.Clone(TokenType.Middle | TokenType.Symbol, "=="), walker);
                case "equals":
                    if (Engine.IsDelimiters(next))
                    {
                        walker.MoveToProcedure();
                        return ParseSymbolToken(token.Clone(TokenType.Middle | TokenType.Symbol, "==="), walker);
                    }
                    else if (next?.Is("lesser", "less", "<") == true)
                    {
                        if (next2?.Is("than") == true) walker.MoveToProcedure();
                        walker.MoveToProcedure(); return ParseSymbolToken(token.Clone(TokenType.Middle | TokenType.Symbol, "<="), walker);
                    }
                    else if (next?.Is("greater", "great", ">") == true)
                    {
                        if (next2?.Is("than") == true) walker.MoveToProcedure();
                        walker.MoveToProcedure(); return ParseSymbolToken(token.Clone(TokenType.Middle | TokenType.Symbol, ">="), walker);
                    }
                    else return ParseSymbolToken(token.Clone(TokenType.Middle | TokenType.Symbol, "==="), walker);

                case "not":
                    if (next?.Is("equals", "===") == true)
                    {
                        walker.MoveToProcedure();
                        return ParseSymbolToken(token.Clone(TokenType.Middle | TokenType.Symbol, "!=="), walker);
                    }
                    else if(next?.Is("equal", "==", "=") == true)
                    {
                        walker.MoveToProcedure();
                        return ParseSymbolToken(token.Clone(TokenType.Middle | TokenType.Symbol, "!="), walker);
                    }
                    else if (next?.Is("be", "==", "=") == true)
                    {
                        walker.MoveToProcedure();
                        return ParseSymbolToken(token.Clone(TokenType.Middle | TokenType.Symbol, "!="), walker);
                    }
                    else if (next?.Is(TokenType.StringData) == true && next?.Is("", "empty") == true)
                    {
                        walker.MoveToProcedure();
                        return ParseSymbolToken(token.Clone(TokenType.Middle | TokenType.Symbol, "+ \"\" != \"\""), walker);
                    }
                    else return ParseSymbolToken(token.Clone(TokenType.Middle | TokenType.Symbol, "!"), walker);
                default:
                    break;
            }
           
            return base.ParseSymbolToken(token, walker);
        }
        protected override IEnumerable<Node> ParseStartToken(Token token, TokenWalker walker)
        {
            switch (token.Value.ToLower())
            {
                case "delete":
                    // "delete" has two distinct roles:
                    // 1. JavaScript's unary delete operator: delete object[key]
                    // 2. DEAL's collection instruction: delete all/one/any/by ...
                    // Keep the native operator as a prefix node. Treating it as a
                    // statement lets the assembler mistake its operand for a member
                    // of the word "delete" (for example, delete.this.current).
                    if (walker.Front?.Is(",", "by", "all", "one", "any") == true)
                    {
                        yield return new Node(token, NodeType.Prepend | NodeType.Line);
                        yield break;
                    }
                    token.Update(TokenType.Keyword);
                    yield return new Node(token, NodeType.Prepend | NodeType.Line);
                    yield break;
                case "insert":
                    if (walker.Front?.Is(",", "in", "by", "all", "one", "any") == true)
                    {
                        yield return new Node(token, NodeType.Prepend | NodeType.Line);
                        yield break;
                    }
                    token.Update(TokenType.Keyword);
                    foreach (var node in base.ParseKeywordToken(token, walker))
                        yield return node;
                    yield break;
                case "update":
                case "select":
                case "collect":
                    yield return new Node(token, NodeType.Prepend | NodeType.Line);
                    yield break;

                case "will":
                    yield return new Node(token, NodeType.Prepend | NodeType.Line);
                    yield break;
            }

            foreach (var node in base.ParseStartToken(token, walker))
                yield return node;
        }
        protected override IEnumerable<Node> ParseSuffixToken(Token token, TokenWalker walker)
        {
            List<Node> keywords = ExtractKeywordToken(token, walker, true);
            if (keywords.Count > 0)
            {
                foreach (var item in keywords)
                    yield return item;
                yield break;
            }
            switch (token.Value.ToLower())
            {
                case "then":
                case "otherwise":
                case "anyway":
                case "distinct":
                case "offset":
                case "limit":
                case "order":
                case "where":
                    yield return new Node(token, NodeType.CallStructure | NodeType.Line);
                    yield break;

                default:
                    break;
            }

            foreach (var node in base.ParseSuffixToken(token, walker))
                yield return node;
        }

    }
}