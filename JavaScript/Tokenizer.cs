using System;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using MiMFa.Engine.Core;
using MiMFa.Engine.Model;
using MiMFa.Engine.Walker;

namespace MiMFa.Engine.JavaScript
{
    public class Tokenizer : MiMFa.Engine.Tokenizer.Tokenizer
    {
        protected override Token TokenizeCode(CodeWalker walker)
        {
            walker.MoveToProcedure();
            var location = walker.Position;
            var current = walker.Front;
            if (current == null) return new Token();
            var next = walker.Peek(1);
            var word = string.Concat(walker.PeekUntil(ch => Regex.IsMatch(ch.ToString(), @"[^\w0-9_$]", RegexOptions.CultureInvariant)).ToArray());

            switch (word)
            {
                case "true":
                case "false":
                    walker.Move(word.Length);
                    walker.MoveToProcedure();
                    return new Token(TokenType.BooleanData, word, location);
                case "null":
                    walker.Move(word.Length);
                    walker.MoveToProcedure();
                    return new Token(TokenType.NullData, word, location);
                case "undefined":
                    walker.Move(word.Length);
                    walker.MoveToProcedure();
                    return new Token(TokenType.UndefinedData, word, location);

                case "if":
                case "else":
                    walker.Move(word.Length);
                    walker.MoveToProcedure();
                    return new Token(TokenType.Statement, word, location);
                case "switch":
                case "case":
                case "default":
                case "for":
                case "while":
                case "do":
                case "break":
                case "continue":
                case "try":
                case "catch":
                case "finally":
                case "throw":
                case "return":
                case "yield":
                case "import":
                case "export":
                case "void":
                case "const":
                case "let":
                case "var":
                case "debugger":
                case "delete":

                case "implements":
                case "extends":
                    walker.Move(word.Length);
                    walker.MoveToProcedure();
                    return new Token(TokenType.Statement, word, location);
                case "interface":
                case "class":
                case "enum":
                case "package":
                case "get":
                case "set":
                case "function":
                    walker.Move(word.Length);
                    walker.MoveToProcedure();
                    return new Token(TokenType.Start | TokenType.Statement, word, location);

                case "await":
                case "async":
                case "new":
                case "typeof":
                    walker.Move(word.Length);
                    walker.MoveToProcedure();
                    return new Token(TokenType.Start | TokenType.Statement, word, location);

                case "of":
                case "in":
                case "instanceof":
                    walker.Move(word.Length);
                    walker.MoveToProcedure();
                    return new Token(TokenType.Middle, word, location);

                case "super":
                    walker.Move(word.Length);
                    walker.MoveToProcedure();
                    return new Token(TokenType.FunctionKeyword, word, location);

                case "this":
                    walker.Move(word.Length);
                    walker.MoveToProcedure();
                    return new Token(TokenType.IdentifierKeyword, word, location);

                case "static":
                    walker.Move(word.Length);
                    walker.MoveToProcedure();
                    return new Token(TokenType.Statement, word, location);
            }
        
            if (current == "/")
            {
                if (next == "*") return TokenizeCommentBlock(walker, location);
                else if (next == "/") return TokenizeComment(walker, location);
                else if (!string.IsNullOrEmpty(next)) return TokenizeRegExPath(walker, location);
            }

            if (Regex.IsMatch(current.ToString(), @"[0-9]") || ((walker.Index == 0 || Regex.IsMatch(walker.Peek(-1).ToString(), @"\s")) && Regex.IsMatch(current.ToString(), @"\-") && Regex.IsMatch(next.ToString(), @"[0-9\.]")))
                return TokenizeNumber(walker, location);

            if (Regex.IsMatch(current.ToString(), @"([^\W\d\s]|[$#])", RegexOptions.CultureInvariant))
                return TokenizeKeyword(walker, location);

            if (current == "\"" || current == "'" || current == "`")
                return TokenizeString(walker, location);

            if (Regex.IsMatch(current.ToString(), @"[^\w\d\s_$]", RegexOptions.CultureInvariant))
                return TokenizeOperator(walker, location);

            return new Token(TokenType.Unknown, walker.Walk().ToString(), location);
        }

