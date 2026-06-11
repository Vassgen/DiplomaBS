using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace BusinessSimulator
{
    public partial class BudgetGraphWindow : Window
    {
        public BudgetGraphWindow(List<double> budgetHistory)
        {
            InitializeComponent();
            DrawChart(budgetHistory);
        }

        private void DrawChart(List<double> budgetHistory)
        {
            if (budgetHistory == null || budgetHistory.Count == 0) return;
            var canvas = BudgetCanvas;
            canvas.Children.Clear();

            double max = budgetHistory.Max();
            double min = budgetHistory.Min();
            if (max == min) max = min + 1;

            double width = canvas.ActualWidth;
            double height = canvas.ActualHeight;

            if (double.IsNaN(width) || width <= 0) width = 550;
            if (double.IsNaN(height) || height <= 0) height = 300;

            canvas.Width = width;
            canvas.Height = height;

            var xAxis = new Line { X1 = 0, Y1 = height, X2 = width, Y2 = height, Stroke = Brushes.Black, StrokeThickness = 1 };
            var yAxis = new Line { X1 = 0, Y1 = 0, X2 = 0, Y2 = height, Stroke = Brushes.Black, StrokeThickness = 1 };
            canvas.Children.Add(xAxis);
            canvas.Children.Add(yAxis);

            var poly = new Polyline
            {
                Stroke = Brushes.DarkGreen,
                StrokeThickness = 2,
                Points = new PointCollection()
            };

            int points = budgetHistory.Count;
            for (int i = 0; i < points; i++)
            {
                double x = i * (width / (points - 1));
                double y = height - ((budgetHistory[i] - min) / (max - min)) * height;
                poly.Points.Add(new Point(x, y));
            }
            canvas.Children.Add(poly);

            for (int i = 0; i < points; i += Math.Max(1, points / 10))
            {
                double x = i * (width / (points - 1));
                string textVal = budgetHistory[i].ToString("F0");
                var textBlock = new TextBlock { Text = textVal, FontSize = 11, Foreground = Brushes.Black };
                textBlock.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
                double textWidth = textBlock.DesiredSize.Width;

                double left = x - textWidth / 2;
                if (left < 0) left = 0;
                if (left + textWidth > width) left = width - textWidth;

                Canvas.SetLeft(textBlock, left);
                Canvas.SetTop(textBlock, height - 20);
                canvas.Children.Add(textBlock);
            }
        }
    }
}