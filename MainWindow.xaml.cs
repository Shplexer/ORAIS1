using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup.Localizer;
using System.Windows.Media;
using Infragistics;
using Infragistics.Controls.Charts;

namespace WpfApp1 {
    public class CustomContourValueResolver : ContourValueResolver {
        public override IEnumerable<double> GetContourValues(Infragistics.IFastItemColumn<double> valueColumn) {
            if (valueColumn == null || valueColumn.Count == 0) {
                return Enumerable.Empty<double>();
            }

            double min = 0;
            double max = 5000;
            int count = 20; // Configurable number of contour levels
            double step = (max - min) / (count * 2);
            double[] contourValues = new double[count * 2];

            for (int i = 0; i < contourValues.Length; i++) {
                contourValues[i] = min + i * step;
            }

            return contourValues;
        }
    }
    public partial class MainWindow : Window {
        public List<DataPoint> DataCollection { get; set; }
        public List<DataPoint> DataCollectionToVisualize { get; set; }

        public List<DataPointXY> TrajectoryPoints { get; set; } // Точки траектории оптимизации

        // Параметры задачи
        private static double A1Min = 1.0;
        private static double A1Max = 10.0;
        private static double A2Min = 1.0;
        private static double A2Max = 10.0;
        private static double A1Start = 2.0;
        private static double A2Start = 3.0;
        private static double TotalProductivityLimit = 5.0; // Ограничение на суммарную производительность
        private static double Precision = 0.1; // Точность решения
        private int ShiftLimit = 100; // Лимит смещений для предотвращения бесконечного цикла
        private const double a = 1;
        private const double a1 = 1;
        private const double beta = 1;
        private const double beta1 = 1;
        private const double mu = 1;
        private const double mu1 = 1;
        private const double N = 2;
        private static double V1 = 11;
        private static double V2 = 7;
        private static double ShiftLength = 8;
        public MainWindow() {
            InitializeComponent();
            TrajectoryPoints = new List<DataPointXY>(); // Инициализация списка точек траектории

            GenerateSeries(A1Min, A1Max, Precision, A2Min, A2Max, Precision);
            Loaded += MainWindow_Loaded;

            // Установка начального состояния при загрузке
            Loaded += (s, e) => {
                // Устанавливаем 14 вариант по умолчанию (как в XAML)
                VarComboBox.SelectedIndex = 4;
            };
        }

        private void MainWindow_Loaded(object sender, RoutedEventArgs e) {
            PopulateCharts();
        }

        private void PopulateCharts() {

            surfaceChart.XMemberPath = "X";
            surfaceChart.YMemberPath = "Y";
            surfaceChart.ZMemberPath = "Z";

            var xLinearAxis = new LinearAxis();
            var yLinearAxis = new LinearAxis();
            var zLinearAxis = new LinearAxis();

            xLinearAxis.Title = "A1";
            yLinearAxis.Title = "A2";
            zLinearAxis.Title = "S(A1, A2)";

            surfaceChart.XAxis = xLinearAxis;
            surfaceChart.YAxis = yLinearAxis;
            surfaceChart.ZAxis = zLinearAxis;

            surfaceChart.ItemsSource = DataCollection;
            Contour.ItemsSource = DataCollectionToVisualize;
            Contour.XAxis.MaximumValue = A1Max + 3;
            Contour.XAxis.MinimumValue = A1Min - 3;
            Contour.YAxis.MaximumValue = A2Max + 3;
            Contour.YAxis.MinimumValue = A2Min - 3;

            Contour.XMemberPath = "X";
            Contour.YMemberPath = "Y";
            Contour.ValueMemberPath = "Z";
            var fillScale = new ValueBrushScale {
                Brushes = new BrushCollection
                {
                    new SolidColorBrush(Colors.Blue),
                    new SolidColorBrush(Colors.Green),
                    new SolidColorBrush(Colors.Yellow),
                    new SolidColorBrush(Colors.Red)
                },
                MinimumValue = 0,
                MaximumValue = 5000,
                IsLogarithmic = false // Ensure linear scaling for better precision
            };
            Contour.FillScale = fillScale;
            Contour.ValueResolver = new CustomContourValueResolver();
            TrajectorySeries.XMemberPath = "X";
            TrajectorySeries.YMemberPath = "Y";
            TrajectorySeries.ItemsSource = TrajectoryPoints;
            ValuesTable.ItemsSource = DataCollection;
            DrawLimits();
        }

