using System.Collections.ObjectModel;

namespace BusinessSimulator
{
    public class Employee
    {
        public string Name { get; set; }
        public string Role { get; set; }
        public ObservableCollection<Skill> Skills { get; set; } = new ObservableCollection<Skill>();
        public string DisplayName => $"{Name} ({Role})";
        public ObservableCollection<TaskItem> AssignedTasks { get; set; } = new ObservableCollection<TaskItem>();
    }
}