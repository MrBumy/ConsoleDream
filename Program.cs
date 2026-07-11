using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using Spectre.Console;

namespace ConsoleDream
{
    internal class Program
    {
        class LetterState
        {
            public char Character { get; set; }
            public int PrevX { get; set; } = -1;
            public int PrevY { get; set; } = -1;
        }

        static void Main(string[] args)
        {
            Console.Title = "ConsoleDream";
            Console.OutputEncoding = Encoding.UTF8;

            int state = 0;
            int selectedLang = 1; // 0 = English, 1 = Русский
            int selectedMode = 0;
            int selectedColor = 0;

            var letters = new List<LetterState>();

            // Главный цикл машины состояний
            while (state >= 0)
            {
                if (state == 0) // ШАГ 1: Выбор языка
                {
                    string[] langOptions = { "English", "Русский" };
                    int res = ShowMenu("Language / Язык (ESC - exit, Enter - select):", langOptions, selectedLang, null);

                    if (res == -1)
                    {
                        state = -1; // Выход из программы
                        break;
                    }
                    else
                    {
                        selectedLang = res;
                        state = 1;
                    }
                }
                else if (state == 1) // ШАГ 2: Ввод текста
                {
                    Console.Clear();
                    Console.CursorVisible = true;
                    AnsiConsole.MarkupLine(GetUIString("InputPrompt", selectedLang));

                    string input = Console.ReadLine()?.Trim();

                    // Если ввели exit или пусто — возвращаемся к выбору языка
                    if (string.IsNullOrEmpty(input) || input.ToLower() == "exit")
                    {
                        state = 0;
                        continue;
                    }

                    if (input.Length < 3) input = input.PadRight(10, ' ');

                    letters.Clear();
                    for (int i = 0; i < input.Length; i++)
                    {
                        letters.Add(new LetterState { Character = input[i] });
                    }

                    Console.CursorVisible = false;
                    state = 2;
                }
                else if (state == 2) // ШАГ 3: Выбор режима с предпоказом
                {
                    ResetLetters(letters);
                    string[] modes = GetModes(selectedLang);

                    int res = ShowMenu(GetUIString("ModeTitle", selectedLang), modes, selectedMode, (selIndex, time) =>
                    {
                        var colorsList = GetColors(selectedLang);
                        var (c1, c2) = GetColorsParsed(colorsList[selectedColor]);
                        DrawWord(letters, modes[selIndex], c1, c2, time);
                    });

                    if (res == -1) state = 1; // Назад к вводу текста
                    else { selectedMode = res; state = 3; }
                }
                else if (state == 3) // ШАГ 4: Выбор цвета с предпоказом
                {
                    ResetLetters(letters);
                    string[] modes = GetModes(selectedLang);
                    string[] colorsList = GetColors(selectedLang);

                    int res = ShowMenu(GetUIString("ColorTitle", selectedLang), colorsList, selectedColor, (selIndex, time) =>
                    {
                        var (c1, c2) = GetColorsParsed(colorsList[selIndex]);
                        DrawWord(letters, modes[selectedMode], c1, c2, time);
                    });

                    if (res == -1) state = 2; // Назад к режимам
                    else { selectedColor = res; state = 4; }
                }
                else if (state == 4) // ШАГ 5: Полноэкранная анимация
                {
                    ResetLetters(letters);
                    string[] modes = GetModes(selectedLang);
                    string[] colorsList = GetColors(selectedLang);

                    RunFullAnimation(letters, modes[selectedMode], colorsList[selectedColor], selectedLang);

                    state = 2; // Возврат к режимам после нажатия ESC
                }
            }

            // Финальное сообщение при выходе
            Console.Clear();
            Console.CursorVisible = true;
            if (selectedLang == 0) AnsiConsole.MarkupLine("[bold green]Thanks for playing! 🌟[/]");
            else AnsiConsole.MarkupLine("[bold green]Спасибо за игру! 🌟[/]");
        }