        private void GenerateSeries(double xMin, double xMax, double xStep,
                                    double yMin, double yMax, double yStep) {
            var data = new List<DataPoint>();
            var dataToVisualize = new List<DataPoint>();
            var data2 = new List<DataPointXY>();
            for (double x = xMin - 3; x <= xMax + 3; x += xStep) {
                for (double y = yMin - 3; y <= yMax + 3; y += yStep) {
                    double z = GetFunctionResults(x, y);
                    if (x + y <= TotalProductivityLimit && x <= xMax && x >= xMin && y <= yMax && y >= yMin) // Учитываем ограничение
                    {
                        data.Add(new DataPoint { X = x, Y = y, Z = z });
                        data2.Add(new DataPointXY { X = x, Y = y });
                    }
                    dataToVisualize.Add(new DataPoint { X = x, Y = y, Z = z });
                }
            }
            DataCollectionToVisualize = dataToVisualize;
            DataCollection = data;
        }
        private void DrawLimits() {
            // Clear existing data
            LimitA1.ItemsSource = null;
            LimitA2.ItemsSource = null;
            LimitProductivity.ItemsSource = null;

            // Horizontal line for A1 min/max (at Y = A2Min)
            var A1Limits = new List<DataPointXY> {
                new DataPointXY { X = A1Min, Y = A2Min },
                new DataPointXY { X = A1Max, Y = A2Min }
            };

            // Vertical line for A2 min/max (at X = A1Min)
            var A2Limits = new List<DataPointXY> {
                new DataPointXY { X = A1Min, Y = A2Min },
                new DataPointXY { X = A1Min, Y = A2Max }
            };

            var ProductivityLimits = new List<DataPointXY>();
            ProductivityLimits.Add(new DataPointXY { X = TotalProductivityLimit, Y = 0 });
            ProductivityLimits.Add(new DataPointXY { X = 0, Y = TotalProductivityLimit });
            LimitA1.ItemsSource = A1Limits;
            LimitA2.ItemsSource = A2Limits;
            LimitProductivity.ItemsSource = ProductivityLimits;
        }

