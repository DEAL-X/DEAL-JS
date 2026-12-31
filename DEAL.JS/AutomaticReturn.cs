using System;
using System.Collections.Generic;

namespace MiMFa.Engine.DEAL.JS
{
    /// <summary>
    /// Applies the implicit-result rule to the JavaScript generated for a DEAL
    /// high-level execution block.
    /// </summary>
    internal static class AutomaticReturn
    {
        private static bool IsIdentifierStart(char value)
        {
            return char.IsLetter(value) || value == '_' || value == (char)36;
        }

        private static bool IsIdentifierPart(char value)
        {
            return char.IsLetterOrDigit(value) || value == '_' || value == (char)36;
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

        private static bool IsPropertyName(string code, int index)
        {
            while (index < code.Length && char.IsWhiteSpace(code[index])) index++;
            return index < code.Length && code[index] == ':';
        }

        private static bool IsNextBlock(string code, int index)
        {
            while (index < code.Length)
            {
                if (char.IsWhiteSpace(code[index])) { index++; continue; }
                if (code[index] == '/' && index + 1 < code.Length && code[index + 1] == '/')
                {
                    index += 2;
                    while (index < code.Length && code[index] != '\r' && code[index] != '\n') index++;
                    continue;
                }
                if (code[index] == '/' && index + 1 < code.Length && code[index + 1] == '*')
                {
                    index += 2;
                    while (index + 1 < code.Length && !(code[index] == '*' && code[index + 1] == '/')) index++;
                    index = Math.Min(code.Length, index + 2);
                    continue;
                }
                return code[index] == '{';
            }
            return false;
        }

        private static bool IsLabel(string code, int index)
        {
            while (index < code.Length && IsIdentifierPart(code[index])) index++;
            while (index < code.Length && char.IsWhiteSpace(code[index])) index++;
            return index < code.Length && code[index] == ':';
        }

        public static string Apply(string code)
        {
            if (string.IsNullOrWhiteSpace(code)) return code;

            var functionBlocks = new Stack<bool>();
            int functionDepth = 0;
            int parentheses = 0, brackets = 0, braces = 0;
            int segmentStart = -1, lastStatementStart = -1;
            string segmentFirstToken = null, lastStatementFirstToken = null;
            bool segmentHasFunction = false, lastStatementHasFunction = false;
            string previousToken = null;
            bool arrowPending = false, controlPending = false;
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
                        if (code[i] == (char)92) { i = Math.Min(code.Length, i + 2); continue; }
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

                if (current == (char)34 || current == (char)39 || current == (char)96)
                {
                    int start = i++;
                    while (i < code.Length)
                    {
                        if (code[i] == (char)92) { i = Math.Min(code.Length, i + 2); continue; }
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

                if (token == "return" && functionDepth == 0 && previousToken != "." && !IsPropertyName(code, i)) explicitReturn = true;
                if (token == "function")
                {
                    if (parentheses == 0 && brackets == 0 && braces == 0) segmentHasFunction = true;
                }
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
                            lastStatementHasFunction = segmentHasFunction;
                            segmentStart = -1;
                            segmentFirstToken = null;
                            segmentHasFunction = false;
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
                        if (parentheses == 0 && controlPending && !IsNextBlock(code, i))
                            controlPending = false;
                        break;
                    case "[":
                        brackets++;
                        break;
                    case "]":
                        if (brackets > 0) brackets--;
                        break;
                    case "{":
                        bool isFunctionBlock =
                            arrowPending || (previousToken == ")" && !controlPending);
                        functionBlocks.Push(isFunctionBlock);
                        if (isFunctionBlock) functionDepth++;
                        braces++;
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
                        lastStatementHasFunction = segmentHasFunction;
                        segmentStart = -1;
                        segmentFirstToken = null;
                        segmentHasFunction = false;
                    }
                }

                previousToken = token;
            }

            if (explicitReturn) return code;

            int insertion = segmentStart >= 0 ? segmentStart : lastStatementStart;
            string firstToken = segmentStart >= 0 ? segmentFirstToken : lastStatementFirstToken;
            if (insertion < 0 || string.IsNullOrEmpty(firstToken) ||
                (segmentStart >= 0 ? segmentHasFunction : lastStatementHasFunction) ||
                firstToken == "{" || (IsIdentifierStart(firstToken[0]) && IsLabel(code, insertion))) return code;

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
                case "with":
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
    }
}