        // --- ДВИЖОК МЕНЮ ---
        static int ShowMenu(string title, string[] options, int defaultIndex, Action<int, float> drawPreview)
        {
            int selected = defaultIndex;
            float time = 0;
            Console.Clear();

            while (true)
            {
                // Отрисовка текста меню
                Console.SetCursorPosition(0, 0);
                Console.Write(new string(' ', Console.WindowWidth - 1));
                Console.SetCursorPosition(0, 0);
                AnsiConsole.MarkupLine($"[bold green]{title}[/]");

                for (int i = 0; i < options.Length; i++)
                {
                    Console.SetCursorPosition(0, i + 1);
                    Console.Write(new string(' ', Console.WindowWidth - 1));
                    Console.SetCursorPosition(0, i + 1);

                    if (i == selected)
                        AnsiConsole.Markup($"[bold cyan]> {options[i]}[/]");
                    else
                        AnsiConsole.Markup($"  {options[i]}");
                }

                // Отрисовка предпросмотра (если есть)
                if (drawPreview != null)
                {
                    drawPreview(selected, time);
                }

                time += 0.05f;

                // Обработка клавиш без блокировки потока
                while (Console.KeyAvailable)
                {
                    var key = Console.ReadKey(true).Key;
                    if (key == ConsoleKey.UpArrow)
                    {
                        selected--;
                        if (selected < 0) selected = options.Length - 1;
                    }
                    else if (key == ConsoleKey.DownArrow)
                    {
                        selected++;
                        if (selected >= options.Length) selected = 0;
                    }
                    else if (key == ConsoleKey.Enter) return selected;
                    else if (key == ConsoleKey.Escape) return -1;
                }

                Thread.Sleep(50);
            }
        }

        // --- ПОЛНОЭКРАННАЯ АНИМАЦИЯ ---
        static void RunFullAnimation(List<LetterState> letters, string mode, string colorScheme, int lang)
        {
            float time = 0;
            Console.Clear();
            var (c1, c2) = GetColorsParsed(colorScheme);
            string runningText = GetUIString("Running", lang);

            while (true)
            {
                Console.SetCursorPosition(0, 0);
                AnsiConsole.Markup(runningText);

                DrawWord(letters, mode, c1, c2, time);
                time += 0.05f;

                if (Console.KeyAvailable)
                {
                    if (Console.ReadKey(true).Key == ConsoleKey.Escape)
                        break;
                }

                Thread.Sleep(50);
            }
        }

        // --- ФИЗИКА И ОТРИСОВКА ---
        static void DrawWord(List<LetterState> letters, string mode, string color1, string color2, float time)
        {
            int centerY = Console.WindowHeight / 2 + 2;
            int centerX = (Console.WindowWidth - letters.Count) / 2;
            if (centerX < 0) centerX = 0;

            foreach (var letter in letters)
            {
                if (letter.PrevX != -1 && letter.PrevY != -1)
                {
                    if (letter.PrevX < Console.WindowWidth && letter.PrevY < Console.WindowHeight)
                    {
                        Console.SetCursorPosition(letter.PrevX, letter.PrevY);
                        Console.Write(" ");
                    }
                }
            }

            for (int i = 0; i < letters.Count; i++)
            {
                var letter = letters[i];
                float offsetX = 0, offsetY = 0;

                if (mode.Contains("Wave"))
                {
                    offsetY = (float)(Math.Sin(time * 2.5 + i * 0.4) * 2.5 + Math.Sin(time * 1.5) * 1.0);
                }
                else if (mode.Contains("Orbit"))
                {
                    offsetX = (float)Math.Cos(time * 3.0 + i * 0.5) * 5.0f;
                    offsetY = (float)Math.Sin(time * 3.0 + i * 0.5) * 2.5f;
                }
                else if (mode.Contains("Pulse"))
                {
                    float beat = (float)Math.Pow(Math.Abs(Math.Sin(time * 3.0)), 12);
                    float centerDist = i - (letters.Count - 1) / 2f;
                    offsetX = centerDist * beat * 2.0f;
                    offsetY = -beat * 2.0f;
                }
                else if (mode.Contains("Snake"))
                {
                    offsetX = (float)Math.Sin(time * 2.0 + i * 0.5) * 10.0f;
                    offsetY = (float)Math.Sin(time * 4.0 + i * 1.0) * 3.0f;
                }
                else if (mode.Contains("Chaos"))
                {
                    offsetX = (float)Math.Sin(time * 20.0 + i * 13.0) * 1.5f;
                    offsetY = (float)Math.Cos(time * 25.0 + i * 17.0) * 1.5f;
                }

                int xPos = centerX + i + (int)Math.Round(offsetX);
                int yPos = centerY + (int)Math.Round(offsetY);

                xPos = Math.Max(0, Math.Min(Console.WindowWidth - 1, xPos));
                yPos = Math.Max(0, Math.Min(Console.WindowHeight - 1, yPos));

                float progress = (float)i / letters.Count;
                float colorPulse = ((float)Math.Sin(time * 4.0 + i * 0.5) + 1) / 2;
                string color = LerpColor(color1, color2, (progress + colorPulse * 0.4f) % 1.0f);

                Console.SetCursorPosition(xPos, yPos);
                AnsiConsole.Markup($"[{color}]{letter.Character}[/]");

                letter.PrevX = xPos;
                letter.PrevY = yPos;
            }

            Console.SetCursorPosition(0, 0);
        }