        private static double GetFunctionResults(double A1, double A2) {


            double result = (a * Math.Pow((Math.Pow(A1, 2) + beta * A2 - mu * V1), N)
                         + a1 * Math.Pow((beta1 * A1 + Math.Pow(A2, 2) - mu1 * V2), N)) * ShiftLength;
            return result;
        }
        private void ViewModeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e) {
            if (ViewModeComboBox == null || PlotScatter == null || surfaceChart == null)
                return;
            switch (ViewModeComboBox.SelectedIndex) {
                case 0:
                    PlotScatter.Visibility = Visibility.Visible;
                    surfaceChart.Visibility = Visibility.Collapsed;
                    ValuesTable.Visibility = Visibility.Collapsed;
                    //PopulateCharts();
                    break;
                case 1:
                    PlotScatter.Visibility = Visibility.Collapsed;
                    surfaceChart.Visibility = Visibility.Visible;
                    ValuesTable.Visibility = Visibility.Collapsed;
                    surfaceChart.RefreshAxes();
                    //PopulateCharts();
                    break;
                case 2:
                    PlotScatter.Visibility = Visibility.Collapsed;
                    surfaceChart.Visibility = Visibility.Collapsed;
                    ValuesTable.Visibility = Visibility.Visible;
                    break;
            }
        }
        private void Btn_Click(object sender, RoutedEventArgs e) {
            double a1Min, a1Max, a2Min, a2Max, prodLimit, precision, shiftLength, v1, v2;
            if (!double.TryParse(A1MinTextBox.Text, out a1Min) ||
                !double.TryParse(A1MaxTextBox.Text, out a1Max) ||
                !double.TryParse(A2MinTextBox.Text, out a2Min) ||
                !double.TryParse(A2MaxTextBox.Text, out a2Max) ||
                !double.TryParse(ProdLimitTextBox.Text, out prodLimit) ||
                !double.TryParse(PrecisionTextBox.Text, out precision) ||
                !double.TryParse(ShiftLenTextBox.Text, out shiftLength) ||
                !double.TryParse(V1TextBox.Text, out v1) ||
                !double.TryParse(V2TextBox.Text, out v2)
                ) {
                MessageBox.Show("Пожалуйста введите корректные данные.");
                return;
            }

            // Update your optimization parameters
            A1Min = a1Min;
            A1Max = a1Max;
            A2Min = a2Min;
            A2Max = a2Max;
            TotalProductivityLimit = prodLimit;
            Precision = precision;
            ShiftLength = shiftLength;
            V1 = v1;
            V2 = v2;

            Contour.XAxis.MaximumValue = A1Max + 3;
            Contour.XAxis.MinimumValue = A1Min - 3;
            Contour.YAxis.MaximumValue = A2Max + 3;
            Contour.YAxis.MinimumValue = A2Min - 3;

            TrajectoryPoints.Clear();
            BestValue.ItemsSource = null;
            // Parse parameters from UI

            var bestPointCollection = new List<DataPointXY>();

            switch (OptimTypeComboBox.SelectedIndex) {
                case 0:
                    double[] bestPoint = BoxComplexMethod();
                    bestPointCollection.Add(new() { X = bestPoint[0], Y = bestPoint[1] });
                    break;
                case 1:
                    // Парсинг входных значений
                    if (!double.TryParse(A1StartTextBox.Text, out double a1Start) ||
                        !double.TryParse(A2StartTextBox.Text, out double a2Start)) {
                        MessageBox.Show("Пожалуйста, введите корректные числовые данные.");
                        return;
                    }
                    // Проверка ограничений
                    List<string> errors = new List<string>();

                    if (a1Start + a2Start > TotalProductivityLimit) {
                        errors.Add($"Суммарная производительность превышает предел ({a1Start} + {a2Start} > {TotalProductivityLimit})");
                    }

                    CheckRange("A1", a1Start, A1Min, A1Max, errors);
                    CheckRange("A2", a2Start, A2Min, A2Max, errors);

                    // Вывод ошибок, если они есть
                    if (errors.Count > 0) {
                        MessageBox.Show("Ошибка! Ограничения первого рода введены некорректно:\n" +
                                        string.Join("\n", errors));
                        return;
                    }

                    // Вспомогательный метод для проверки диапазона
                    static void CheckRange(string paramName, double value, double min, double max, List<string> errorList) {
                        if (value > max) {
                            errorList.Add($"Начальное значение {paramName} превышает максимум ({value} > {max})");
                        }
                        else if (value < min) {
                            errorList.Add($"Начальное значение {paramName} меньше минимума ({value} < {min})");
                        }
                    }

                    A2Start = a2Start;
                    A1Start = a1Start;
                    double[] coordBestPoint = CoordinateDescentMethod();
                    bestPointCollection.Add(new() { X = coordBestPoint[0], Y = coordBestPoint[1] });
                    break;
                case 2:
                    double[] exhaustiveBestPoint = ScanMethod();
                    bestPointCollection.Add(new() { X = exhaustiveBestPoint[0], Y = exhaustiveBestPoint[1] });
                    break;
            }


            BestValue.XMemberPath = "X";
            BestValue.YMemberPath = "Y";
            BestValue.ItemsSource = bestPointCollection;
            BestValue.MarkerType = MarkerType.Diamond;
            BestValue.MarkerThickness = 10;

            Lbl1.Content = $"Оптимальные условия процесса: ";
            Lbl1Vals.Content = $"A1 = {bestPointCollection[0].X:F1} кг^3/ч, A2 = {bestPointCollection[0].Y:F1} кг^3/ч";
            Lbl2.Content = $"Максимальный выход:";
            Lbl2Vals.Content = $"{GetFunctionResults(bestPointCollection[0].X, bestPointCollection[0].Y):F2} кг/смену";
            TrajectorySeries.ItemsSource = null;
            TrajectorySeries.ItemsSource = TrajectoryPoints;

            // Regenerate the charts with new parameters
            GenerateSeries(A1Min, A1Max, Precision, A2Min, A2Max, Precision);
            Contour.ItemsSource = DataCollectionToVisualize;
            surfaceChart.ItemsSource = DataCollection;
            DrawLimits();
        }

