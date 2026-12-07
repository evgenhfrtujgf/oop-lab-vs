using System;
using System.Collections.Generic;

namespace RegexHelper
{
    /// <summary>Ошибка разбора: введённая строка не является регулярным выражением.</summary>
    public class RegexSyntaxException : Exception
    {
        public int Position { get; private set; }

        public RegexSyntaxException(string message, int position) : base(message)
        {
            Position = position;
        }
    }

    /// <summary>
    /// Разбор выражения методом рекурсивного спуска.
    /// Грамматика:
    ///   alternation = sequence { '|' sequence }
    ///   sequence    = { quantified }
    ///   quantified  = atom [ '*' | '+' | '?' | '{n}' | '{n,}' | '{n,m}' ]
    ///   atom        = '(' alternation ')' | '[' класс ']' | '.' | '^' | '$' | '\' escape | символ
    /// </summary>
    public class RegexParser
    {
        private readonly string _src;
        private int _i;

        private RegexParser(string src) { _src = src; }

        /// <summary>Возвращает дерево разбора или бросает RegexSyntaxException.</summary>
        public static RegexNode Parse(string pattern)
        {
            RegexParser parser = new RegexParser(pattern);
            RegexNode node = parser.ParseAlternation();
            if (parser._i < pattern.Length)
                throw new RegexSyntaxException("Лишняя закрывающая скобка ')'", parser._i);
            return node;
        }

        private bool End { get { return _i >= _src.Length; } }

        private char Cur { get { return _src[_i]; } }

        private RegexNode ParseAlternation()
        {
            List<RegexNode> alternatives = new List<RegexNode>();
            alternatives.Add(ParseSequence());
            while (!End && Cur == '|')
            {
                _i++;
                alternatives.Add(ParseSequence());
            }
            return alternatives.Count == 1 ? alternatives[0] : new AlternationNode(alternatives);
        }

        private RegexNode ParseSequence()
        {
            List<RegexNode> items = new List<RegexNode>();
            while (!End && Cur != '|' && Cur != ')')
                items.Add(ParseQuantified());
            return items.Count == 1 ? items[0] : new SequenceNode(items);
        }

        private RegexNode ParseQuantified()
        {
            RegexNode atom = ParseAtom();
            if (End) return atom;

            int min, max;
            int quantPos = _i;
            switch (Cur)
            {
                case '*': min = 0; max = int.MaxValue; _i++; break;
                case '+': min = 1; max = int.MaxValue; _i++; break;
                case '?': min = 0; max = 1; _i++; break;
                case '{':
                    if (!TryParseBraces(out min, out max))
                        throw new RegexSyntaxException("Некорректный квантификатор {...}", quantPos);
                    break;
                default:
                    return atom;
            }

            if (atom is AnchorNode)
                throw new RegexSyntaxException("Квантификатор нельзя применять к ^ или $", quantPos);

            if (!End && (Cur == '*' || Cur == '+' || Cur == '?' || Cur == '{'))
                throw new RegexSyntaxException(
                    "Повторный квантификатор (ленивые и вложенные квантификаторы не поддерживаются)", _i);

            return new QuantifierNode(atom, min, max);
        }

        /// <summary>Разбирает {n}, {n,} или {n,m}. При неудаче возвращает false.</summary>
        private bool TryParseBraces(out int min, out int max)
        {
            min = 0;
            max = 0;
            int j = _i + 1;

            long a;
            if (!ReadNumber(ref j, out a)) return false;
            min = (int)a;

            if (j < _src.Length && _src[j] == '}')
            {
                max = min;
                _i = j + 1;
                return true;
            }

            if (j < _src.Length && _src[j] == ',')
            {
                j++;
                if (j < _src.Length && _src[j] == '}')
                {
                    max = int.MaxValue;
                    _i = j + 1;
                    return true;
                }

                long b;
                if (!ReadNumber(ref j, out b)) return false;
                if (j >= _src.Length || _src[j] != '}') return false;
                if (b < a) return false;
                max = (int)b;
                _i = j + 1;
                return true;
            }

            return false;
        }

        private bool ReadNumber(ref int j, out long value)
        {
            value = 0;
            int start = j;
            while (j < _src.Length && _src[j] >= '0' && _src[j] <= '9')
            {
                value = value * 10 + (_src[j] - '0');
                if (value > 100000) return false;
                j++;
            }
            return j > start;
        }

        private RegexNode ParseAtom()
        {
            int pos = _i;
            char c = Cur;
            switch (c)
            {
                case '(':
                    {
                        _i++;
                        RegexNode inner = ParseAlternation();
                        if (End || Cur != ')')
                            throw new RegexSyntaxException("Не закрыта скобка '('", pos);
                        _i++;
                        return inner;
                    }
                case '[':
                    return ParseClass();
                case '.':
                    _i++;
                    return new AnyCharNode();
                case '^':
                    _i++;
                    return new AnchorNode(true);
                case '$':
                    _i++;
                    return new AnchorNode(false);
                case '\\':
                    return ParseEscape();
                case '*':
                case '+':
                case '?':
                case '{':
                    throw new RegexSyntaxException("Квантификатор '" + c + "' не к чему применять", pos);
                default:
                    _i++;
                    return new LiteralNode(c);
            }
        }

        /// <summary>Разбирает escape-последовательность: \d \w \s \n \t \. и т. п.</summary>
        private CharNode ParseEscape()
        {
            int pos = _i;
            _i++; // пропускаем '\'
            if (End)
                throw new RegexSyntaxException("Обратная косая черта в конце выражения", pos);

            char c = Cur;
            _i++;
            switch (c)
            {
                case 'd':
                case 'D':
                case 'w':
                case 'W':
                case 's':
                case 'S':
                    return new ShorthandNode(c);
                case 'n': return new LiteralNode('\n');
                case 't': return new LiteralNode('\t');
                case 'r': return new LiteralNode('\r');
                default:
                    if (char.IsLetterOrDigit(c))
                        throw new RegexSyntaxException("Неизвестная escape-последовательность \\" + c, pos);
                    return new LiteralNode(c);
            }
        }

        private RegexNode ParseClass()
        {
            int open = _i;
            _i++; // пропускаем '['

            bool negated = false;
            if (!End && Cur == '^')
            {
                negated = true;
                _i++;
            }

            List<CharNode> items = new List<CharNode>();
            while (true)
            {
                if (End)
                    throw new RegexSyntaxException("Не закрыта квадратная скобка '['", open);
                if (Cur == ']') break;

                CharNode first = ParseClassChar();
                LiteralNode from = first as LiteralNode;

                if (from != null && _i + 1 < _src.Length && Cur == '-' && _src[_i + 1] != ']')
                {
                    int dashPos = _i;
                    _i++; // пропускаем '-'
                    LiteralNode to = ParseClassChar() as LiteralNode;
                    if (to == null || to.Value < from.Value)
                        throw new RegexSyntaxException("Некорректный диапазон в классе символов", dashPos);
                    items.Add(new RangeNode(from.Value, to.Value));
                }
                else
                {
                    items.Add(first);
                }
            }
            _i++; // пропускаем ']'

            if (items.Count == 0)
                throw new RegexSyntaxException("Пустой класс символов []", open);

            return new CharClassNode(negated, items);
        }

        private CharNode ParseClassChar()
        {
            if (Cur == '\\') return ParseEscape();
            char c = Cur;
            _i++;
            return new LiteralNode(c);
        }
    }
}
