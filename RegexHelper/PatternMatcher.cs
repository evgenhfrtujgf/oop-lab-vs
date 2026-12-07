using System.Collections.Generic;

namespace RegexHelper
{
    /// <summary>Найденное совпадение: позиция и длина в исходной строке.</summary>
    public struct MatchResult
    {
        public int Index;
        public int Length;

        public MatchResult(int index, int length)
        {
            Index = index;
            Length = length;
        }
    }

    /// <summary>
    /// Проверяет выражение и ищет его вхождения в тексте (без System.Text.RegularExpressions).
    /// </summary>
    public class PatternMatcher
    {
        private readonly RegexNode _root;

        /// <summary>Бросает RegexSyntaxException, если pattern не является регулярным выражением.</summary>
        public PatternMatcher(string pattern)
        {
            _root = RegexParser.Parse(pattern);
        }

        /// <summary>Все непересекающиеся непустые совпадения слева направо.</summary>
        public List<MatchResult> FindAll(string text)
        {
            List<MatchResult> result = new List<MatchResult>();
            int start = 0;
            while (start < text.Length)
            {
                int begin = start;
                int end = -1;
                bool found = _root.Match(text, begin, p =>
                {
                    if (p == begin) return false; // пустые совпадения не учитываем
                    end = p;
                    return true;
                });

                if (found)
                {
                    result.Add(new MatchResult(begin, end - begin));
                    start = end;
                }
                else
                {
                    start++;
                }
            }
            return result;
        }
    }
}