        private double[] BoxComplexMethod() {
            int n = 2; // Количество переменных (A1 и A2)
            int N = 2 * n; // Количество точек в комплексе (по правилу N = 2n при n <= 5)

            // 1. Формирование исходного комплекса
            double[][] complex = new double[N][];
            int P = 0; // Количество точек, удовлетворяющих ограничениям

            Random rand = new Random();

            // Генерация случайных точек, удовлетворяющих ограничениям
            while (P < N) {
                double[] point = new double[n];
                point[0] = A1Min + rand.NextDouble() * (A1Max - A1Min);
                point[1] = A2Min + rand.NextDouble() * (A2Max - A2Min);

                if (CheckConstraints(point)) {
                    complex[P] = point;
                    P++;
                }
            }

            // 2. Основной цикл оптимизации
            bool stopCondition = false;
            int iterations = 0;
            int maxIterations = 1000;

            while (!stopCondition && iterations < maxIterations) {
                iterations++;

                // 3. Вычисление значений целевой функции для всех вершин
                double[] functionValues = new double[N];
                for (int i = 0; i < N; i++) {
                    functionValues[i] = GetFunctionResults(complex[i][0], complex[i][1]);
                }

                // 4. Находим лучшую (G) и худшую (D) вершины
                int G = 0, D = 0;
                for (int i = 1; i < N; i++) {
                    if (functionValues[i] > functionValues[G]) G = i;
                    if (functionValues[i] < functionValues[D]) D = i;
                }

                // 5. Вычисляем центр комплекса без худшей вершины
                double[] center = new double[n];
                for (int j = 0; j < n; j++) {
                    double sum = 0;
                    for (int i = 0; i < N; i++) {
                        if (i != D) sum += complex[i][j];
                    }
                    center[j] = sum / (N - 1);
                }

                // 6. Проверка условия окончания поиска
                double B = 0;
                for (int j = 0; j < n; j++) {
                    B += (Math.Abs(center[j] - complex[D][j]) + Math.Abs(center[j] - complex[G][j])) / (2 * n);
                }

                if (B < Precision) {
                    stopCondition = true;
                    break;
                }

                // 7. Вычисляем новую точку взамен худшей
                double[] newPoint = new double[n];
                for (int j = 0; j < n; j++) {
                    newPoint[j] = 2.3 * center[j] - 1.3 * complex[D][j];
                }
                // Записываем точку в траекторию ДО коррекции
                TrajectoryPoints.Add(new DataPointXY { X = newPoint[0], Y = newPoint[1] });

                // 8. Проверка ограничений I рода
                for (int j = 0; j < n; j++) {
                    if (newPoint[j] < (j == 0 ? A1Min : A2Min))
                        newPoint[j] = (j == 0 ? A1Min : A2Min) + Precision;
                    else if (newPoint[j] > (j == 0 ? A1Max : A2Max))
                        newPoint[j] = (j == 0 ? A1Max : A2Max) - Precision;
                }

                // 9. Проверка ограничений II рода
                if (!CheckConstraints(newPoint)) {
                    // Смещаем точку к центру на половину расстояния
                    for (int j = 0; j < n; j++) {
                        newPoint[j] = 0.5 * (newPoint[j] + center[j]);
                    }

                    // Повторяем смещение, пока ограничения не будут выполнены
                    int shiftCount = 0;
                    while (!CheckConstraints(newPoint) && shiftCount < ShiftLimit) {
                        shiftCount++;
                        for (int j = 0; j < n; j++) {
                            newPoint[j] = 0.5 * (newPoint[j] + center[j]);
                        }
                    }

                    if (shiftCount >= ShiftLimit) {
                        // Если не удалось найти допустимую точку, генерируем новую случайную
                        do {
                            newPoint[0] = A1Min + rand.NextDouble() * (A1Max - A1Min);
                            newPoint[1] = A2Min + rand.NextDouble() * (A2Max - A2Min);
                        } while (!CheckConstraints(newPoint));
                    }
                }

                // 10. Вычисляем значение функции в новой точке
                double newValue = GetFunctionResults(newPoint[0], newPoint[1]);

                // 11. Если новая точка хуже худшей, смещаем её к лучшей вершине
                if (newValue <= functionValues[D]) {
                    int shiftCount = 0;
                    while (newValue <= functionValues[D] && shiftCount < ShiftLimit) {
                        shiftCount++;
                        for (int j = 0; j < n; j++) {
                            newPoint[j] = 0.5 * (newPoint[j] + complex[G][j]);
                        }
                        newValue = GetFunctionResults(newPoint[0], newPoint[1]);
                    }
                }

                // Заменяем худшую вершину на новую точку
                complex[D] = newPoint;
                // После всех коррекций снова записываем точку
                TrajectoryPoints.Add(new DataPointXY { X = newPoint[0], Y = newPoint[1] });

                // Заменяем худшую вершину на новую точку
                complex[D] = newPoint;
            }

            // Находим лучшую точку в конечном комплексе
            double bestValue = double.MinValue;
            double[] bestPoint = new double[n];

            for (int i = 0; i < N; i++) {
                double currentValue = GetFunctionResults(complex[i][0], complex[i][1]);
                if (currentValue > bestValue) {
                    bestValue = currentValue;
                    bestPoint[0] = complex[i][0];
                    bestPoint[1] = complex[i][1];
                }
            }

            return bestPoint;
        }

