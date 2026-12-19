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
        public Keywords ActionCommands { get; } = new Keywords("", TokenType.Unknown, -1);
        public Keywords FunctionCommands { get; } = new Keywords("", TokenType.Unknown, -1);
        public Keywords FunctionKeywords { get; } = new Keywords("", TokenType.Unknown, -1);
        public Keywords DefinitionCommands { get; } = new Keywords("", TokenType.Unknown, -1);

        public Dictionary<string, string> Reserves { get; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public Engine(StageBase[] compileStages = null, StageBase executeStage = null, Options options = null, ResourceProvider resourceProvider = null)
            : base(compileStages ?? new StageBase[] {
                    new Tokenizer(),
                    new Preprocessor(),
                    new Parser(),
                    new Assembler(),
                    new Generator()
                }, executeStage, options ?? new Options(), resourceProvider ?? new UniversalResourceProvider() {DefaultExtension = ".djs" } )
        {
        }

        public override Output Compile(Input input)
        {
            if (!string.IsNullOrEmpty(input.Source) && input.Source.ToLower().EndsWith(".js"))
                return new Output(input.Content, input.Source);
            return base.Compile(input);
        }

        private static object CreateEmptyCallableMetadata(string name)
        {
            return new Dictionary<string, object>
            {
                ["name"] = name,
                ["parameters"] = new List<Dictionary<string, object>>()
            };
        }

        public virtual bool SetActionCommand(Node node, object metadata = null)
        {
            if (metadata == null) metadata = CreateEmptyCallableMetadata(node.Token.Value);
            string[] names = node.Token.Value.Split('.');
            List<KeyValuePair<string, string>> list = new List<KeyValuePair<string, string>>();
            for (int i = 0; i < names.Length; i++)
                list.Add(new KeyValuePair<string, string>(names[i].ToLower(), names[i]));
            return ActionCommands.Set(node.Token.Type, node.Location, metadata, list.ToArray());
        }
        public virtual Keywords GetActionCommand(params string[] namesHierarchy)
        {
            return ActionCommands.Get(namesHierarchy.Select(n=>n.ToLower()).ToArray());
        }

        public virtual bool SetFunctionKeyword(Node node, object metadata = null)
        {
            if (metadata == null) metadata = CreateEmptyCallableMetadata(node.Token.Value);
            string[] names = node.Token.Value.Split('.');
            List<KeyValuePair<string, string>> list = new List<KeyValuePair<string, string>>();
            for (int i = 0; i < names.Length; i++)
                list.Add(new KeyValuePair<string, string>(names[i], names[i]));
            return FunctionKeywords.Set(node.Token.Type, node.Location, metadata, list.ToArray());
        }
        public virtual Keywords GetFunctionKeyword(params string[] namesHierarchy)
        {
            return FunctionKeywords.Get(TokenType.FunctionKeyword, namesHierarchy);
        }

        public virtual bool SetFunctionCommand(Node node, object metadata = null)
        {
            if (metadata == null) metadata = CreateEmptyCallableMetadata(node.Token.Value);
            string[] names = node.Token.Value.Split('.');
            List<KeyValuePair<string, string>> list = new List<KeyValuePair<string, string>>();
            for (int i = 0; i < names.Length; i++)
                list.Add(new KeyValuePair<string, string>(names[i].ToLower(), names[i]));
            return FunctionCommands.Set(node.Token.Type, node.Location, metadata, list.ToArray());
        }
        public virtual Keywords GetFunctionCommand(params string[] namesHierarchy)
        {
            return FunctionCommands.Get(namesHierarchy.Select(n => n.ToLower()).ToArray());
        }

        public virtual bool SetDefinitionCommand(Node node, object metadata = null)
        {
            return SetDefinitionCommand(node.Token.Value, node.Token.Type, node.Location, metadata);
        }
        public virtual bool SetDefinitionCommand(string name, TokenType type, int location, object metadata = null)
        {
            string[] names = name.Split('.');
            List<KeyValuePair<string, string>> list = new List<KeyValuePair<string, string>>();
            for (int i = 0; i < names.Length; i++)
                list.Add(new KeyValuePair<string, string>(names[i].ToLower(), names[i]));
            return DefinitionCommands.Set(type, location, metadata, list.ToArray());
        }
        public virtual Keywords GetDefinitionCommand(params string[] namesHierarchy)
        {
            return DefinitionCommands.Get(namesHierarchy.Select(n => n.ToLower()).ToArray());
        }

        public virtual bool HasCommand(params string[] namesHierarchy)
        {
            return GetCommand(namesHierarchy) != null;
        }
        public virtual Keywords GetCommand(params string[] namesHierarchy)
        {
            return GetActionCommand(namesHierarchy)??
                GetFunctionCommand(namesHierarchy)??
                GetDefinitionCommand(namesHierarchy);
        }

        public virtual Keywords GetKeywordOrCommand(params string[] namesHierarchy)
        {
            return Keywords.Get(namesHierarchy) ??
                GetFunctionKeyword(namesHierarchy) ??
                ActionCommands.Get(namesHierarchy.Select(n => n.ToLower()).ToArray()) ??
                FunctionCommands.Get(namesHierarchy.Select(n => n.ToLower()).ToArray()) ??
                DefinitionCommands.Get(namesHierarchy.Select(n => n.ToLower()).ToArray());
        }
        public virtual Keywords GetFunctionKeywordOrCommand(params string[] namesHierarchy)
        {
            return GetFunctionKeyword(namesHierarchy) ??
                ActionCommands.Get(namesHierarchy.Select(n => n.ToLower()).ToArray()) ??
                FunctionCommands.Get(namesHierarchy.Select(n => n.ToLower()).ToArray());
        }
        public virtual Keywords GetIdentifierKeywordOrCommand(params string[] namesHierarchy)
        {
            return Keywords.Get(TokenType.IdentifierKeyword | TokenType.NamespaceKeyword, namesHierarchy) ??
                DefinitionCommands.Get(namesHierarchy.Select(n => n.ToLower()).ToArray());
        }

        public virtual bool IsGlobalNeeder(Node node) => node != null && node.Has(n => n.Token.Is("return", "yield", "{", "do", "begin", "end"));
        public virtual bool IsAcceptors(Node node) => IsAcceptors(node?.Token);
        public virtual bool IsAcceptors(Token token) => token != null && (token.Is(TokenType.FunctionKeyword) || (Keywords.Get(token.Value, TokenType.FunctionKeyword) ?? GetFunctionKeyword(token.Value) ?? GetFunctionCommand(token.Value) ?? null) != null);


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
            node.Type |= NodeType.Line;
            if (node.Seek(n=>n.Parent != null && !n.Is(TokenType.Comment)) == null) return node;
            if (node.LastLeaf.Token.Is(TokenType.DelimiterSymbol, TokenType.TerminatorSymbol))
                node.LastLeaf.Token.Update(TokenType.TerminatorSymbol, ";");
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
            if ((child.Is(NodeType.BlockStructure) && child.Token.Is("{")) || (child.Token.IsEmpty() && child.First.Is(NodeType.BlockStructure) && child.First.Is("{")))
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
            return CreateNode(ns + ".", NodeType.Chunk, TokenType.ConcatenatorSymbol, node);
        }
    }
}
