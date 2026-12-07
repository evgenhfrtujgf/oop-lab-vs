using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace RegexHelper
{
    public class MainForm : Form
    {
        private readonly TextBox _patternBox = new TextBox();
        private readonly RichTextBox _textBox = new RichTextBox();
        private readonly Button _checkButton = new Button();
        private readonly Label _resultLabel = new Label();

        public MainForm()
        {
            Text = "Помощник проверки регулярных выражений";
            ClientSize = new Size(640, 420);
            MinimumSize = new Size(480, 320);
            Font = new Font("Segoe UI", 10);

            Label patternLabel = new Label();
            patternLabel.Text = "Выражение:";
            patternLabel.AutoSize = true;
            patternLabel.Location = new Point(12, 12);

            _patternBox.Location = new Point(12, 36);
            _patternBox.Width = 616;
            _patternBox.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            Label textLabel = new Label();
            textLabel.Text = "Строка (текст):";
            textLabel.AutoSize = true;
            textLabel.Location = new Point(12, 72);

            _textBox.Location = new Point(12, 96);
            _textBox.Size = new Size(616, 220);
            _textBox.DetectUrls = false;
            _textBox.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;

            _checkButton.Text = "Проверить";
            _checkButton.Location = new Point(12, 328);
            _checkButton.Size = new Size(160, 34);
            _checkButton.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            _checkButton.Click += OnCheck;

            _resultLabel.Location = new Point(184, 328);
            _resultLabel.Size = new Size(444, 34);
            _resultLabel.TextAlign = ContentAlignment.MiddleLeft;
            _resultLabel.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;

            Controls.Add(patternLabel);
            Controls.Add(_patternBox);
            Controls.Add(textLabel);
            Controls.Add(_textBox);
            Controls.Add(_checkButton);
            Controls.Add(_resultLabel);

            AcceptButton = _checkButton;
        }

        private void OnCheck(object sender, EventArgs e)
        {
            ClearHighlight();
            string pattern = _patternBox.Text;
            string text = _textBox.Text;

            if (pattern.Length == 0)
            {
                SetResult("Выражение не введено", Color.DarkOrange);
                Warn("Введена пустая строка вместо выражения. Введите выражение.");
                return;
            }

            PatternMatcher matcher;
            try
            {
                matcher = new PatternMatcher(pattern);
            }
            catch (RegexSyntaxException ex)
            {
                SetResult("Это не регулярное выражение", Color.Firebrick);
                Warn("Введённое выражение не является регулярным.\n\n" +
                     ex.Message + " (позиция " + (ex.Position + 1) + ").");
                return;
            }

            if (text.Length == 0)
            {
                SetResult("Выражение корректно, но строка пуста", Color.DarkOrange);
                Warn("Введена пустая строка. Введите текст, в котором нужно искать выражение.");
                return;
            }

            List<MatchResult> matches = matcher.FindAll(text);
            if (matches.Count == 0)
            {
                SetResult("Выражение корректно, в строке не найдено", Color.DarkOrange);
                MessageBox.Show(this, "Регулярное выражение в строке отсутствует.",
                    "Результат", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            foreach (MatchResult m in matches)
            {
                _textBox.Select(m.Index, m.Length);
                _textBox.SelectionBackColor = Color.Gold;
            }
            _textBox.Select(0, 0);
            SetResult("Выражение корректно. Найдено совпадений: " + matches.Count, Color.SeaGreen);
        }

        private void ClearHighlight()
        {
            _textBox.SelectAll();
            _textBox.SelectionBackColor = _textBox.BackColor;
            _textBox.Select(0, 0);
            _resultLabel.Text = "";
        }

        private void SetResult(string message, Color color)
        {
            _resultLabel.ForeColor = color;
            _resultLabel.Text = message;
        }

        private void Warn(string message)
        {
            MessageBox.Show(this, message, "Предупреждение",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
