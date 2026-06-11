using System;

namespace BusinessSimulator
{
    public class TaskItem
    {
        public string Name { get; set; }
        public string Skill { get; set; }
        public string StartTime { get; set; }
        public string EndTime { get; set; }
        public string TimeRange => $"{StartTime} - {EndTime}";

        public string DurationText
        {
            get
            {
                if (TimeSpan.TryParse(StartTime, out var start) && TimeSpan.TryParse(EndTime, out var end))
                {
                    var minutes = (int)(end - start).TotalMinutes;
                    return $"{minutes} мин";
                }
                return "";
            }
        }

        public double DurationMinutes
        {
            get
            {
                if (TimeSpan.TryParse(StartTime, out var start) && TimeSpan.TryParse(EndTime, out var end))
                    return (end - start).TotalMinutes;
                return 0;
            }
        }
    }
}