        // Проверка ограничений
        private bool CheckConstraints(double[] point) {
            // Ограничения I рода (диапазоны переменных)
            if (point[0] < A1Min || point[0] > A1Max) return false;
            if (point[1] < A2Min || point[1] > A2Max) return false;

            // Ограничение II рода (суммарная производительность)
            if (point[0] + point[1] > TotalProductivityLimit) return false;

            return true;
        }
        private double[] CoordinateDescentMethod() {
            double[] currentPoint = new double[] { A1Start, A2Start };
            double[] previousPoint = new double[] { double.MaxValue, double.MaxValue };
            int iteration = 0;
            int maxIterations = 100;
            bool stopCondition = false;

            // Проверяем начальную точку на допустимость
            if (!CheckConstraints(currentPoint)) {
                // Если начальная точка недопустима, находим ближайшую допустимую
                currentPoint = FindFeasibleStartingPoint();
            }

            TrajectoryPoints.Add(new DataPointXY { X = currentPoint[0], Y = currentPoint[1] });

            while (!stopCondition && iteration < maxIterations) {
                iteration++;
                previousPoint = (double[])currentPoint.Clone();

                // Поочередное варьирование переменных
                for (int coordIndex = 0; coordIndex < 2; coordIndex++) {
                    // Определяем границы поиска для текущей координаты с учетом ограничения A1+A2<=5
                    double min = coordIndex == 0 ? A1Min : A2Min;
                    double max = coordIndex == 0 ? A1Max : A2Max;

                    // Корректируем максимальное значение с учетом ограничения на сумму
                    if (coordIndex == 0)
                        max = Math.Min(max, TotalProductivityLimit - currentPoint[1]);
                    else
                        max = Math.Min(max, TotalProductivityLimit - currentPoint[0]);

                    double step = 0.1;

                    // Находим интервал, подозрительный на экстремум с учетом ограничений
                    double[] interval = FindSuspiciousInterval(currentPoint, coordIndex, min, max, step);

                    // Применяем метод золотого сечения с проверкой ограничений
                    double optimalCoord = GoldenSectionSearch(currentPoint, coordIndex, interval[0], interval[1], Precision);

                    // Обновляем текущую точку
                    currentPoint[coordIndex] = optimalCoord;

                    // Гарантируем, что точка остается допустимой
                    currentPoint = EnsureConstraints(currentPoint);

                    TrajectoryPoints.Add(new DataPointXY { X = currentPoint[0], Y = currentPoint[1] });
                }

                stopCondition = CheckStopCondition(currentPoint, previousPoint, Precision);
            }

            return currentPoint;
        }
        private bool CheckStopCondition(double[] currentPoint, double[] previousPoint, double epsilon) {
            // Проверяем изменение значений координат
            bool coordinatesConverged = true;
            for (int i = 0; i < currentPoint.Length; i++) {
                if (Math.Abs(currentPoint[i] - previousPoint[i]) > epsilon) {
                    coordinatesConverged = false;
                    break;
                }
            }

            // Проверяем изменение значения функции
            double currentValue = GetFunctionResults(currentPoint[0], currentPoint[1]);
            double previousValue = GetFunctionResults(previousPoint[0], previousPoint[1]);
            bool functionConverged = Math.Abs(currentValue - previousValue) < epsilon;

            return coordinatesConverged || functionConverged;
        }
        private double[] FindFeasibleStartingPoint() {
            // Простой метод нахождения допустимой начальной точки
            // Можно улучшить при необходимости
            double a1 = A1Start;
            double a2 = A2Start;

            // Если сумма превышает лимит, уменьшаем значения пропорционально
            if (a1 + a2 > TotalProductivityLimit) {
                double ratio = TotalProductivityLimit / (a1 + a2);
                a1 *= ratio;
                a2 *= ratio;
            }

            // Гарантируем, что значения в пределах min/max
            a1 = Math.Max(A1Min, Math.Min(A1Max, a1));
            a2 = Math.Max(A2Min, Math.Min(A2Max, a2));

            return new double[] { a1, a2 };
        }

