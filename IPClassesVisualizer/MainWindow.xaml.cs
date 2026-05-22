using Microsoft.VisualBasic;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace IPClassesVisualizer
{
    public partial class MainWindow : Window
    {
        private Dictionary<string, IPClassInfo> classData = new Dictionary<string, IPClassInfo>();
        private List<GlossaryTerm> glossaryTerms = new List<GlossaryTerm>();

        public MainWindow()
        {
            InitializeComponent();
            InitializeClassData();
            InitializeGlossary();
            Loaded += MainWindow_Loaded;
        }

        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            SelectClass("A");
            IpInput.Text = "192.168.1.100";
            UpdateIPType("192.168.1.100");
            StartMatrixRain();
        }

        private void InitializeClassData()
        {
            classData["A"] = new IPClassInfo { Letter = "A", Range = "1.0.0.0 – 126.255.255.255", Mask = "255.0.0.0 (/8)", NetworkBits = 8, HostBits = 24, Networks = "126", Hosts = "16 777 214", Description = "Класс A предназначен для очень больших сетей. Первый бит всегда равен 0.", HeaderColor = (Color)ColorConverter.ConvertFromString("#1565C0") };
            classData["B"] = new IPClassInfo { Letter = "B", Range = "128.0.0.0 – 191.255.255.255", Mask = "255.255.0.0 (/16)", NetworkBits = 16, HostBits = 16, Networks = "16 384", Hosts = "65 534", Description = "Класс B — золотая середина. Первые два бита равны 10.", HeaderColor = (Color)ColorConverter.ConvertFromString("#2E7D32") };
            classData["C"] = new IPClassInfo { Letter = "C", Range = "192.0.0.0 – 223.255.255.255", Mask = "255.255.255.0 (/24)", NetworkBits = 24, HostBits = 8, Networks = "2 097 152", Hosts = "254", Description = "Самый распространённый класс. Первые три бита равны 110.", HeaderColor = (Color)ColorConverter.ConvertFromString("#EF6C00") };
            classData["D"] = new IPClassInfo { Letter = "D", Range = "224.0.0.0 – 239.255.255.255", Mask = "— (Multicast)", NetworkBits = 0, HostBits = 0, Networks = "—", Hosts = "—", Description = "Класс D используется для групповой рассылки (multicast).", HeaderColor = (Color)ColorConverter.ConvertFromString("#7B1FA2") };
            classData["E"] = new IPClassInfo { Letter = "E", Range = "240.0.0.0 – 255.255.255.255", Mask = "— (Зарезервировано)", NetworkBits = 0, HostBits = 0, Networks = "—", Hosts = "—", Description = "Класс E зарезервирован для экспериментов.", HeaderColor = (Color)ColorConverter.ConvertFromString("#C62828") };
        }

        private void SelectClass(string letter)
        {
            if (!classData.TryGetValue(letter, out var info)) return;

            ClassLetterText.Text = info.Letter;
            ClassNameText.Text = $"Класс {info.Letter}";
            ClassColorHeader.Background = new SolidColorBrush(info.HeaderColor);

            RangeText.Text = info.Range;
            MaskText.Text = info.Mask;
            NetworkBitsText.Text = info.NetworkBits > 0 ? $"{info.NetworkBits} бит" : "—";
            HostBitsText.Text = info.HostBits > 0 ? $"{info.HostBits} бит" : "—";
            NetworksText.Text = info.Networks;
            HostsText.Text = info.Hosts;
            DescriptionText.Text = info.Description;

            IPTypeBadge.Visibility = Visibility.Collapsed;
            IPTypeExplanation.Text = "";

            UpdateBitDiagram(letter, info);
            HighlightSelectedCard(letter);
        }

        private void UpdateIPType(string ip)
        {
            try
            {
                var parts = ip.Split('.');
                int first = int.Parse(parts[0]);
                int second = parts.Length > 1 ? int.Parse(parts[1]) : 0;

                string type;
                string explanation;
                Color badgeColor;

                if (first == 10 || (first == 172 && second >= 16 && second <= 31) || (first == 192 && second == 168))
                {
                    type = "ЧАСТНЫЙ (Private)";
                    explanation = "Используется только внутри локальной сети. Не маршрутизируется в Интернете.";
                    badgeColor = Color.FromRgb(46, 125, 50);
                }
                else if (first == 127)
                {
                    type = "LOOPBACK";
                    explanation = "Служебный адрес для тестирования (localhost).";
                    badgeColor = Color.FromRgb(106, 27, 154);
                }
                else if (first >= 224 && first <= 239)
                {
                    type = "MULTICAST";
                    explanation = "Специальный адрес для групповой рассылки.";
                    badgeColor = Color.FromRgb(123, 31, 162);
                }
                else
                {
                    type = "ПУБЛИЧНЫЙ (Public)";
                    explanation = "Уникальный адрес в глобальной сети Интернет.";
                    badgeColor = Color.FromRgb(21, 101, 192);
                }

                IPTypeText.Text = type;
                IPTypeBadge.Background = new SolidColorBrush(badgeColor);
                IPTypeExplanation.Text = explanation;
                IPTypeBadge.Visibility = Visibility.Visible;
            }
            catch
            {
                IPTypeBadge.Visibility = Visibility.Collapsed;
            }
        }

        private void Analyze_Click(object sender, RoutedEventArgs e)
        {
            string ip = IpInput.Text.Trim();
            if (string.IsNullOrWhiteSpace(ip)) return;

            try
            {
                var parts = ip.Split('.');
                if (parts.Length != 4) throw new Exception();
                int first = int.Parse(parts[0]);
                if (first < 0 || first > 255) throw new Exception();

                string cls = first switch
                {
                    < 128 => "A",
                    < 192 => "B",
                    < 224 => "C",
                    < 240 => "D",
                    _ => "E"
                };

                SelectClass(cls);
                UpdateIPType(ip);
                this.Title = $"🌐 IP {ip} → Класс {cls}";
            }
            catch
            {
                MessageBox.Show("Неверный формат IP-адреса!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void RandomIp_Click(object sender, RoutedEventArgs e)
        {
            var rand = new Random();
            string ip = $"{rand.Next(0, 256)}.{rand.Next(0, 256)}.{rand.Next(0, 256)}.{rand.Next(0, 256)}";
            IpInput.Text = ip;
            Analyze_Click(null, null);
        }

        private void Card_Click(object sender, MouseButtonEventArgs e)
        {
            if (sender is Border border && border.Tag is string letter)
                SelectClass(letter);
        }

        private void UpdateBitDiagram(string letter, IPClassInfo info)
        {
            BitVisualPanel.Children.Clear();
            int networkBits = info.NetworkBits;
            Color netColor = info.HeaderColor;
            Color hostColor = Color.FromRgb(189, 189, 189);

            for (int octet = 0; octet < 4; octet++)
            {
                var container = new StackPanel { Margin = new Thickness(6, 0, 6, 0) };
                container.Children.Add(new TextBlock
                {
                    Text = $"Октет {octet + 1}",
                    FontSize = 12,                        
                    FontWeight = FontWeights.Bold,
                    Foreground = new SolidColorBrush(Color.FromRgb(0, 255, 65)),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Margin = new Thickness(0, 0, 0, 5)
                });

                var grid = new UniformGrid { Columns = 8, Width = 120 };
                for (int bit = 0; bit < 8; bit++)
                {
                    int globalBit = (3 - octet) * 8 + (7 - bit);
                    bool isNetwork = globalBit < networkBits && networkBits > 0;

                    var box = new Border
                    {
                        Width = 15,
                        Height = 15,
                        Margin = new Thickness(1.5),
                        CornerRadius = new CornerRadius(2),
                        Background = new SolidColorBrush(isNetwork ? netColor : hostColor),
                        ToolTip = $"Бит {globalBit} ({(isNetwork ? "сеть" : "хост")})"
                    };
                    if (letter == "D" || letter == "E") box.Background = new SolidColorBrush(netColor);
                    grid.Children.Add(box);
                }
                container.Children.Add(grid);
                BitVisualPanel.Children.Add(container);
            }
        }

        private void HighlightSelectedCard(string letter)
        {
            foreach (var child in CardsWrapPanel.Children)
            {
                if (child is Border b && b.Tag is string tag)
                {
                    if (tag == letter)
                    {
                        b.BorderThickness = new Thickness(4);
                        b.BorderBrush = new SolidColorBrush(Colors.DarkBlue);
                    }
                    else
                    {
                        b.BorderThickness = new Thickness(2.5);
                        if (tag == "A") b.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#1565C0"));
                        else if (tag == "B") b.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#2E7D32"));
                        else if (tag == "C") b.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#EF6C00"));
                        else if (tag == "D") b.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#7B1FA2"));
                        else if (tag == "E") b.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#C62828"));
                    }
                }
            }
        }

                                                                         // ==================== БАЗА ЗНАНИЙ ====================
        private void InitializeGlossary()
        {
            string filePath = "glossary.json";

            if (File.Exists(filePath))
            {
                try
                {
                    string json = File.ReadAllText(filePath);
                    glossaryTerms = JsonSerializer.Deserialize<List<GlossaryTerm>>(json) ?? new List<GlossaryTerm>();
                }
                catch
                {
                    glossaryTerms = new List<GlossaryTerm>();
                }
            }
            else
            {
                glossaryTerms = new List<GlossaryTerm>
        {
            new GlossaryTerm { Term = "IP-адрес", Category = "Основы", Description = "Уникальный числовой идентификатор устройства в сети. Состоит из 4 октетов (например, 192.168.1.1).", Example = "192.168.0.1 — адрес вашего роутера" },
            new GlossaryTerm { Term = "Класс IP-адреса", Category = "Классификация", Description = "Разделение IP-адресов на классы A, B, C, D, E в зависимости от первых битов. Определяет размер сети и количество хостов.", Example = "Класс C — самый популярный для домашних сетей" },
            new GlossaryTerm { Term = "Маска подсети", Category = "Сети", Description = "Определяет, какая часть IP-адреса относится к сети, а какая — к хосту. Записывается как 255.255.255.0 или /24.", Example = "/24 = 255.255.255.0" },
            new GlossaryTerm { Term = "Private IP", Category = "Типы адресов", Description = "Частный IP-адрес, используемый только внутри локальной сети. Не маршрутизируется в Интернете.", Example = "192.168.1.100 — типичный домашний адрес" },
            new GlossaryTerm { Term = "Public IP", Category = "Типы адресов", Description = "Публичный IP-адрес, уникальный в глобальной сети Интернет.", Example = "8.8.8.8 — публичный DNS Google" },
            new GlossaryTerm { Term = "CIDR", Category = "Сети", Description = "Classless Inter-Domain Routing — современный способ записи маски подсети.", Example = "192.168.1.0/24" },
            new GlossaryTerm { Term = "Loopback", Category = "Специальные адреса", Description = "Служебный адрес 127.0.0.1 (localhost).", Example = "ping 127.0.0.1" },
            new GlossaryTerm { Term = "Multicast", Category = "Специальные адреса", Description = "Групповая рассылка. Один отправитель — много получателей.", Example = "Видеоконференции, IPTV" },
            new GlossaryTerm { Term = "Broadcast", Category = "Сети", Description = "Широковещательный адрес (обычно заканчивается на .255).", Example = "192.168.1.255" },
            new GlossaryTerm { Term = "Default Gateway", Category = "Сети", Description = "Шлюз по умолчанию (обычно ваш роутер).", Example = "192.168.1.1" },
            new GlossaryTerm { Term = "DNS", Category = "Службы", Description = "Domain Name System — переводит доменные имена в IP-адреса.", Example = "8.8.8.8 — публичный DNS Google" },
            new GlossaryTerm { Term = "DHCP", Category = "Службы", Description = "Автоматически выдаёт IP-адреса устройствам в сети.", Example = "Ваш роутер раздаёт адреса по DHCP" }
        };
                SaveGlossary();
            }

            TermsListBox.ItemsSource = glossaryTerms;
        }

        private void SaveGlossary()
        {
            string filePath = "glossary.json";
            var options = new JsonSerializerOptions { WriteIndented = true };
            string json = JsonSerializer.Serialize(glossaryTerms, options);
            File.WriteAllText(filePath, json);
        }

        private void AddTerm_Click(object sender, RoutedEventArgs e)
        {
            var term = new GlossaryTerm
            {
                Term = Microsoft.VisualBasic.Interaction.InputBox("Введите термин:", "Новый термин", ""),
                Category = Microsoft.VisualBasic.Interaction.InputBox("Категория:", "Категория", "Основы"),
                Description = Microsoft.VisualBasic.Interaction.InputBox("Описание:", "Описание", ""),
                Example = Microsoft.VisualBasic.Interaction.InputBox("Пример (можно оставить пустым):", "Пример", "")
            };

            if (!string.IsNullOrWhiteSpace(term.Term))
            {
                glossaryTerms.Add(term);
                TermsListBox.ItemsSource = null;
                TermsListBox.ItemsSource = glossaryTerms;
                SaveGlossary();
            }
        }

        private void DeleteTerm_Click(object sender, RoutedEventArgs e)
        {
            if (TermsListBox.SelectedItem is GlossaryTerm term)
            {
                if (MessageBox.Show($"Удалить термин «{term.Term}»?", "Подтверждение",
                    MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                {
                    glossaryTerms.Remove(term);
                    TermsListBox.ItemsSource = null;
                    TermsListBox.ItemsSource = glossaryTerms;
                    SaveGlossary();
                }
            }
        }

        private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            string search = SearchBox.Text.ToLower();
            if (string.IsNullOrWhiteSpace(search))
            {
                TermsListBox.ItemsSource = glossaryTerms;
            }
            else
            {
                TermsListBox.ItemsSource = glossaryTerms
                    .Where(t => t.Term.ToLower().Contains(search) || t.Description.ToLower().Contains(search))
                    .ToList();
            }
        }

        private void TermsListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (TermsListBox.SelectedItem is GlossaryTerm term)
            {
                TermTitle.Text = term.Term;
                TermCategory.Text = term.Category;
                TermDescription.Text = term.Description;

                if (!string.IsNullOrEmpty(term.Example))
                {
                    TermExample.Text = term.Example;
                    TermExamplePanel.Visibility = Visibility.Visible;
                }
                else
                {
                    TermExamplePanel.Visibility = Visibility.Collapsed;
                }
            }
        }

        private void StartMatrixRain()
        {
            var rand = new Random();
            string chars = "01アイウエオカキクケコサシスセソタチツテトナニヌネノハヒフヘホマミムメモヤユヨラリルレロワヲン0123456789йцукенгшщзхъфывапролдячсмитьqwertyuiop[]asdfghjkl;'zxcvbnm,./";

            for (int i = 0; i < 325; i++)
            {
                var tb = new TextBlock
                {
                    Text = chars[rand.Next(chars.Length)].ToString(),
                    FontSize = rand.Next(12, 18),
                    Foreground = new SolidColorBrush(Color.FromRgb(0, 255, 65)),
                    Opacity = rand.NextDouble() * 0.65 + 0.25
                };

                Canvas.SetLeft(tb, rand.Next(0, (int)MatrixRainCanvas.ActualWidth));
                Canvas.SetTop(tb, rand.Next(-900, 0));
                MatrixRainCanvas.Children.Add(tb);

                var anim = new DoubleAnimation
                {
                    From = Canvas.GetTop(tb),
                    To = MatrixRainCanvas.ActualHeight + 80,
                    Duration = TimeSpan.FromSeconds(rand.Next(6, 13)),
                    RepeatBehavior = RepeatBehavior.Forever
                };

                tb.BeginAnimation(Canvas.TopProperty, anim);
            }
        }

        public class IPClassInfo
        {
            public string Letter { get; set; }
            public string Range { get; set; }
            public string Mask { get; set; }
            public int NetworkBits { get; set; }
            public int HostBits { get; set; }
            public string Networks { get; set; }
            public string Hosts { get; set; }
            public string Description { get; set; }
            public Color HeaderColor { get; set; }
        }

        public class GlossaryTerm
        {
            public string Term { get; set; }
            public string Category { get; set; }
            public string Description { get; set; }
            public string Example { get; set; }
        }
    }
}