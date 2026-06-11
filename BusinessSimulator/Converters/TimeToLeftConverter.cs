using System;
using System.Globalization;
using System.Windows.Data;

namespace BusinessSimulator.Converters
{
    public class TimeToLeftConverter : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            try
            {
                if (values.Length == 2 && values[0] is TaskItem task && values[1] is double canvasWidth && canvasWidth > 0)
                {
                    var dayStart = new TimeSpan(8, 0, 0);
                    var dayEnd = new TimeSpan(17, 0, 0);

                    if (TimeSpan.TryParse(task.StartTime, out TimeSpan start))
                    {
                        double totalMinutes = (dayEnd - dayStart).TotalMinutes;
                        double minutesFromStart = (start - dayStart).TotalMinutes;
                        double left = (minutesFromStart / totalMinutes) * canvasWidth;

                        return Math.Max(0, Math.Min(left, canvasWidth - 1));
                    }
                }
                return 0;
            }
            catch
            {
                return 0;
            }
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
            => throw new NotImplementedException();
    }
}