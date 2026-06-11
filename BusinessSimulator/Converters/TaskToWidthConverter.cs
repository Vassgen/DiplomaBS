using System;
using System.Globalization;
using System.Windows.Data;

namespace BusinessSimulator.Converters
{
    public class TaskToWidthConverter : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            try
            {
                if (values.Length == 2 && values[0] is TaskItem task && values[1] is double canvasWidth && canvasWidth > 0)
                {
                    var dayStart = new TimeSpan(8, 0, 0);
                    var dayEnd = new TimeSpan(17, 0, 0);

                    if (TimeSpan.TryParse(task.StartTime, out TimeSpan start) &&
                        TimeSpan.TryParse(task.EndTime, out TimeSpan end))
                    {
                        double duration = (end - start).TotalMinutes;
                        double totalMinutes = (dayEnd - dayStart).TotalMinutes;
                        double width = (duration / totalMinutes) * canvasWidth;
                        return Math.Max(1, Math.Min(width, canvasWidth));
                    }
                }
                return 1;
            }
            catch
            {
                return 1;
            }
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }
}