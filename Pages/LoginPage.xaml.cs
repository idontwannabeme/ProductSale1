using ProductSale1.Data;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.IO;
using System.Windows.Threading;

namespace ProductSale1.Pages
{
    public partial class LoginPage : Page
    {
        private int failedAttempts = 0;
        private int puzzleAttempts = 0;
        private const int MAX_ATTEMPTS = 3;
        private List<string> blockedUsers = new List<string>();
        private Dictionary<Rectangle, Point> correctPositions = new Dictionary<Rectangle, Point>();
        private Random random = new Random();
        private bool captchaRequired = false;

        // Храним оригинальные кисти для сброса
        private Dictionary<string, Brush> originalBrushes = new Dictionary<string, Brush>();

        public LoginPage()
        {
            InitializeComponent();
        }

        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            TxtBlockStatus.Visibility = Visibility.Collapsed;
            CaptchaBorder.Visibility = Visibility.Collapsed;
        }

        private void BtnReg_Click(object sender, RoutedEventArgs e)
        {
            FrameApp.frmObj.Navigate(new PageRegistration());
        }

        private void BtnLogin_Click(object sender, RoutedEventArgs e)
        {
            string login = TxbLogin.Text.Trim();
            string password = PsbPassword.Password;

            if (blockedUsers.Contains(login))
            {
                TxtBlockStatus.Text = "Вы заблокированы. Обратитесь к администратору.";
                TxtBlockStatus.Visibility = Visibility.Visible;
                return;
            }

            if (string.IsNullOrEmpty(login) || string.IsNullOrEmpty(password))
            {
                MessageBox.Show("Заполните все поля!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (failedAttempts >= MAX_ATTEMPTS && !captchaRequired)
            {
                captchaRequired = true;
                ShowCaptcha();
                return;
            }

            if (captchaRequired)
            {
                MessageBox.Show("Сначала пройдите проверку капчей!", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            ProcessLogin(login, password);
        }

        private void ProcessLogin(string login, string password)
        {
            try
            {
                var userObj = OdbConnectHelper.entObj.Users.FirstOrDefault(
                    x => x.Login == login && x.Password == password);

                if (userObj == null)
                {
                    failedAttempts++;
                    MessageBox.Show($"Неверный логин или пароль! Попытка {failedAttempts}/{MAX_ATTEMPTS}",
                        "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);

                    if (failedAttempts >= MAX_ATTEMPTS && !captchaRequired)
                    {
                        captchaRequired = true;
                        ShowCaptcha();
                    }
                    return;
                }

                // Успешный вход - сброс всех счетчиков
                failedAttempts = 0;
                puzzleAttempts = 0;
                captchaRequired = false;

                switch (userObj.RoleId)
                {
                    case 1:
                        FrameApp.frmObj.Navigate(new PageAdmin());
                        break;
                    case 2:
                        FrameApp.frmObj.Navigate(new PageUser());
                        break;
                    default:
                        MessageBox.Show("Роль пользователя не определена.", "Ошибка",
                            MessageBoxButton.OK, MessageBoxImage.Error);
                        break;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ShowCaptcha()
        {
            CaptchaBorder.Visibility = Visibility.Visible;
            TxtPuzzleStatus.Text = "Соберите пазл из 4 фрагментов для продолжения";
            TxtPuzzleStatus.Foreground = Brushes.Black;
            puzzleAttempts = 0;
            UpdateAttemptsText();
            InitializePuzzle();
        }

        private void HideCaptcha()
        {
            CaptchaBorder.Visibility = Visibility.Collapsed;
            // НЕ сбрасываем captchaRequired здесь, чтобы пользователь мог ввести данные заново
        }

        private void InitializePuzzle()
        {
            // Полная очистка
            PuzzleCanvas.Children.Clear();
            PiecesPanel.Children.Clear();
            correctPositions.Clear();
            originalBrushes.Clear();

            CreatePuzzlePieces();
        }

        private void CreatePuzzlePieces()
        {
            double pieceWidth = 100;
            double pieceHeight = 75;

            // Правильные позиции для каждого фрагмента
            var positions = new Dictionary<string, Point>
            {
                { "1", new Point(0, 0) },     // Слева сверху
                { "2", new Point(100, 0) },   // Справа сверху
                { "3", new Point(0, 75) },    // Слева снизу
                { "4", new Point(100, 75) }   // Справа снизу
            };

            List<Rectangle> pieces = new List<Rectangle>();

            foreach (var pos in positions)
            {
                string imageNumber = pos.Key;
                Point correctPos = pos.Value;

                Brush pieceBrush = LoadImageBrush(imageNumber);

                Rectangle piece = new Rectangle
                {
                    Width = pieceWidth,
                    Height = pieceHeight,
                    Fill = pieceBrush,
                    Stroke = Brushes.Black,
                    StrokeThickness = 2,
                    Cursor = System.Windows.Input.Cursors.Hand,
                    Tag = imageNumber, // Сохраняем номер изображения
                    Opacity = 1.0 // Полная видимость
                };

                // Сохраняем оригинальную кисть для сброса
                originalBrushes[imageNumber] = pieceBrush;

                piece.MouseLeftButtonDown += Piece_MouseLeftButtonDown;
                piece.MouseMove += Piece_MouseMove;
                piece.MouseLeftButtonUp += Piece_MouseLeftButtonUp;

                pieces.Add(piece);
                correctPositions[piece] = correctPos;
            }

            // Перемешиваем
            ShufflePieces(pieces);

            foreach (var piece in pieces)
            {
                PiecesPanel.Children.Add(piece);
            }
        }

        private Brush LoadImageBrush(string imageNumber)
        {
            try
            {
                // Попробуем несколько возможных путей
                string[] possiblePaths = {
                    System.IO.Path.Combine(Directory.GetCurrentDirectory(), "Images", $"{imageNumber}.png"),
                    System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images", $"{imageNumber}.png"),
                    $"Images/{imageNumber}.png"
                };

                foreach (string imagePath in possiblePaths)
                {
                    if (File.Exists(imagePath))
                    {
                        BitmapImage bitmap = new BitmapImage();
                        bitmap.BeginInit();
                        bitmap.UriSource = new Uri(imagePath);
                        bitmap.EndInit();
                        return new ImageBrush(bitmap);
                    }
                }
            }
            catch (Exception)
            {
                // Просто используем цветной фон вместо сообщения об ошибке
            }

            // Запасной вариант - обычный switch вместо pattern matching
            switch (imageNumber)
            {
                case "1":
                    return new SolidColorBrush(Colors.Red);
                case "2":
                    return new SolidColorBrush(Colors.Green);
                case "3":
                    return new SolidColorBrush(Colors.Blue);
                case "4":
                    return new SolidColorBrush(Colors.Yellow);
                default:
                    return new SolidColorBrush(Colors.Gray);
            }
        }

        private void ShufflePieces(List<Rectangle> pieces)
        {
            int n = pieces.Count;
            while (n > 1)
            {
                n--;
                int k = random.Next(n + 1);
                Rectangle value = pieces[k];
                pieces[k] = pieces[n];
                pieces[n] = value;
            }
        }

        private Rectangle draggedPiece;
        private Point offset;
        private Rectangle dragVisual; // Визуальный элемент для перетаскивания

        private void Piece_MouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            draggedPiece = (Rectangle)sender;
            offset = e.GetPosition(draggedPiece);
            draggedPiece.CaptureMouse();

            // Создаем визуальный элемент для перетаскивания
            dragVisual = new Rectangle
            {
                Width = draggedPiece.Width,
                Height = draggedPiece.Height,
                Fill = draggedPiece.Fill,
                Stroke = draggedPiece.Stroke,
                StrokeThickness = draggedPiece.StrokeThickness,
                Opacity = 0.8, // Полупрозрачность для эффекта перетаскивания
                IsHitTestVisible = false // Чтобы не мешал событиям мыши
            };

            // Добавляем на Canvas
            PuzzleCanvas.Children.Add(dragVisual);

            Point currentPos = e.GetPosition(PuzzleCanvas);
            Canvas.SetLeft(dragVisual, currentPos.X - offset.X);
            Canvas.SetTop(dragVisual, currentPos.Y - offset.Y);
        }

        private void Piece_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
        {
            if (draggedPiece != null && e.LeftButton == System.Windows.Input.MouseButtonState.Pressed)
            {
                Point currentPos = e.GetPosition(PuzzleCanvas);

                // Обновляем позицию визуального элемента
                if (dragVisual != null)
                {
                    Canvas.SetLeft(dragVisual, currentPos.X - offset.X);
                    Canvas.SetTop(dragVisual, currentPos.Y - offset.Y);
                }
            }
        }

        private void Piece_MouseLeftButtonUp(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (draggedPiece != null)
            {
                draggedPiece.ReleaseMouseCapture();

                // Удаляем визуальный элемент перетаскивания
                if (dragVisual != null && PuzzleCanvas.Children.Contains(dragVisual))
                {
                    PuzzleCanvas.Children.Remove(dragVisual);
                    dragVisual = null;
                }

                // Если фрагмент еще не на поле пазла, создаем КОПИЮ и добавляем ее
                if (!PuzzleCanvas.Children.Contains(draggedPiece))
                {
                    // Создаем копию элемента для поля пазла
                    Rectangle puzzlePiece = new Rectangle
                    {
                        Width = draggedPiece.Width,
                        Height = draggedPiece.Height,
                        Fill = draggedPiece.Fill,
                        Stroke = draggedPiece.Stroke,
                        StrokeThickness = draggedPiece.StrokeThickness,
                        Cursor = draggedPiece.Cursor,
                        Tag = draggedPiece.Tag, // Сохраняем номер изображения
                        Opacity = 1.0 // Полная видимость
                    };

                    Point currentPos = e.GetPosition(PuzzleCanvas);
                    Canvas.SetLeft(puzzlePiece, currentPos.X - offset.X);
                    Canvas.SetTop(puzzlePiece, currentPos.Y - offset.Y);

                    PuzzleCanvas.Children.Add(puzzlePiece);

                    // Сохраняем правильную позицию для копии
                    string imageNumber = (string)draggedPiece.Tag;
                    Point correctPos = GetCorrectPosition(imageNumber);
                    correctPositions[puzzlePiece] = correctPos;
                }

                draggedPiece = null;
            }
        }

        private Point GetCorrectPosition(string imageNumber)
        {
            switch (imageNumber)
            {
                case "1": return new Point(0, 0);    // Слева сверху
                case "2": return new Point(100, 0);  // Справа сверху
                case "3": return new Point(0, 75);   // Слева снизу
                case "4": return new Point(100, 75); // Справа снизу
                default: return new Point(0, 0);
            }
        }

        private void BtnCheckPuzzle_Click(object sender, RoutedEventArgs e)
        {
            puzzleAttempts++;
            UpdateAttemptsText();

            if (IsPuzzleCorrect())
            {
                TxtPuzzleStatus.Text = "✓ Пазл собран верно! Теперь вы можете войти в систему.";
                TxtPuzzleStatus.Foreground = Brushes.Green;

                // Сбрасываем счетчик неудачных попыток входа
                failedAttempts = 0;

                // Скрываем капчу и разрешаем ввод данных заново
                var timer = new DispatcherTimer();
                timer.Interval = TimeSpan.FromSeconds(2);
                timer.Tick += (s, args) =>
                {
                    timer.Stop();
                    CaptchaBorder.Visibility = Visibility.Collapsed;
                    captchaRequired = false; // Разрешаем обычный вход

                    // Очищаем поля для нового ввода
                    PsbPassword.Clear();
                    MessageBox.Show("Капча пройдена успешно! Теперь введите логин и пароль заново.",
                        "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                };
                timer.Start();
            }
            else
            {
                TxtPuzzleStatus.Text = "✗ Пазл собран неверно! Попробуйте еще раз.";
                TxtPuzzleStatus.Foreground = Brushes.Red;

                if (puzzleAttempts >= MAX_ATTEMPTS)
                {
                    string login = TxbLogin.Text.Trim();
                    if (!string.IsNullOrEmpty(login))
                    {
                        blockedUsers.Add(login);
                        TxtBlockStatus.Text = "Вы заблокированы. Обратитесь к администратору.";
                        TxtBlockStatus.Visibility = Visibility.Visible;
                    }

                    var timer = new DispatcherTimer();
                    timer.Interval = TimeSpan.FromSeconds(2);
                    timer.Tick += (s, args) =>
                    {
                        timer.Stop();
                        CaptchaBorder.Visibility = Visibility.Collapsed;
                        captchaRequired = true; // Оставляем блокировку
                    };
                    timer.Start();
                }
            }
        }

        private void UpdateAttemptsText()
        {
            TxtAttempts.Text = $"Попытка сборки пазла: {puzzleAttempts}/{MAX_ATTEMPTS}";
        }

        private bool IsPuzzleCorrect()
        {
            if (PuzzleCanvas.Children.Count != 4)
                return false;

            double tolerance = 25.0;

            foreach (var piece in PuzzleCanvas.Children.OfType<Rectangle>())
            {
                Point currentPos = new Point(Canvas.GetLeft(piece), Canvas.GetTop(piece));
                Point correctPos = correctPositions[piece];

                double distanceX = Math.Abs(currentPos.X - correctPos.X);
                double distanceY = Math.Abs(currentPos.Y - correctPos.Y);

                if (distanceX > tolerance || distanceY > tolerance)
                    return false;
            }

            return true;
        }

        private void BtnResetPuzzle_Click(object sender, RoutedEventArgs e)
        {
            // Полностью пересоздаем пазл
            InitializePuzzle();
            TxtPuzzleStatus.Text = "Сброшено. Соберите пазл заново.";
            TxtPuzzleStatus.Foreground = Brushes.Blue;
        }
    }
}