        protected virtual Token TokenizeKeyword(CodeWalker walker, Position location)
        {
            var value = "";
            do {
                value += string.Concat((new string[] { walker.Walk() }).Concat(walker.WalkWhile(ch => Regex.IsMatch(ch, @"[\w_$\.]", RegexOptions.ExplicitCapture))));
                walker.MoveToProcedure();
            } while (value.EndsWith(".") && walker.IsRunning);
            return new Token(TokenType.Keyword, value, location);
        }

        protected virtual Token TokenizeNumber(CodeWalker walker, Position location)
        {
            var value = string.Concat(walker.WalkWhile(ch => Regex.IsMatch(ch, @"[\-\+_0-9.ebxo]", RegexOptions.IgnoreCase)).ToArray());
            value += string.Concat(walker.WalkWhile(ch => Regex.IsMatch(ch, "[0-9.a-f]", RegexOptions.IgnoreCase)).ToArray());
            return new Token(TokenType.NumberData, value, location);
        }

        protected virtual Token TokenizeRegExPath(CodeWalker walker, Position location)
        {
            var ind = walker.Index;
            walker.Walk(); // consume '/'
            bool indent = false;
            var escapedch = (this.Engine?.Options?.Escape ?? "\\")[0].ToString();
            var value = string.Concat(walker.WalkUntil(ch => {
                switch (ch)
                {
                    case "[":
                    case "(":
                        indent = true;
                        break;
                    case "]":
                    case ")":
                        indent = false;
                        break;
                }
                return ch == "/" && !indent && walker.Peek(-1) != escapedch; 
            }).ToArray());
            if(walker.Walk() != "/") // consume closing '/'
            {
                walker.Index = ind;
                return new Token(TokenType.Symbol | TokenType.Middle, walker.Walk(), location);
            }
            value = "/" + value + "/" + string.Concat(walker.WalkWhile(c => Regex.IsMatch(c, "[gimsuy]", RegexOptions.IgnoreCase)).ToArray());
            return new Token(TokenType.PatternData, value, location);
        }

        protected virtual Token TokenizeString(CodeWalker walker, Position location, bool strict = false)
        {
            var quote = walker.Walk();
            if (strict) quote = walker.Walk();
            var value = "";
            var escaped = false;
            var escapechar = (this.Engine?.Options?.Escape ?? "\\")[0].ToString();
            while (!walker.IsEnded)
            {
                var ch = walker.Walk();
                if (escaped)
                {
                    value += DecodeEscape(walker, ch);
                    escaped = false;
                }
                else if (ch == quote) break;
                else if (ch == escapechar)
                {
                    if (strict) value += escapechar;
                    else escaped = true;
                }
                else if (ch != null) value += ch;
            }
            if (escaped) throw new FormatException("A string cannot end with an incomplete escape sequence.");
            if (quote == "`" && value.Contains("${"))
            {
                int dif = 0;
                foreach (Match match in Regex.Matches(value, @"(?<=\$\{)((\/\/.*)|(\/\*[\w\W]*\*\/')|(""([^""]|(\\""))*"")|('([^']|(\\'))*')|(\`([^\`]|(\\\`))*\`)|(\{[^\}]*\})|([^\{\}]))+(?=\})"))
                {
                    var c = Engine is MiMFa.Engine.DEAL.JS.Engine dealEngine
                        ? dealEngine.CompileFragment(match.Value)
                        : Engine.Compile(match.Value, null).Content;
                    value = value.Substring(0, match.Index + dif) + c + value.Substring(match.Index + dif + match.Length);
                    dif += c.Length - match.Length;
                }
                return new Token(TokenType.TemplateStringData, value, location);
            }
            return new Token(TokenType.StringData, value, location);
        }

