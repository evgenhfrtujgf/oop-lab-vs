using System;
using System.Collections.Generic;

namespace RegexHelper
{
    /// <summary>
    /// Базовый узел дерева разбора регулярного выражения.
    /// Match пытается сопоставить узел со строкой, начиная с позиции pos.
    /// При успехе вызывает next(конечная позиция); если next вернул false,
    /// узел откатывается и пробует другие варианты (перебор с возвратом).
    /// </summary>
    public abstract class RegexNode
    {
        public abstract bool Match(string text, int pos, Func<int, bool> next);
    }

    /// <summary>Узел, который сопоставляется ровно с одним символом.</summary>
    public abstract class CharNode : RegexNode
    {
        public abstract bool Accepts(char c);

        public override bool Match(string text, int pos, Func<int, bool> next)
        {
            return pos < text.Length && Accepts(text[pos]) && next(pos + 1);
        }
    }

    /// <summary>Обычный символ, например a.</summary>
    public class LiteralNode : CharNode
    {
        public char Value { get; private set; }

        public LiteralNode(char value) { Value = value; }

        public override bool Accepts(char c) { return c == Value; }
    }

    /// <summary>Точка: любой символ, кроме перевода строки.</summary>
    public class AnyCharNode : CharNode
    {
        public override bool Accepts(char c) { return c != '\n'; }
    }

    /// <summary>Диапазон символов внутри класса, например a-z.</summary>
    public class RangeNode : CharNode
    {
        private readonly char _from;
        private readonly char _to;

        public RangeNode(char from, char to) { _from = from; _to = to; }

        public override bool Accepts(char c) { return c >= _from && c <= _to; }
    }

    /// <summary>Сокращения \d \D \w \W \s \S.</summary>
    public class ShorthandNode : CharNode
    {
        private readonly char _kind;

        public ShorthandNode(char kind) { _kind = kind; }

        public override bool Accepts(char c)
        {
            switch (_kind)
            {
                case 'd': return IsDigit(c);
                case 'D': return !IsDigit(c);
                case 'w': return IsWord(c);
                case 'W': return !IsWord(c);
                case 's': return char.IsWhiteSpace(c);
                default: return !char.IsWhiteSpace(c); // 'S'
            }
        }

        private static bool IsDigit(char c) { return c >= '0' && c <= '9'; }

        private static bool IsWord(char c) { return char.IsLetterOrDigit(c) || c == '_'; }
    }

    /// <summary>Класс символов [abc], [a-z0-9], [^abc].</summary>
    public class CharClassNode : CharNode
    {
        private readonly bool _negated;
        private readonly List<CharNode> _items;

        public CharClassNode(bool negated, List<CharNode> items)
        {
            _negated = negated;
            _items = items;
        }

        public override bool Accepts(char c)
        {
            bool found = false;
            foreach (CharNode item in _items)
            {
                if (item.Accepts(c)) { found = true; break; }
            }
            return found != _negated;
        }
    }

    /// <summary>Якоря: ^ (начало строки) и $ (конец строки).</summary>
    public class AnchorNode : RegexNode
    {
        private readonly bool _atStart;

        public AnchorNode(bool atStart) { _atStart = atStart; }

        public override bool Match(string text, int pos, Func<int, bool> next)
        {
            bool ok = _atStart ? pos == 0 : pos == text.Length;
            return ok && next(pos);
        }
    }

    /// <summary>Последовательность узлов: abc.</summary>
    public class SequenceNode : RegexNode
    {
        private readonly List<RegexNode> _items;

        public SequenceNode(List<RegexNode> items) { _items = items; }

        public override bool Match(string text, int pos, Func<int, bool> next)
        {
            return MatchFrom(0, text, pos, next);
        }

        private bool MatchFrom(int index, string text, int pos, Func<int, bool> next)
        {
            if (index == _items.Count) return next(pos);
            return _items[index].Match(text, pos, p => MatchFrom(index + 1, text, p, next));
        }
    }

    /// <summary>Альтернатива: a|b|c.</summary>
    public class AlternationNode : RegexNode
    {
        private readonly List<RegexNode> _alternatives;

        public AlternationNode(List<RegexNode> alternatives) { _alternatives = alternatives; }

        public override bool Match(string text, int pos, Func<int, bool> next)
        {
            foreach (RegexNode alt in _alternatives)
            {
                if (alt.Match(text, pos, next)) return true;
            }
            return false;
        }
    }

    /// <summary>Квантификатор: * + ? {n} {n,} {n,m} (жадный).</summary>
    public class QuantifierNode : RegexNode
    {
        private readonly RegexNode _inner;
        private readonly int _min;
        private readonly int _max;

        public QuantifierNode(RegexNode inner, int min, int max)
        {
            _inner = inner;
            _min = min;
            _max = max;
        }

        public override bool Match(string text, int pos, Func<int, bool> next)
        {
            return Repeat(text, pos, 0, next);
        }

        private bool Repeat(string text, int pos, int count, Func<int, bool> next)
        {
            if (count < _max)
            {
                bool ok = _inner.Match(text, pos, p =>
                {
                    // пустая итерация сверх минимума бесполезна и привела бы к зацикливанию
                    if (p == pos && count >= _min) return false;
                    return Repeat(text, p, count + 1, next);
                });
                if (ok) return true;
            }
            return count >= _min && next(pos);
        }
    }
}