        static void ResetLetters(List<LetterState> letters)
        {
            foreach (var l in letters)
            {
                l.PrevX = -1;
                l.PrevY = -1;
            }
        }

        // --- ЛОКАЛИЗАЦИЯ СТРОК ---
        static string GetUIString(string key, int lang)
        {
            switch (key)
            {
                case "InputPrompt":
                    if (lang == 0) return "[bold cyan]Enter text for animation (or 'exit' to go back):[/]";
                    return "[bold cyan]Введите текст для анимации (или 'exit' для возврата):[/]";
                case "ModeTitle":
                    if (lang == 0) return "Choose animation mode (ESC - back, Enter - select):";
                    return "Выбери режим анимации (ESC - назад, Enter - выбор):";
                case "ColorTitle":
                    if (lang == 0) return "Choose color scheme (ESC - back, Enter - select):";
                    return "Выбери цветовую схему (ESC - назад, Enter - выбор):";
                case "Running":
                    if (lang == 0) return "[bold yellow]Animation is running! Press ESC to return to menu...[/]";
                    return "[bold yellow]Анимация запущена! Нажми ESC для возврата в меню...[/]";
            }
            return "";
        }

        // --- ЛОКАЛИЗАЦИЯ МАССИВОВ ---
        static string[] GetModes(int lang)
        {
            if (lang == 0) return new[] { "🌊 Wave", "🌀 Orbit", "💓 Pulse", "🐍 Snake", "🌪 Chaos" };
            return new[] { "🌊 Wave (Волна)", "🌀 Orbit (Орбита)", "💓 Pulse (Пульс)", "🐍 Snake (Змейка)", "🌪 Chaos (Хаос)" };
        }

        static string[] GetColors(int lang)
        {
            if (lang == 0) return new[] { "🔥 Cyber (pink/blue)", "🌿 Nature (green)", "🌊 Ocean (blue)", "🌅 Sunset (red/yellow)", "🔮 Magic (purple)", "⭐ Gold" };
            return new[] { "🔥 Cyber (розовый/синий)", "🌿 Nature (зеленый)", "🌊 Ocean (синий)", "🌅 Sunset (красный/желтый)", "🔮 Magic (фиолетовый)", "⭐ Gold (золотой)" };
        }

        // --- ПАРСЕР ЦВЕТОВ ---
        static (string, string) GetColorsParsed(string colorScheme)
        {
            if (colorScheme.Contains("Cyber")) return ("#ff0080", "#00d4ff");
            if (colorScheme.Contains("Nature")) return ("#00ff88", "#66ff00");
            if (colorScheme.Contains("Ocean")) return ("#0088ff", "#00ffcc");
            if (colorScheme.Contains("Sunset")) return ("#ff3300", "#ffcc00");
            if (colorScheme.Contains("Magic")) return ("#8a2be2", "#ff00ff");
            if (colorScheme.Contains("Gold")) return ("#ffd700", "#ff8c00");
            return ("#ffffff", "#888888");
        }

        static string LerpColor(string hex1, string hex2, float t)
        {
            var (r1, g1, b1) = ParseHex(hex1);
            var (r2, g2, b2) = ParseHex(hex2);

            int r = (int)(r1 + (r2 - r1) * t);
            int g = (int)(g1 + (g2 - g1) * t);
            int b = (int)(b1 + (b2 - b1) * t);

            r = Math.Max(0, Math.Min(255, r));
            g = Math.Max(0, Math.Min(255, g));
            b = Math.Max(0, Math.Min(255, b));

            return $"#{r:X2}{g:X2}{b:X2}";
        }

        static (int r, int g, int b) ParseHex(string hex)
        {
            hex = hex.TrimStart('#');
            if (hex.Length != 6) return (255, 255, 255);

            int r = Convert.ToInt32(hex.Substring(0, 2), 16);
            int g = Convert.ToInt32(hex.Substring(2, 2), 16);
            int b = Convert.ToInt32(hex.Substring(4, 2), 16);

            return (r, g, b);
        }
    }
}