        private static string DecodeEscape(CodeWalker walker, string escapedCharacter)
        {
            switch (escapedCharacter)
            {
                case "b": return "\b";
                case "f": return "\f";
                case "n": return "\n";
                case "r": return "\r";
                case "t": return "\t";
                case "v": return "\v";
                case "0": return "\0";
                case "\n": return "";
                case "\r":
                    if (walker.Front == "\n") walker.Walk();
                    return "";
                case "x": return ReadHexEscape(walker, 2);
                case "u":
                    if (walker.Front != "{") return ReadHexEscape(walker, 4);
                    walker.Walk();
                    var hex = "";
                    while (!walker.IsEnded && walker.Front != "}")
                    {
                        var digit = walker.Walk();
                        if (digit == null || digit.Length != 1 || !Uri.IsHexDigit(digit[0]) || hex.Length >= 6)
                            throw new FormatException("Invalid Unicode code point escape in string literal.");
                        hex += digit;
                    }
                    if (walker.IsEnded || walker.Walk() != "}" || hex.Length == 0)
                        throw new FormatException("Invalid Unicode code point escape in string literal.");
                    var codePoint = int.Parse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
                    if (codePoint > 0x10FFFF || (codePoint >= 0xD800 && codePoint <= 0xDFFF))
                        throw new FormatException("Invalid Unicode code point escape in string literal.");
                    return char.ConvertFromUtf32(codePoint);
                default: return escapedCharacter;
            }
        }

        private static string ReadHexEscape(CodeWalker walker, int length)
        {
            var hex = "";
            for (int index = 0; index < length; index++)
            {
                var digit = walker.Walk();
                if (digit == null || digit.Length != 1 || !Uri.IsHexDigit(digit[0]))
                    throw new FormatException("Invalid hexadecimal escape in string literal.");
                hex += digit;
            }
            return ((char)int.Parse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture)).ToString();
        }

        protected virtual Token TokenizeOperator(CodeWalker walker, Position location)
        {
            var sign = string.Concat(walker.WalkUntil(ch => Regex.IsMatch(ch, @"[\w\d\s_$]", RegexOptions.CultureInvariant)).ToArray());
            while (true)
            {
                switch (sign)
                {
                    case "*": case "/": case "**": case "%": case "+": case "-": case "~": case "^": case "=": case "<": case ">": case "<<": case ">>": case ">>>":
                    case "==": case "!=": case "===": case "!==": case "<=": case ">=": case "&&": case "||": case "&": case "|": case "?": case "??":
                    case "+=": case "-=": case "*=": case "/=": case "**=": case "^=": case "%=":
                    case "&&=": case "&=": case "||=": case "|=": case "??=":
                    case "=>":
                        return new Token(TokenType.Middle | TokenType.Symbol, sign, location);
                    case "!": case "...":
                        return new Token(TokenType.Prefix | TokenType.Symbol, sign, location);
                    case "++": case "--":
                        return new Token(Regex.IsMatch(walker.Front??"","\\b")? TokenType.Prefix | TokenType.Symbol: TokenType.Suffix | TokenType.Symbol, sign, location);
                    case ".": case "?.": case "!.":
                        return new Token(TokenType.ConcatenatorSymbol, sign, location);
                    case ",":
                        return new Token(TokenType.DelimiterSymbol, sign, location);
                    case ";":
                        return new Token(TokenType.TerminatorSymbol, sign, location);
                    case "{": case "(":
                        return new Token(TokenType.Start | TokenType.Scope, sign, location);
                    case "[":
                        return new Token(TokenType.Start | TokenType.Scope, sign, location);
                    case "}": case ")":
                    case "]":
                        return new Token(TokenType.End | TokenType.Scope, sign, location);
                    case ":":
                    default:
                        if (sign.Length <= 1)
                            return new Token(TokenType.Symbol, sign, location);
                        break;
                }
                if (sign.Length > 1)
                {
                    walker.Move(-1);
                    sign = sign.Substring(0, sign.Length - 1);
                    continue;
                }
            }
        }

        protected virtual Token TokenizeComment(CodeWalker walker, Position location)
        {
            walker.Move(2);
            var value = string.Concat(walker.WalkUntil(ch => ch == "\r" || ch == "\n").ToArray());
            return new Token(TokenType.Comment, $"//{value}", location);
        }

        protected virtual Token TokenizeCommentBlock(CodeWalker walker, Position location)
        {
            walker.Move(2);
            var value = string.Concat(walker.WalkUntil(ch => ch == "*" && walker.Peek(1) == "/").ToArray());
            return new Token(TokenType.Comment, $"/*{value}" + walker.Walk() + walker.Walk(), location);
        }
    }
}
