using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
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

        public int BreakSectionSwitch { get; set; } = 0;
        public int BreakSequenceSwitch { get; set; } = 0;
        public string MainArgumentName { get; set; } = "arguments.first";
        public string AlternativeArgumentName { get; set; } = "arguments.last";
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
            if (!Initialize(compiler)) return new Node[0];
            Assembled = new NodeWalker();
            while (!walker.IsEnded)
            {
                //Location = 0;
                Assembled.Add(SectionAssembleNode(walker));
            }
            return Assembled.Content;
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
                else if (walker.Current != null)
                {
                    var next = walker.Peek();
                    if (next != null && !Engine.IsFlag(next))
                        if (next.Is(NodeType.Append) && !Engine.IsSeparators(next))
                            foreach (var node in SectionAssembleNodes(walker))
                                yield return node;
                        else if (en.Current?.Is(TokenType.TerminatorSymbol) != true)
                        {
                            next = walker.PeekProcedure();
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
                else if (walker.Current != null)
                {
                    var next = walker.Peek();
                    if (next != null && !Engine.IsFlag(next))
                        if (next.Is(NodeType.Append) && !Engine.IsSeparators(next))
                            foreach (var node in SequenceAssembleNodes(walker))
                                yield return node;
                        else if (en.Current?.Is(TokenType.End, TokenType.TerminatorSymbol) != true)
                        {
                            next = walker.PeekProcedure();
                            var next2 = walker.PeekProcedure(1);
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
            if (!IsSelectProjection && walker.PeekProcedure()?.Is("as") == true)
                yield return Engine.CreatePairBlockNode(AssembleNode(walker.MoveProcedure()), latest);
            else yield return latest;
            if (IsSelectProjection && walker.PeekProcedure()?.Is("as") == true)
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
                    next = walker.PeekProcedure();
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
                                !Engine.IsSeparators(latest.LastLeaf) ||
                                (latest.LastLeaf.Parent != null && latest.LastLeaf.Ancestor(v => v.Is(NodeType.BlockStructure)) != null)
                            )
                        )
                            foreach (var node in CompactAssembleNodes(walker))
                                yield return node;
                        else if (
                            latest != null &&
                            (latest.Token.Is(TokenType.Keyword) || latest.Token.Is("[", "(")) &&
                            !latest.Is(NodeType.DefineStructure) &&
                            !Engine.IsSeparators(latest.LastLeaf.Token) &&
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

        protected override Node AssembleNode(NodeWalker walker)
        {
            return base.AssembleNode(walker);
        }

        protected override Node AssembleStatementNode(Node node, NodeWalker walker)
        {
            var before = walker.PeekProcedure(-2);
            var next = walker.PeekProcedure();
            var next2 = walker.PeekProcedure(1);

            var lname = node.Token.Value.ToLower();
            switch (lname)
            {
                case "#":
                case "##":
                case "###":
                case "####":
                case "#####":
                case "######":
                    var name = walker.Walk();
                    MoveToStartProcedure(ref walker);
                    Engine.SetActionCommand(name);
                    return Engine.CreateLineNode(Engine.CreateDefineIdentifierNode(name.Token.Value, null, "let")).Add(
                        Engine.CreateLineNode(
                            Engine.CreateCallNode(
                                Engine.CreatePackNode(
                                    Engine.CreateDefineIdentifierNode(name.Token.Value,
                                        Engine.CreateCallableNode(
                                            NormalSectionAssembleNode(walker)
                                        ), null
                                    )
                                )
                             ).Update(NodeType.Region | NodeType.Line)
                        )
                     );

                case "function":
                case "command":
                case "def":
                    node.Token.Value = "function";
                    while (next?.Is("*", "async") == true)
                    {
                        if(next?.Is("*") == true) node.Token.Value += walker.WalkProcedure().Value;
                        else if(next?.Is("async") == true) node.Token.Value = walker.WalkProcedure().Value + " " + node.Token.Value;
                        next = walker.PeekProcedure();
                    }
                    if (next?.Is("(") == true)
                        return node.Update(NodeType.DefineStructure | NodeType.Region | NodeType.Line | NodeType.Prepend).AddRange(
                            AssembleNode(walker),
                            walker.PeekProcedure()?.Is(AssignSigns) == true ?
                            Engine.CreateReturnedBlockNode(
                                NormalSectionAssembleNode(
                                    MoveToStartProcedure(ref walker)
                                )
                            ) : AssembleNode(walker)
                        );
                    if (next?.Is("{") == true)
                        return node.Update(NodeType.DefineStructure | NodeType.Region | NodeType.Line | NodeType.Prepend).AddRange(
                            Engine.CreatePackNode(),
                            walker.PeekProcedure()?.Is(AssignSigns) == true ?
                            Engine.CreateReturnedBlockNode(
                                NormalSectionAssembleNode(
                                    MoveToStartProcedure(ref walker)
                                )
                            ) : AssembleNode(walker)
                        );
                    var cname = walker.WalkProcedure();
                    next = walker.PeekProcedure();
                    while (next?.Is("*", "async") == true)
                    {
                        if (next?.Is("*") == true) node.Token.Value += walker.WalkProcedure().Value;
                        else if (next?.Is("async") == true) node.Token.Value = walker.WalkProcedure().Value + " " + node.Token.Value;
                        next = walker.PeekProcedure();
                    }
                    if (next?.Is("(") == true && !cname.Value.Contains("."))
                    {
                        var signature = AssembleNode(walker);
                        var metaData = CreateFunctionMetaData(cname.Token.Value, signature);
                        if (lname == "function") Engine?.Keywords.Set(cname.Update(cname.Token.Type | TokenType.FunctionKeyword), metaData);
                        else if (lname == "def") Engine?.Keywords.Set(cname.Update(cname.Token.Type | TokenType.IdentifierKeyword), metaData);
                        else Engine?.SetFunctionCommand(cname.Update(cname.Token.Type | TokenType.FunctionKeyword), metaData);
                        return node.Update(NodeType.DefineStructure | NodeType.Region | NodeType.Line | NodeType.Prepend).AddRange(
                            cname.Add(signature),
                            cname.Last.Count > 1 && walker.PeekProcedure()?.Is(AssignSigns) != true ? null :
                                    walker.PeekProcedure()?.Is(AssignSigns) == true ?
                                        Engine.CreateReturnedBlockNode(
                                            NormalSectionAssembleNode(
                                                    MoveToStartProcedure(ref walker)
                                            )
                                        ) :
                                        AssembleNode(walker)
                        );
                    }
                    else
                    {
                        if (lname == "function") Engine?.Keywords.Set(cname.Update(cname.Token.Type | TokenType.FunctionKeyword));
                        else if (lname == "def") Engine?.Keywords.Set(cname.Update(cname.Token.Type | TokenType.IdentifierKeyword));
                        else Engine?.SetDefinitionCommand(cname);
                        if (next?.Is(TokenType.Middle | TokenType.Symbol) == true) 
                            walker.Walk();
                    }
                    var m = NormalSectionAssembleNode(walker);
                    if (m.Count > 1 && !m.Is("function"))
                        if (m.Child(0).Is("(") && m.Child(1).Is("{"))
                            m = Engine.CreateNode(node.Token.Value, TokenType.Statement, NodeType.Region | NodeType.Line, m);
                        else if (m.Child(0).Is("(") && m.Child(1).Is(EqualSigns) && !m.Child(1).Child(0).Is("{"))
                        {
                            m.Children[1].Update(
                                "{",
                                TokenType.Scope,
                                NodeType.BlockStructure, 
                                Engine.CreateNode(
                                    node.Token.Value.EndsWith("*") ? "yield" : "return",
                                    TokenType.Statement,
                                    NodeType.Line,
                                    m.Children[1].Children.ToArray()
                                )
                            );
                            m = Engine.CreateNode(node.Token.Value, TokenType.Statement, NodeType.Region | NodeType.Line, m);
                        }
                    return Engine.CreateDefineIdentifierNode(cname.Token.Value, m, cname.Value.Contains(".")?"":"var");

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
                    while (walker.IsRunning && !walker.Current.Is("end"))
                    {
                        var n = NormalSectionAssembleNode(walker);
                        if (!n.Is(NodeType.None)) doChildren.Add(n);
                    }
                    if (walker.IsRunning && walker.Current.Is("end")) walker.Walk();
                    (Engine as Engine).Keywords.RemoveAll(Location);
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
                    if (TrimSeparators(walker).PeekProcedure()?.Is("else") == true)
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
                        if(onFalse == null) return node.Update(NodeType.ConditionStructure).AddRange(
                            cond, Engine.CreateLineNode(onTrue)
                        );
                        else return node.Update(NodeType.ConditionStructure).AddRange(
                            cond, Engine.CreateLineNode(onTrue), Engine.CreateLineNode(Engine.CreateNode("else", TokenType.Statement, NodeType.ConditionStructure, onFalse))
                         );
                    else return Engine.CreatePackNode(
                        cond.AddRange(Engine.CreateNode("?", TokenType.Symbol | TokenType.Middle, NodeType.Depend, Engine.TrimSeparators(onTrue), Engine.CreateNode(":", TokenType.Symbol | TokenType.Middle, NodeType.Depend, Engine.TrimSeparators(onFalse))))
                    );

                case "for":
                    if (next?.Is("(") == true) break;
                    MoveToStartProcedure(ref walker);
                    if (
                        walker.PeekProcedure(1)?.Is("of", "in") == true ||
                        walker.PeekProcedure(2)?.Is("of", "in") == true ||
                        walker.PeekProcedure(3)?.Is("of", "in") == true
                    )
                    {
                        if (walker.PeekProcedure().Is("var", "const", "let"))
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
                    next = walker.PeekProcedure();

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

                    Engine.Keywords.Set(nname);
                    return node.Update(TokenType.Statement, ntype).AddRange(
                            nname,
                            Engine.CreateNode("=", TokenType.Symbol, NodeType.Depend, NormalSectionAssembleNode(walker))
                        );

                case "try":
                    if (next?.Is("{") == true) break;
                    MoveToStartProcedure(ref walker);

                    var children = new List<Node>();
                    while (walker.Current != null && !walker.Current.Is("catch", "finally"))
                    {
                        var n = NormalSectionAssembleNode(walker);
                        if (!n.Is(NodeType.None)) children.Add(n);
                    }
                    return node.AddRange(Engine.CreateBlockNode(children.ToArray()), AssembleNode(walker));
                case "catch":
                    if (next?.Is("(", "{") == true) break;
                    MoveToStartProcedure(ref walker);
                    next = walker.PeekProcedure();
                    next2 = walker.PeekProcedure(1);
                    if (next?.Is(TokenType.Keyword) == true && Engine.IsDelimiters(next2))
                        return node.AddRange(
                                Engine.CreatePackNode(TrimmedCompactAssembleNode(walker)),
                                Engine.CreateBlockNode(NormalSectionAssembleNode(MoveToStartProcedure(ref walker))),
                                walker.PeekProcedure()?.Is("finally", "catch") == true ? AssembleNode(walker) : null);
                    else return node.AddRange(
                             (next.Is("(") ? new[] {
                                AssembleNode(walker),
                                Engine.CreateBlockNode(NormalSectionAssembleNode(walker)),
                                walker.PeekProcedure()?.Is("finally", "catch") == true ? AssembleNode(walker) : null
                             } : new[] {
                                Engine.CreateBlockNode(NormalSectionAssembleNode(walker)),
                                walker.PeekProcedure()?.Is("finally", "catch") == true ? AssembleNode(walker) : null}
                             )
                     );
                case "finally":
                    if (next?.Is("{") == true) break;
                    MoveToStartProcedure(ref walker);

                    return node.AddRange(
                        Engine.CreateBlockNode(NormalSectionAssembleNode(walker)),
                        walker.PeekProcedure()?.Is("finally", "catch") == true ? AssembleNode(walker) : null
                    );

                case "private":
                    var n1 = SectionAssembleNode(walker);
                    if (n1 == null) return node;
                    n1.AccessType |= AccessType.Private;
                    return node.Add(n1);
                case "protected":
                    var n2 = SectionAssembleNode(walker);
                    if (n2 == null) return node;
                    n2.AccessType |= AccessType.Protected;
                    return node.Add(n2);
                case "internal":
                    var n3 = SectionAssembleNode(walker);
                    if (n3 == null) return node;
                    n3.AccessType |= AccessType.Internal;
                    return node.Add(n3);
                case "public":
                    var n4 = SectionAssembleNode(walker);
                    if (n4 == null) return node;
                    n4.AccessType |= AccessType.Public;
                    return node.Add(n4);
            }

            return base.AssembleStatementNode(node, walker);
        }
        protected override Node AssembleSymbolNode(Node node, NodeWalker walker)
        {
            // FROM is kept distinct until the built-in SELECT parser consumes it.
            // Other instructions still receive the equivalent comma separator.
            if (node.Is("from") || node.Is("by"))
                return node.Update(TokenType.DelimiterSymbol, ",", NodeType.Append);

            var before = walker.PeekProcedure(-2);
            var next = walker.PeekProcedure();

            if (
                before?.Is(TokenType.Keyword) == true &&
                node.Is("=") &&
                !Engine.HasCommand(before.Token.Value)
            )
                Engine.Keywords.Set(before);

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
                !node.Is(BreakSigns) &&
                (Engine.IsSeparators(next) || Engine.IsComplementors(next) || Engine.IsMediators(next) || Engine.IsFinalizers(next) || Engine.IsOrganizers(next))
            )
                return node.Update(TokenType.StringData, Newtonsoft.Json.JsonConvert.ToString(node.Token.Value), NodeType.Chunk);
            else if (Engine.IsMediators(node) && (Engine.IsSeparators(next) || next?.Is(BreakSigns) == true))
                return AssembleSymbolNode(node, walker.MoveProcedure());
            else if (node.Is(":") && !Inwrap() && !(TernariesStack.Count > 0 && TernariesStack.First() == Location))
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
            var before = walker.PeekProcedure(-2);
            if (before?.Is("class", "interface", "enum", "implements", "extends", "static") == true)
                return node;

            var next = walker.PeekProcedure();
            if (next?.Is(":") == true && Inwrap())
                return node;

            bool isDetectable = before?.Is(TokenType.IdentifierKeyword, TokenType.NamespaceKeyword, TokenType.ConcatenatorSymbol) == true ||
                next?.Is(EqualSigns) == true;
            bool isDirect = node.Value.Contains(".");

            int commandLength = -1;
            var pfKeyword = isDetectable ? null : Engine.Keywords.Get(node.Token.Value, TokenType.FunctionKeyword);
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

            next = walker.PeekProcedure();
            var next2 = walker.PeekProcedure(1);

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

            if (isDetected)
            {
                if (isActionCommand)
                    if(next?.Is(TokenType.Keyword) == true)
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
                    var argumentsNode = next.Is("(")
                        ? AssembleNode(walker)
                        : Engine.CreatePackNode(NormalSequenceAssembleNode(walker));
                    var namedInvocation = CreateNamedInvocation(node, argumentsNode, before, walker.PeekProcedure(-1)?.Is(TokenType.ConcatenatorSymbol) == true);
                    if (namedInvocation != null) return namedInvocation;
                    return node.Update(NodeType.CallStructure).Add(argumentsNode);
                }
                else if (!isDirect && isBounded && isFunctionCommand)
                    return node.Add(Engine.CreatePackNode());
            }

            if (node.Is(TokenType.NamespaceKeyword))
                if (next?.Is(TokenType.ConcatenatorSymbol) == true || next?.Is(TokenType.Keyword) != true)
                    return node.Add(CompactAssembleNode(walker));
                else return node.Add(Engine.CreateDotNode(CompactAssembleNode(walker)));
            else if (node.Is(TokenType.FunctionKeyword))
            {
                if (next?.Is("(") == true)
                {
                    var argumentsNode = AssembleNode(walker);
                    if (walker.PeekProcedure()?.Is("{") == true)
                        return node.Add(argumentsNode).Update(NodeType.DefineStructure).Add(AssembleNode(walker));
                    var namedInvocation = CreateNamedInvocation(node, argumentsNode);
                    if (namedInvocation != null) return namedInvocation;
                    return node.Add(argumentsNode);
                }
                else if (before?.Is(TokenType.ConcatenatorSymbol) == true) return node;
                else if (next?.Is(TokenType.ConcatenatorSymbol) == true)
                    return node.Update(TokenType.NamespaceKeyword);
                else if (isBounded && next?.Is(TokenType.Symbol) != true && !isDirect)
                    return node.Add(Engine.CreatePackNode(TrimmedSequenceAssembleNode(walker)));
            }
            if (!node.Is("this") && isArgumentStart && !isBounded)
            {
                var argumentsNode = next.Is("(")
                    ? AssembleNode(walker)
                    : Engine.CreatePackNode(NormalSequenceAssembleNode(walker));
                var namedInvocation = CreateNamedInvocation(
                    node,
                    argumentsNode,
                    before,
                    walker.PeekProcedure(-1)?.Is(TokenType.ConcatenatorSymbol) == true
                );
                if (namedInvocation != null) return namedInvocation;
                return node.Update(TokenType.FunctionKeyword, NodeType.CallStructure).Add(argumentsNode);
            }
            else if (next?.Is(TokenType.Keyword) == true)
            {
                node.Update(TokenType.NamespaceKeyword, NodeType.CallStructure).AddRange(
                    Engine.IsComplementors(next) ? null : Engine.CreateDotNode(),
                    NormalCompactAssembleNode(walker)
                );
                if (
                    before?.Is(TokenType.NamespaceKeyword) == true &&
                    before?.Count < 1 &&
                    walker.Current?.Is(TokenType.Keyword) == true
                )
                    return base.AssembleKeywordNode(node, walker);
                else return node;
            }
            else if (Engine.IsDelimiters(next) && isDelimiterContinuation)
                return node.Update(NodeType.CallStructure);
            else return node.Update(node.Token.Type | TokenType.IdentifierKeyword, NodeType.CallStructure);
            //return base.AssembleKeywordNode(node, walker);
        }
        private Keywords FindHierarchicalKeyword(Keywords keyword, string name, bool ignoreCase, NodeWalker walker, ref int consumed)
        {
            if (keyword == null || string.IsNullOrWhiteSpace(name)) return null;

            var names = (ignoreCase?name.ToLower():name).Split(new[] { '.',' ' }, System.StringSplitOptions.RemoveEmptyEntries).ToList();
            int c = walker.Index;
            Keywords current = keyword.Get(names.ToArray());
            if (consumed < 0) consumed = names.Count - 1;
            if (current != null && names.Count <= 1) // Continue if it is commands
                while (walker.PeekProcedure()?.Is(TokenType.Keyword, TokenType.ConcatenatorSymbol) == true)
                {
                    names.AddRange((ignoreCase?walker.WalkProcedure().Token.Value.ToLower(): walker.WalkProcedure().Token.Value).Split(new[] { '.' }, System.StringSplitOptions.RemoveEmptyEntries));
                    var m = keyword.Get(names.ToArray());
                    var next = walker.PeekProcedure();
                    if(next?.Is(EqualSigns) == true)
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
            if (node.Token.Value.StartsWith("//") || Engine.IsFlag(walker.Current))
                return node.Update(node.Type | type);
            return new Node(new Token(TokenType.Unknown), type, node, NormalCompactAssembleNode(walker));
        }
        protected override Node AssemblePrefixNode(Node node, NodeWalker walker)
        {
            if (walker.PeekProcedure()?.Is(":") == true)
                return new Node(node.Token.Update(TokenType.IdentifierKeyword), NodeType.DefineStructure);
            return base.AssemblePrefixNode(node, walker);
        }
        protected override Node AssembleStartNode(Node node, NodeWalker walker)
        {
            var next = walker.PeekProcedure();
            var next2 = walker.PeekProcedure(1);
            if (next?.Is(":") == true)
                return new Node(node.Token.Update(TokenType.IdentifierKeyword), NodeType.DefineStructure);
            switch (node.Token.Value.ToLower())
            {
                case "select":
                    if (next == null) return new Node();
                    if (next.Is(TokenType.Keyword) && Engine.GetFunctionCommand("select", next.Token.Value.ToLowerInvariant()) != null)
                    {
                        string extension = walker.WalkProcedure().Token.Value;
                        node.Token.Update(TokenType.FunctionKeyword, "select." + extension);
                        next = walker.PeekProcedure();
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
                    next = walker.PeekProcedure();
                    next2 = walker.PeekProcedure(1);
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
                                        Engine.CreateCallFunctionNode("resolve", child),
                                        Engine.CreateNode("resolve, reject", NodeType.Chunk)
                                );
                        return node.Update(NodeType.CallStructure).Add(child);
                    }
            }
            return base.AssembleStartNode(node, walker);
        }
        protected override Node AssembleMiddleNode(Node node, NodeWalker walker)
        {
            if (walker.PeekProcedure()?.Is(":") == true)
                return new Node(node.Token.Update(TokenType.IdentifierKeyword), NodeType.DefineStructure);
            return base.AssembleMiddleNode(node, walker);
        }
        protected override Node AssembleEndNode(Node node, NodeWalker walker)
        {
            if (walker.PeekProcedure()?.Is(":") == true)
                return new Node(node.Token.Update(TokenType.IdentifierKeyword), NodeType.DefineStructure);
            return base.AssembleEndNode(node, walker);
        }
        protected override Node AssembleSuffixNode(Node node, NodeWalker walker)
        {
            var before = walker.PeekProcedure(-2);
            var next = walker.PeekProcedure();
            var next2 = walker.PeekProcedure(1);
            string dot = before == null || before.Token.Value != "." ? "." : null;
            if (
                before != null &&
                (
                    (
                        !before.Is(TokenType.Start | TokenType.Scope) //&&
                        //!Engine.IsOrganizers(before)
                    ) 
                    &&
                    (
                        next == null ||
                        !next.Is(AssignSigns) &&
                        !next.Is(TokenType.ConcatenatorSymbol) //&& 
                        //(
                        //    next.Is(TTType.Su) ||
                        //    Engine.IsDelimiters(next)
                        //)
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
                        else
                            node.Token.Update(TokenType.FunctionKeyword, $"{dot}then");
                        if (next == null) return new Node();
                        if (Engine.IsDelimiters(next) || next.Is(BreakSigns))
                        {
                            walker.Walk();
                            next = walker.PeekProcedure();
                            next2 = walker.PeekProcedure(1);
                        }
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
                        MoveToStartProcedure(ref walker);
                        next = walker.PeekProcedure();
                        next2 = walker.PeekProcedure(1);
                        var wconds = TrimmedSequenceAssembleNode(walker);
                        var arg = Engine.CreateNode(MainArgumentName, TokenType.IdentifierKeyword);
                        if (wconds.Is(NodeType.Append))
                            return Engine.CreateCallFunctionNode($"{dot}filter", Engine.CreateCallableNode(arg.Clone().Add(wconds)));
                        Node wTokenAccess(Node key, string prefix)
                        {
                            if (key == null || key.IsEmpty()) return Engine.CreateNode(prefix, TokenType.IdentifierKeyword);
                            if (key.Is(TokenType.IdentifierKeyword) && !key.Is("this", "self", "parent", prefix))
                                key.Update($"{prefix}.{key.Value}");
                            if (key.Count > 0)
                                for (int i = 0; i < key.Count; i++)
                                    key.Children[i] = wTokenAccess(key.Children[i], prefix);
                            return key;
                        }

                        return Engine.CreateCallFunctionNode($"{dot}filter", Engine.CreateCallableNode(wTokenAccess(wconds, arg.Token.Value)));
                    // Example: [7,5,1,3,6,5,9,1] distinct
                    // Example: [{a:2,b:22},{a:1,b:23},{a:1,b:21}] distinct by a, b
                    case "distinct":
                        bool hasDistinctKeys = walker.PeekProcedure()?.Is("by") == true;
                        var distinctItems = new List<Node>();
                        if (hasDistinctKeys)
                        {
                            MoveToStartProcedure(ref walker);
                            if (walker.PeekProcedure()?.Is("by") == true)
                                walker.WalkProcedure();

                            while (!walker.IsEnded)
                            {
                                var key = NormalCompactAssembleNode(walker);
                                if (key != null && !key.IsEmpty())
                                    distinctItems.Add(key);

                                var nextKey = walker.PeekProcedure();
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

                    // Example: [{a:2,b:22,c:230},{a:1,b:23,c:301}, {a:1,b:21, c:130}] limit 1,1
                    case "limit":
                        MoveToStartProcedure(ref walker);
                        next = walker.PeekProcedure();
                        next2 = walker.PeekProcedure(1);
                        node.Token.Update(TokenType.FunctionKeyword, $"{dot}map(d=>d).splice");
                        var nlimit = TrimmedSequenceAssembleNode(walker);
                        return node.Update(NodeType.CallStructure).Add(
                            Engine.CreatePackNode(
                                nlimit.Count > 1 ? nlimit.Children.ToArray() : new[] { Engine.CreateNode("0", NodeType.Chunk, TokenType.NumberData), Engine.CreateNode(",", NodeType.Append, TokenType.DelimiterSymbol), nlimit }
                            )
                        );
                    // Example: [{a:2,b:22,c:230},{a:1,b:23,c:301}, {a:1,b:21, c:130}]  order by a, b
                    case "order":
                        MoveToStartProcedure(ref walker);
                        next = walker.PeekProcedure();
                        next2 = walker.PeekProcedure(1);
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
                            var last = (parts.LastOrDefault()??"").ToLower();
                            if ((desc = new string[]{ "des", "desc", "descending" }.Contains(last)) || new string[] { "asc", "ascending" }.Contains(last))
                                parts.RemoveRange(parts.Count - 2, 2);
                            if (parts.Count <= 0) return $"`${{{prefix}}}`";
                            return $"`${{{$"{prefix}." + string.Join("", parts.Where(p => !string.IsNullOrEmpty(p)))}}}`";
                        }

                        var otherArgs = ", undefined, { numeric: true, sensitivity: 'base' }";
                        foreach (var item in orderItems)
                        {
                            var keyExprA = KeyAccess(item, MainArgumentName, out bool desc);
                            var keyExprB = KeyAccess(item, AlternativeArgumentName, out desc);
                            var comparator = $"function () {{ return {(desc ? keyExprA : keyExprB)}.localeCompare({(desc ? keyExprB : keyExprA)}{otherArgs}); }}";
                            var comparatorNode = Engine.CreateNode(comparator, NodeType.Chunk, TokenType.Unknown);
                            childrenOrder.Add(Engine.CreateCallFunctionNode($"{dot}sort", comparatorNode));
                        }

                        return Engine.CreateNode(childrenOrder.Count>0?"":$"{dot}sort(function () {{ return ({MainArgumentName}+'').localeCompare({AlternativeArgumentName}+''{otherArgs}); }})", NodeType.Line, TokenType.Unknown, childrenOrder.ToArray());
                }

            return base.AssembleSuffixNode(node, walker);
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

            if (walker.PeekProcedure()?.Is("as") != true)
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

            // Parse the projection list up to FROM, handling SELECT aliases as
            // explicit { key, value } mappings before assembling the source.
            while (!walker.IsEnded)
            {
                var next = walker.PeekProcedure();
                if (next == null || Engine.IsFinalizers(next) || Engine.IsOrganizers(next))
                    break;
                if (next.Is("from"))
                {
                    walker.WalkProcedure();
                    hasFrom = true;
                    break;
                }

                AddArgument(AssembleSelectProjection(walker));

                next = walker.PeekProcedure();
                if (next?.Is("from") == true)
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

            // Every argument except the final FROM source is a projection.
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



        private Node CreateNamedInvocation(Node callee, Node arguments, Node receiver = null, bool isMemberCall = false)
        {
            if (callee == null || arguments == null) return null;

            var argumentNodes = arguments.Children
                .Where(argument => argument != null && !argument.Is(TokenType.DelimiterSymbol, TokenType.TerminatorSymbol))
                .ToList();
            if (argumentNodes.Count == 1 &&
                argumentNodes[0].Token?.IsEmpty() == true &&
                argumentNodes[0].Count > 0)
                argumentNodes = argumentNodes[0].Children
                    .Where(argument => argument != null && !argument.Is(TokenType.DelimiterSymbol, TokenType.TerminatorSymbol))
                    .ToList();

            var hasNamedArguments = argumentNodes.Any(argument =>
                argument.Is(NodeType.DefineStructure) &&
                argument.Token != null &&
                Regex.IsMatch(argument.Token.Value ?? "", @"^[A-Za-z_$][A-Za-z0-9_$]*$"));
            if (!hasNamedArguments) return null;

            var properties = new List<KeyValuePair<Node, Node>>();
            int positionalIndex = 0;
            foreach (var argument in argumentNodes)
            {
                Node key;
                Node value;
                if (argument.Is(NodeType.DefineStructure) &&
                    argument.Token != null &&
                    Regex.IsMatch(argument.Token.Value ?? "", @"^[A-Za-z_$][A-Za-z0-9_$]*$"))
                {
                    key = Engine.CreateNode(
                        Newtonsoft.Json.JsonConvert.ToString(argument.Token.Value),
                        TokenType.StringData
                    );
                    value = argument.Children.LastOrDefault(child =>
                        child != null && !child.Is(TokenType.DelimiterSymbol, TokenType.TerminatorSymbol));
                    while (value?.Token?.Is(":") == true && value.Children.Count > 0)
                        value = value.Children.LastOrDefault();
                    if (value == null || value.Token?.Is(":") == true)
                        return null;
                    value = value.Clone();
                }
                else
                {
                    key = Engine.CreateNode(positionalIndex.ToString(), TokenType.NumberData);
                    value = argument.Clone();
                    positionalIndex++;
                }
                properties.Add(new KeyValuePair<Node, Node>(key, value));
            }

            Node target = callee.Clone();
            var targetName = callee.Token?.Value ?? "";
            var separator = targetName.LastIndexOf('.');
            if (separator > 0 && separator < targetName.Length - 1)
            {
                var methodReceiver = targetName.Substring(0, separator);
                var methodName = targetName.Substring(separator + 1);
                target = Engine.CreateNode(
                    "DEAL.bindMember(" + methodReceiver + ", " +
                    Newtonsoft.Json.JsonConvert.ToString(methodName) + ")",
                    TokenType.Unknown,
                    NodeType.Chunk
                );
            }
            else if (isMemberCall && receiver?.Token != null &&
                     receiver.Token.Is(TokenType.IdentifierKeyword, TokenType.NamespaceKeyword, TokenType.Keyword))
            {
                var receiverName = receiver.Token.Value;
                target = Engine.CreateNode(
                    "DEAL.bindMember(" + receiverName + ", " +
                    Newtonsoft.Json.JsonConvert.ToString(targetName) + ")",
                    TokenType.Unknown,
                    NodeType.Chunk
                );
            }

            return Engine.CreateCallFunctionNode(
                "DEAL.invoke",
                target,
                Engine.CreateBlockNode(properties.ToArray())
            );
        }

        private Dictionary<string, object> CreateFunctionMetaData(string name, Node signature)
        {
            var parameters = new List<Dictionary<string, object>>();
            if (signature == null) return new Dictionary<string, object>
            {
                { "name", name },
                { "parameters", parameters }
            };

            var groups = new List<List<Node>> { new List<Node>() };
            Action<Node> split = null;
            split = current =>
            {
                if (current == null) return;
                if (current.Is(TokenType.DelimiterSymbol) || current.Token?.Value == ",")
                {
                    if (groups[groups.Count - 1].Count > 0) groups.Add(new List<Node>());
                    return;
                }
                groups[groups.Count - 1].Add(current);
            };

            var signatureNodes = signature.Children;
            if (signatureNodes.Count == 1 &&
                signatureNodes[0].Token?.IsEmpty() == true &&
                signatureNodes[0].Count > 0)
                signatureNodes = signatureNodes[0].Children;

            foreach (var child in signatureNodes)
                split(child);

            string ReadExpression(Node current)
            {
                if (current == null) return "";
                if (current.Count <= 0) return current.Token?.Value ?? "";
                var pieces = new List<string>();
                if (!string.IsNullOrEmpty(current.Token?.Value)) pieces.Add(current.Token.Value);
                foreach (var child in current.Children)
                    pieces.Add(ReadExpression(child));
                return string.Join(" ", pieces.Where(piece => !string.IsNullOrEmpty(piece)));
            }

            Node FindIdentifier(Node current)
            {
                if (current == null) return null;
                if (current.Token != null &&
                    (current.Token.Is(TokenType.IdentifierKeyword) ||
                     Regex.IsMatch(current.Token.Value ?? "", @"^[A-Za-z_$][A-Za-z0-9_$]*$")) &&
                    !current.Token.Is("undefined", "null", "true", "false"))
                    return current;
                foreach (var child in current.Children)
                {
                    var found = FindIdentifier(child);
                    if (found != null) return found;
                }
                return null;
            }

            Node FindAssignment(Node current)
            {
                if (current == null) return null;
                if (current.Token?.Is("=") == true) return current;
                foreach (var child in current.Children)
                {
                    var found = FindAssignment(child);
                    if (found != null) return found;
                }
                return null;
            }

            foreach (var group in groups)
            {
                var identifier = group.Select(FindIdentifier).FirstOrDefault(found => found != null);
                if (identifier == null) continue;
                var parameter = new Dictionary<string, object> { { "name", identifier.Token.Value } };
                var assignment = group.Select(FindAssignment).FirstOrDefault(found => found != null);
                if (assignment != null && assignment.Count > 0)
                    parameter["default"] = ReadExpression(assignment.Children.LastOrDefault());
                parameters.Add(parameter);
            }

            return new Dictionary<string, object>
            {
                { "name", name },
                { "parameters", parameters }
            };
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
            return walker?.Current?.Is(TokenType.DelimiterSymbol, TokenType.TerminatorSymbol) == true ? walker.MoveProcedure() : walker;
        }
        public virtual bool Inwrap() => NodesStack.Skip(1).FirstOrDefault(n => n.Token.Type == TokenType.Statement || n.Is(TokenType.Scope, TokenType.ObjectData, TokenType.Symbol))?.Is(TokenType.Scope, TokenType.DelimiterSymbol, TokenType.ObjectData) == true;
    }
}