        private double[] EnsureConstraints(double[] point) {
            // Гарантируем выполнение всех ограничений
            double a1 = point[0];
            double a2 = point[1];

            // 1. Проверяем границы для каждой переменной
            a1 = Math.Max(A1Min, Math.Min(A1Max, a1));
            a2 = Math.Max(A2Min, Math.Min(A2Max, a2));

            // 2. Проверяем ограничение на сумму
            if (a1 + a2 > TotalProductivityLimit) {
                // Если сумма превышена, уменьшаем значения пропорционально
                double ratio = TotalProductivityLimit / (a1 + a2);
                a1 *= ratio;
                a2 *= ratio;
            }

            return new double[] { a1, a2 };
        }

        private double[] FindSuspiciousInterval(double[] point, int coordIndex, double min, double max, double step) {
            double currentCoord = point[coordIndex];
            double bestCoord = currentCoord;
            double bestValue = GetFunctionValueAtCoord(point, coordIndex, currentCoord);

            // Ищем в положительном направлении
            double nextCoord = currentCoord + step;
            while (nextCoord <= max) {
                double nextValue = GetFunctionValueAtCoord(point, coordIndex, nextCoord);
                if (nextValue > bestValue) {
                    bestValue = nextValue;
                    bestCoord = nextCoord;
                    nextCoord += step;
                }
                else {
                    break;
                }
            }

            // Ищем в отрицательном направлении
            nextCoord = currentCoord - step;
            while (nextCoord >= min) {
                double nextValue = GetFunctionValueAtCoord(point, coordIndex, nextCoord);
                if (nextValue > bestValue) {
                    bestValue = nextValue;
                    bestCoord = nextCoord;
                    nextCoord -= step;
                }
                else {
                    break;
                }
            }

            // Возвращаем интервал, гарантируя что он не выйдет за границы
            double a = Math.Max(min, bestCoord - 2 * step);
            double b = Math.Min(max, bestCoord + 2 * step);
            return new double[] { a, b };
        }

        private double GoldenSectionSearch(double[] point, int coordIndex, double a, double b, double epsilon) {
            double tau = (Math.Sqrt(5) - 1) / 2;

            double x1 = a + (1 - tau) * (b - a);
            double x2 = a + tau * (b - a);

            double f1 = GetFunctionValueAtCoord(point, coordIndex, x1);
            double f2 = GetFunctionValueAtCoord(point, coordIndex, x2);

            while (Math.Abs(b - a) > epsilon) {
                if (f1 > f2) {
                    b = x2;
                    x2 = x1;
                    f2 = f1;
                    x1 = a + (1 - tau) * (b - a);
                    f1 = GetFunctionValueAtCoord(point, coordIndex, x1);
                }
                else {
                    a = x1;
                    x1 = x2;
                    f1 = f2;
                    x2 = a + tau * (b - a);
                    f2 = GetFunctionValueAtCoord(point, coordIndex, x2);
                }
            }

            return (a + b) / 2;
        }
        private double GetFunctionValueAtCoord(double[] point, int coordIndex, double coordValue) {
            double[] testPoint = (double[])point.Clone();
            testPoint[coordIndex] = coordValue;

            // Проверяем ограничения
            if (!CheckConstraints(testPoint)) {
                return double.MinValue; // Возвращаем очень маленькое значение для недопустимых точек
            }

            return GetFunctionResults(testPoint[0], testPoint[1]);
        }

