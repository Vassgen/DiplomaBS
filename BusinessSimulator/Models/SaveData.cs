using System.Collections.Generic;

namespace BusinessSimulator.Models
{
    public class SaveData
    {
        public string BusinessType { get; set; }
        public bool IsDarkTheme { get; set; }
        public double Budget { get; set; }
        public int Month { get; set; }
        public List<double> BudgetHistory { get; set; } = new List<double>();
        public double TaxRate { get; set; }
        public List<TaskItemData> UnassignedTasks { get; set; } = new List<TaskItemData>();

        // Кафе
        public double FoodCost { get; set; }
        public double SalaryCost { get; set; }
        public double RentCost { get; set; }
        public double UtilitiesCost { get; set; }
        public double InsuranceCost { get; set; }

        // Магазин одежды
        public double PurchaseCost { get; set; }
        public double MarketingCost { get; set; }

        // IT
        public double DeveloperSalaries { get; set; }
        public double OfficeRent { get; set; }
        public double LicensesCost { get; set; }
        public List<EmployeeData> Employees { get; set; } = new List<EmployeeData>();
        public List<AssignmentData> Assignments { get; set; } = new List<AssignmentData>();
    }

    public class EmployeeData
    {
        public string Name { get; set; }
        public string Role { get; set; }
        public List<string> Skills { get; set; } = new List<string>();
        public List<string> AssignedTasks { get; set; } = new List<string>();
    }

    public class AssignmentData
    {
        public string EmployeeName { get; set; }
        public string TaskName { get; set; }
        public TaskItemData Task { get; set; }
    }

    public class TaskItemData
    {
        public string Name { get; set; }
        public string Skill { get; set; }
        public string StartTime { get; set; }
        public string EndTime { get; set; }
    }
}