        private void OptimTypeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e) {
            if (StartPanel == null)
                return;
            switch (OptimTypeComboBox.SelectedIndex) {
                case 0:
                    StartPanel.Visibility = Visibility.Collapsed;
                    break;
                case 1:
                    StartPanel.Visibility = Visibility.Visible;
                    break;
            }
        }
        private void OptimizationTask_Click(object sender, RoutedEventArgs e) {
            var infoWindow = new InfoWindow(
                true);
            infoWindow.Show();
        }
        private void FormalDescription_Click(object sender, RoutedEventArgs e) {
            var infoWindow = new InfoWindow(
                false);
            infoWindow.Show();
        }
        private void VarComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e) {
            if (VarComboBox == null || MainBox == null)
                return;

            switch (VarComboBox.SelectedIndex) {
                case 4: // 14 Вариант
                    MainBox.Visibility = Visibility.Visible;
                    V1TextBox.Text = "11,0";
                    V2TextBox.Text = "7,0";
                    A1MinTextBox.Text = "1,0";
                    A1MaxTextBox.Text = "10,0";
                    A2MinTextBox.Text = "1,0";
                    A2MaxTextBox.Text = "10,0";
                    A1StartTextBox.Text = "2,0";
                    A2StartTextBox.Text = "3,0";
                    ProdLimitTextBox.Text = "5,0";
                    ShiftLenTextBox.Text = "8";
                    PrecisionTextBox.Text = "0,1";
                    break;
                default:
                    MainBox.Visibility = Visibility.Visible;
                    V1TextBox.Text = "";
                    V2TextBox.Text = "";
                    A1MinTextBox.Text = "";
                    A1MaxTextBox.Text = "";
                    A2MinTextBox.Text = "";
                    A2MaxTextBox.Text = "";
                    A1StartTextBox.Text = "";
                    A2StartTextBox.Text = "";
                    ProdLimitTextBox.Text = "";
                    ShiftLenTextBox.Text = "";
                    PrecisionTextBox.Text = "";
                    break;
            }
        }

        private double[] ScanMethod() {
            int n = 2; // Количество переменных

            double step = Precision; // Используем заданную точность

            // Вычисляем количество точек по каждой оси
            int stepsA1 = (int)((A1Max - A1Min) / step) + 1;
            int stepsA2 = (int)((A2Max - A2Min) / step) + 1;

            double bestValue = double.MinValue;
            double[] bestPoint = new double[n];

            int processedPoints = 0;

            // Полный перебор по сетке
            for (int i = 0; i < stepsA1; i++) {
                double a1 = A1Min + i * step;

                for (int j = 0; j < stepsA2; j++) {
                    double a2 = A2Min + j * step;

                    // Проверяем ограничения
                    double[] point = new double[] { a1, a2 };
                    if (CheckConstraints(point)) {
                        // Вычисляем значение функции
                        double value = GetFunctionResults(a1, a2);

                        // Добавляем точку в траекторию (каждую 10-ю или каждую точку)
                        if (processedPoints % 10 == 0) {
                                TrajectoryPoints.Add(new DataPointXY { X = a1, Y = a2 });
                        }

                        // Проверяем, лучше ли текущая точка
                        if (value > bestValue) {
                            bestValue = value;
                            bestPoint[0] = a1;
                            bestPoint[1] = a2;
                        }
                    }

                    processedPoints++;
                }
            }

            // Добавляем лучшую точку в траекторию отдельно (если она еще не была добавлена)
            bool bestPointExists = TrajectoryPoints.Any(p =>
                Math.Abs(p.X - bestPoint[0]) < step / 2 &&
                Math.Abs(p.Y - bestPoint[1]) < step / 2);

            if (!bestPointExists) {
                TrajectoryPoints.Add(new DataPointXY { X = bestPoint[0], Y = bestPoint[1] });
            }

            return bestPoint;
        }

        public class DataPoint {
            public double X { get; set; }
            public double Y { get; set; }
            public double Z { get; set; }
        }

        public class DataPointXY {
            public double X { get; set; }
            public double Y { get; set; }
        }
    }
}
