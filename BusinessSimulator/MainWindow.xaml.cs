using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using BusinessSimulator.Models;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace BusinessSimulator
{
    public partial class MainWindow : Window, INotifyPropertyChanged
    {
        private ObservableCollection<TaskItem> _tasks = new ObservableCollection<TaskItem>();
        private bool _isDarkTheme;
        private int _assignedTasksCount = 0;
        private string _businessType;

        private BudgetManager _budgetManager;
        public BudgetManager BudgetManager => _budgetManager;
        public double Revenue => BudgetManager?.Revenue ?? 0;
        public double GrossProfit => BudgetManager?.GrossProfit ?? 0;
        public double NetProfit => BudgetManager?.NetProfit ?? 0;
        public double ProfitMargin => BudgetManager?.ProfitMargin ?? 0;
        public double AverageCheck => BudgetManager?.AverageCheck ?? 0;
        public int GuestCount => BudgetManager?.GuestCount ?? 0;
        public double FoodCost { get => BudgetManager.FoodCost; set { BudgetManager.FoodCost = value; OnPropertyChanged(); } }
        public double SalaryCost { get => BudgetManager.SalaryCost; set { BudgetManager.SalaryCost = value; OnPropertyChanged(); } }
        public double RentCost { get => BudgetManager.RentCost; set { BudgetManager.RentCost = value; OnPropertyChanged(); } }
        public double UtilitiesCost { get => BudgetManager.UtilitiesCost; set { BudgetManager.UtilitiesCost = value; OnPropertyChanged(); } }
        public double InsuranceCost { get => BudgetManager.InsuranceCost; set { BudgetManager.InsuranceCost = value; OnPropertyChanged(); } }
        public double Turnover => BudgetManager?.Turnover ?? 0;
        public int UnitsSold => BudgetManager?.UnitsSold ?? 0;
        public double PurchaseCost { get => BudgetManager.PurchaseCost; set { BudgetManager.PurchaseCost = value; OnPropertyChanged(); } }
        public double MarketingCost { get => BudgetManager.MarketingCost; set { BudgetManager.MarketingCost = value; OnPropertyChanged(); } }
        public double MarkupPercent => BudgetManager?.MarkupPercent ?? 0;
        public int ActiveProjects => BudgetManager?.ActiveProjects ?? 0;
        public double AverageProjectValue => BudgetManager?.AverageProjectValue ?? 0;
        public double DeveloperSalaries { get => BudgetManager.DeveloperSalaries; set { BudgetManager.DeveloperSalaries = value; OnPropertyChanged(); } }
        public double OfficeRent { get => BudgetManager.OfficeRent; set { BudgetManager.OfficeRent = value; OnPropertyChanged(); } }
        public double LicensesCost { get => BudgetManager.LicensesCost; set { BudgetManager.LicensesCost = value; OnPropertyChanged(); } }
        public double TaxRate { get => BudgetManager.TaxRate; set { BudgetManager.TaxRate = value; OnPropertyChanged(); } }
        public double Budget { get => BudgetManager?.Budget ?? 0; set { if (BudgetManager != null) BudgetManager.Budget = value; OnPropertyChanged(); } }
        public static bool ForceNewGame { get; set; } = false;

        private List<double> _budgetHistory = new List<double>();
        private int _month = 1;

        private List<Achievement> _achievements;
        private int _businessLevel = 1;

        private Random _eventRandom = new Random();

        private static readonly string LogFile = "error.log";

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string name = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

        public ObservableCollection<Employee> Employees { get; set; } = new ObservableCollection<Employee>();
        private (TimeSpan start, TimeSpan end)? FindFreeSlotForEmployee(Employee employee, int durationMinutes)
        {
            TimeSpan dayStart = new TimeSpan(8, 0, 0);
            TimeSpan dayEnd = new TimeSpan(17, 0, 0);

            double currentLoadMinutes = employee.AssignedTasks.Sum(t => t.DurationMinutes);
            if (currentLoadMinutes + durationMinutes > 8 * 60)
                return null;

            var busy = employee.AssignedTasks
                .Select(t => (start: TimeSpan.Parse(t.StartTime), end: TimeSpan.Parse(t.EndTime)))
                .OrderBy(i => i.start)
                .ToList();

            TimeSpan current = dayStart;
            foreach (var (s, e) in busy)
            {
                if (s > current && (s - current).TotalMinutes >= durationMinutes)
                    return (current, current.Add(TimeSpan.FromMinutes(durationMinutes)));
                if (current < e) current = e;
            }
            if ((dayEnd - current).TotalMinutes >= durationMinutes)
                return (current, current.Add(TimeSpan.FromMinutes(durationMinutes)));
            return null;
        }

        private bool HasAnyEmployeeWithFreeSlot(string skillName, int durationMinutes, out Employee freeEmployee)
        {
            foreach (var emp in Employees)
            {
                if (emp.Skills.Any(s => s.Name == skillName))
                {
                    if (FindFreeSlotForEmployee(emp, durationMinutes).HasValue)
                    {
                        freeEmployee = emp;
                        return true;
                    }
                }
            }
            freeEmployee = null;
            return false;
        }

        public MainWindow()
        {
            InitializeComponent();
            DataContext = this;
            _budgetManager = new BudgetManager();

            LoadThemeAndBusinessFromFile();
            _budgetManager.SetBusinessType(_businessType);
            _budgetManager.CalculateBudget(1.0);

            ApplyTheme();

            if (ForceNewGame)
            {
                ForceNewGame = false;
                ResetToNewGame();
            }
            else
            {
                LoadAssignmentsFromFile();
            }

            UpdateSkillComboBox();
            EmployeesTimeline.ItemsSource = Employees;
            UpdateAssignedCount();
            UpdateBudgetPanelVisibility();
            InitializeAchievements();

            this.Loaded += MainWindow_Loaded;
            this.Closing += (s, e) => SaveAssignments();
        }

        private void UpdateSkillComboBox()
        {
            var skillCatalog = GetSkillsForBusiness(_businessType);
            List<string> skillNames = new List<string>();

            switch (_businessType)
            {
                case "Cafe":
                    skillNames.AddRange(new[] { "Шеф-повар", "Повар", "Официант", "Администратор", "Уборщик", "Менеджер", "Кладовщик" });
                    break;
                case "ClothingStore":
                    skillNames.AddRange(new[] { "Продавец", "Консультант", "Администратор", "Дизайнер", "Кладовщик" });
                    break;
                default:
                    skillNames.AddRange(new[] { "Дизайнер", "Код", "Тестирование" });
                    break;
            }

            var skills = skillNames.Select(name =>
                skillCatalog.ContainsKey(name) ? skillCatalog[name] : new Skill { Name = name }
            ).ToList();

            SkillComboBox.ItemsSource = skills;
            SkillComboBox.DisplayMemberPath = "Name";
        }

        private void SaveAssignments()
        {
            try
            {
                string filePath = "save.json";
                Models.SaveData saveData = new Models.SaveData();

                saveData.BusinessType = _businessType;
                saveData.IsDarkTheme = _isDarkTheme;
                saveData.Budget = BudgetManager.Budget;
                saveData.Month = _month;
                saveData.BudgetHistory = _budgetHistory;
                saveData.TaxRate = BudgetManager.TaxRate;

                if (_businessType == "Cafe")
                {
                    saveData.FoodCost = BudgetManager.FoodCost;
                    saveData.SalaryCost = BudgetManager.SalaryCost;
                    saveData.RentCost = BudgetManager.RentCost;
                    saveData.UtilitiesCost = BudgetManager.UtilitiesCost;
                    saveData.InsuranceCost = BudgetManager.InsuranceCost;
                }
                else if (_businessType == "ClothingStore")
                {
                    saveData.PurchaseCost = BudgetManager.PurchaseCost;
                    saveData.SalaryCost = BudgetManager.SalaryCost;
                    saveData.RentCost = BudgetManager.RentCost;
                    saveData.MarketingCost = BudgetManager.MarketingCost;
                }
                else
                {
                    saveData.DeveloperSalaries = BudgetManager.DeveloperSalaries;
                    saveData.OfficeRent = BudgetManager.OfficeRent;
                    saveData.LicensesCost = BudgetManager.LicensesCost;
                    saveData.MarketingCost = BudgetManager.MarketingCost;
                }

                saveData.Employees.Clear();
                foreach (var emp in Employees)
                {
                    var empData = new EmployeeData
                    {
                        Name = emp.Name,
                        Role = emp.Role,
                        Skills = emp.Skills.Select(s => s.Name).ToList(),
                        AssignedTasks = emp.AssignedTasks.Select(t => t.Name).ToList()
                    };
                    saveData.Employees.Add(empData);
                }

                saveData.Assignments.Clear();
                foreach (var emp in Employees)
                    foreach (var task in emp.AssignedTasks)
                        saveData.Assignments.Add(new AssignmentData { EmployeeName = emp.Name, TaskName = task.Name });

                saveData.Assignments.Clear();
                foreach (var emp in Employees)
                {
                    foreach (var task in emp.AssignedTasks)
                    {
                        saveData.Assignments.Add(new AssignmentData
                        {
                            EmployeeName = emp.Name,
                            TaskName = task.Name,
                            Task = new TaskItemData
                            {
                                Name = task.Name,
                                Skill = task.Skill,
                                StartTime = task.StartTime,
                                EndTime = task.EndTime
                            }
                        });
                    }
                }

                File.WriteAllText(filePath, JsonConvert.SerializeObject(saveData, Formatting.Indented));
                Log($"Сохранено {saveData.Employees.Count} сотрудников, бюджет = {BudgetManager.Budget:C0}");
            }
            catch (Exception ex) { LogException(ex); }
        }

        private void LoadAssignmentsFromFile()
        {
            try
            {
                string filePath = "save.json";
                if (!File.Exists(filePath))
                {
                    ResetToNewGame();
                    return;
                }

                var saveData = JsonConvert.DeserializeObject<Models.SaveData>(File.ReadAllText(filePath));
                if (saveData == null || string.IsNullOrEmpty(saveData.BusinessType) || saveData.BusinessType != _businessType)
                {
                    ResetToNewGame();
                    return;
                }

                BudgetManager.Budget = saveData.Budget;
                _month = saveData.Month;
                _budgetHistory = saveData.BudgetHistory ?? new List<double>();
                BudgetManager.TaxRate = saveData.TaxRate;
                if (BudgetManager.TaxRate == 0)
                {
                    switch (_businessType)
                    {
                        case "Cafe": BudgetManager.TaxRate = 10; break;
                        case "ClothingStore": BudgetManager.TaxRate = 12; break;
                        default: BudgetManager.TaxRate = 15; break;
                    }
                }
                OnPropertyChanged(nameof(TaxRate));

                if (_businessType == "Cafe")
                {
                    BudgetManager.FoodCost = saveData.FoodCost > 0 ? saveData.FoodCost : 15000;
                    BudgetManager.SalaryCost = saveData.SalaryCost > 0 ? saveData.SalaryCost : 25000;
                    BudgetManager.RentCost = saveData.RentCost > 0 ? saveData.RentCost : 10000;
                    BudgetManager.UtilitiesCost = saveData.UtilitiesCost > 0 ? saveData.UtilitiesCost : 5000;
                    BudgetManager.InsuranceCost = saveData.InsuranceCost > 0 ? saveData.InsuranceCost : 3000;
                }
                else if (_businessType == "ClothingStore")
                {
                    BudgetManager.PurchaseCost = saveData.PurchaseCost > 0 ? saveData.PurchaseCost : 20000;
                    BudgetManager.SalaryCost = saveData.SalaryCost > 0 ? saveData.SalaryCost : 20000;
                    BudgetManager.RentCost = saveData.RentCost > 0 ? saveData.RentCost : 15000;
                    BudgetManager.MarketingCost = saveData.MarketingCost > 0 ? saveData.MarketingCost : 5000;
                }
                else // ITCompany
                {
                    BudgetManager.DeveloperSalaries = saveData.DeveloperSalaries > 0 ? saveData.DeveloperSalaries : 40000;
                    BudgetManager.OfficeRent = saveData.OfficeRent > 0 ? saveData.OfficeRent : 20000;
                    BudgetManager.LicensesCost = saveData.LicensesCost > 0 ? saveData.LicensesCost : 5000;
                    BudgetManager.MarketingCost = saveData.MarketingCost > 0 ? saveData.MarketingCost : 10000;
                }

                BudgetManager.RecalculateStats(1.0);

                Employees.Clear();
                if (saveData.Employees != null && saveData.Employees.Any())
                {
                    foreach (var empData in saveData.Employees)
                    {
                        var emp = new Employee { Name = empData.Name, Role = empData.Role };
                        foreach (var skillName in empData.Skills)
                            emp.Skills.Add(new Skill { Name = skillName });
                        Employees.Add(emp);
                    }
                }
                else
                {
                    InitializeEmployees();
                }

                _tasks.Clear();
                if (saveData.UnassignedTasks != null && saveData.UnassignedTasks.Any())
                {
                    foreach (var taskData in saveData.UnassignedTasks)
                    {
                        _tasks.Add(new TaskItem
                        {
                            Name = taskData.Name,
                            Skill = taskData.Skill,
                            StartTime = taskData.StartTime,
                            EndTime = taskData.EndTime
                        });
                    }
                }
                else
                {
                    InitializeTasks();
                }

                if (saveData.Assignments != null)
                {
                    foreach (var emp in Employees)
                        emp.AssignedTasks.Clear();

                    foreach (var assign in saveData.Assignments)
                    {
                        var emp = Employees.FirstOrDefault(e => e.Name == assign.EmployeeName);
                        if (emp == null) continue;

                        if (assign.Task != null)
                        {
                            var task = new TaskItem
                            {
                                Name = assign.Task.Name,
                                Skill = assign.Task.Skill,
                                StartTime = assign.Task.StartTime,
                                EndTime = assign.Task.EndTime
                            };
                            emp.AssignedTasks.Add(task);
                        }
                        else if (!string.IsNullOrEmpty(assign.TaskName))
                        {
                            var task = _tasks.FirstOrDefault(t => t.Name == assign.TaskName);
                            if (task != null)
                            {
                                emp.AssignedTasks.Add(task);
                                _tasks.Remove(task);
                            }
                        }
                    }
                }

                var assignedKeys = new HashSet<string>();
                foreach (var emp in Employees)
                {
                    foreach (var task in emp.AssignedTasks)
                    {
                        string key = $"{task.Name}|{task.Skill}|{task.StartTime}|{task.EndTime}";
                        assignedKeys.Add(key);
                    }
                }
                var toRemove = _tasks.Where(t => assignedKeys.Contains($"{t.Name}|{t.Skill}|{t.StartTime}|{t.EndTime}")).ToList();
                foreach (var task in toRemove)
                    _tasks.Remove(task);

                UpdateSkillComboBox();
                UpdateAssignedCount();
                UpdateBudgetPanelVisibility();

                OnPropertyChanged(nameof(Budget));
                OnPropertyChanged(nameof(Revenue));
                OnPropertyChanged(nameof(GrossProfit));
                OnPropertyChanged(nameof(NetProfit));
                OnPropertyChanged(nameof(ProfitMargin));
                OnPropertyChanged(nameof(TaxRate));

                if (_businessType == "Cafe")
                {
                    OnPropertyChanged(nameof(GuestCount));
                    OnPropertyChanged(nameof(AverageCheck));
                    OnPropertyChanged(nameof(FoodCost));
                    OnPropertyChanged(nameof(SalaryCost));
                    OnPropertyChanged(nameof(RentCost));
                    OnPropertyChanged(nameof(UtilitiesCost));
                    OnPropertyChanged(nameof(InsuranceCost));
                }
                else if (_businessType == "ClothingStore")
                {
                    OnPropertyChanged(nameof(UnitsSold));
                    OnPropertyChanged(nameof(Turnover));
                    OnPropertyChanged(nameof(MarkupPercent));
                    OnPropertyChanged(nameof(PurchaseCost));
                    OnPropertyChanged(nameof(SalaryCost));
                    OnPropertyChanged(nameof(RentCost));
                    OnPropertyChanged(nameof(MarketingCost));
                }
                else
                {
                    OnPropertyChanged(nameof(ActiveProjects));
                    OnPropertyChanged(nameof(AverageProjectValue));
                    OnPropertyChanged(nameof(DeveloperSalaries));
                    OnPropertyChanged(nameof(OfficeRent));
                    OnPropertyChanged(nameof(LicensesCost));
                    OnPropertyChanged(nameof(MarketingCost));
                }

                TasksListView.ItemsSource = null;
                TasksListView.ItemsSource = _tasks;

                EmployeesTimeline.ItemsSource = null;
                EmployeesTimeline.ItemsSource = Employees;

                Log($"Загружено сохранение: сотрудников {Employees.Count}, нераспределённых задач {_tasks.Count}, назначенных задач {saveData.Assignments?.Count ?? 0}, бюджет {BudgetManager.Budget:C0}");
            }
            catch (Exception ex)
            {
                LogException(ex);
                ResetToNewGame();
            }
        }

        private void ResetToNewGame()
        {
            _budgetHistory.Clear();
            _month = 1;
            _tasks.Clear();
            Employees.Clear();

            BudgetManager.SetBusinessType(_businessType);
            BudgetManager.CalculateBudget(1.0);
            OnPropertyChanged(nameof(TaxRate));

            InitializeTasks();
            InitializeEmployees();

            UpdateSkillComboBox();
            UpdateAssignedCount();
            UpdateBudgetPanelVisibility();

            TasksListView.ItemsSource = null;
            TasksListView.ItemsSource = _tasks;
            EmployeesTimeline.ItemsSource = null;
            EmployeesTimeline.ItemsSource = Employees;

            SaveAssignments();
        }

        private double GetEmployeeWorkload(Employee employee)
        {
            double totalMinutes = 0;
            foreach (var task in employee.AssignedTasks)
            {
                var start = TimeSpan.Parse(task.StartTime);
                var end = TimeSpan.Parse(task.EndTime);
                totalMinutes += (end - start).TotalMinutes;
            }
            return totalMinutes / 60;
        }

        private void AddToHistory()
        {
            _budgetHistory.Add(BudgetManager.Budget);
            if (_budgetHistory.Count > 36) _budgetHistory.RemoveAt(0);
        }

        private void ShowGraph()
        {
            if (_budgetHistory.Count == 0)
            {
                MessageBox.Show("Нет данных для графика", "Инфо");
                return;
            }
            var graphWindow = new BudgetGraphWindow(_budgetHistory);
            graphWindow.Owner = this;
            graphWindow.ShowDialog();
        }

        private void TriggerRandomEvent()
        {
            if (_eventRandom.Next(1, 101) > 20) return;

            switch (_businessType)
            {
                case "Cafe":
                    int cafeEvent = _eventRandom.Next(1, 4);
                    switch (cafeEvent)
                    {
                        case 1:
                            double fine = 5000;
                            BudgetManager.Budget -= fine;
                            MessageBox.Show($"Пожар на кухне! Штраф {fine:C0}", "Событие (Кафе)");
                            break;
                        case 2:
                            double bonus = BudgetManager.Budget * 0.2;
                            BudgetManager.Budget += bonus;
                            MessageBox.Show($"Успешная рекламная акция! +20% к бюджету ({bonus:C0})", "Событие (Кафе)");
                            break;
                        case 3:
                            MessageBox.Show("Налоговая проверка: нарушений не найдено.", "Событие (Кафе)");
                            break;
                    }
                    break;
                case "ClothingStore":
                    int storeEvent = _eventRandom.Next(1, 4);
                    switch (storeEvent)
                    {
                        case 1:
                            double theft = 3000;
                            BudgetManager.Budget -= theft;
                            MessageBox.Show($"Кража в магазине! Убыток {theft:C0}", "Событие (Магазин одежды)");
                            break;
                        case 2:
                            double saleBonus = BudgetManager.Budget * 0.15;
                            BudgetManager.Budget += saleBonus;
                            MessageBox.Show($"Удачная распродажа! +15% к бюджету ({saleBonus:C0})", "Событие (Магазин одежды)");
                            break;
                        case 3:
                            MessageBox.Show("Поставщик предложил скидку на следующий заказ.", "Событие (Магазин одежды)");
                            break;
                    }
                    break;
                case "ITCompany":
                    int itEvent = _eventRandom.Next(1, 4);
                    switch (itEvent)
                    {
                        case 1:
                            double bugFine = 7000;
                            BudgetManager.Budget -= bugFine;
                            MessageBox.Show($"Критический баг в релизе! Убыток {bugFine:C0}", "Событие (IT-компания)");
                            break;
                        case 2:
                            double contract = BudgetManager.Budget * 0.25;
                            BudgetManager.Budget += contract;
                            MessageBox.Show($"Заключён крупный контракт! +25% к бюджету ({contract:C0})", "Событие (IT-компания)");
                            break;
                        case 3:
                            MessageBox.Show("Сотрудник предложил инновационную идею.", "Событие (IT-компания)");
                            break;
                    }
                    break;
            }
        }

        private double GetSeasonModifier()
        {
            int month = DateTime.Now.Month;
            if (_businessType == "Cafe")
            {
                if (month >= 6 && month <= 8) return 1.3;
                if (month == 1) return 0.7;
                return 1.0;
            }
            else if (_businessType == "ClothingStore")
            {
                if (month == 12 || month == 1) return 1.5;
                if (month >= 7 && month <= 8) return 0.8;
                return 1.0;
            }
            return 1.0;
        }

        private void HelpButton_Click(object sender, RoutedEventArgs e)
        {
            string helpText =
                "Добро пожаловать в симулятор бизнеса!\n\n" +
                "Как играть:\n" +
                "1. Распределяйте задачи по сотрудникам из левого списка в правую панель.\n" +
                "2. У каждого сотрудника есть навыки — задачи должны соответствовать навыку.\n" +
                "3. Рабочий день — с 8:00 до 17:00. Сотрудник не может работать больше 8 часов.\n" +
                "4. Управляйте бюджетом: регулируйте расходы, нанимайте/увольняйте сотрудников.\n" +
                "5. Нажимайте «Применить месяц», чтобы рассчитать прибыль и перейти к следующему месяцу.\n" +
                "6. Цель игры: достичь чистой прибыли 1 000 000$ за месяц.\n\n" +
                "Советы для успеха:\n" +
                "- Следите, чтобы все задачи были назначены — это увеличивает выручку.\n" +
                "- Нанимайте сотрудников с нужными навыками для нераспределённых задач.\n" +
                "- Оптимизируйте расходы: слишком низкие расходы снижают качество и доход.\n" +
                "- Используйте автораспределение для быстрой расстановки задач.\n" +
                "- Изучайте график бюджета, чтобы видеть динамику.";
            MessageBox.Show(helpText, "Помощь", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        private void FireEmployee(Employee employee)
        {
            foreach (var task in employee.AssignedTasks.ToList())
            {
                _tasks.Add(task);
            }
            employee.AssignedTasks.Clear();

            Employees.Remove(employee);

            EmployeesTimeline.ItemsSource = null;
            EmployeesTimeline.ItemsSource = Employees;
            TasksListView.ItemsSource = null;
            TasksListView.ItemsSource = _tasks;
            UpdateAssignedCount();
            SaveAssignments();

            Log($"Уволен {employee.Name}, возвращено задач: {employee.AssignedTasks.Count}");
        }

        private void InitializeAchievements()
        {
            _achievements = new List<Achievement>
            {
                new Achievement { Name = "Первая прибыль", Description = "Получить положительную чистую прибыль", IsUnlocked = false },
                new Achievement { Name = "Миллионер", Description = "Достичь бюджета 1 000 000$", IsUnlocked = false },
                new Achievement { Name = "Все задачи выполнены", Description = "Распределить все задачи", IsUnlocked = false }
            };
        }

        private void CheckAchievements()
        {
            foreach (var ach in _achievements)
            {
                if (ach.IsUnlocked) continue;
                if (ach.Name == "Первая прибыль" && BudgetManager.NetProfit > 0)
                {
                    ach.IsUnlocked = true;
                    MessageBox.Show($"Достижение разблокировано: {ach.Name}\n{ach.Description}", "Достижение");
                }
                else if (ach.Name == "Миллионер" && BudgetManager.Budget >= 1000000)
                {
                    ach.IsUnlocked = true;
                    MessageBox.Show($"Достижение разблокировано: {ach.Name}\n{ach.Description}", "Достижение");
                }
                else if (ach.Name == "Все задачи выполнены" && _tasks.Count == 0)
                {
                    ach.IsUnlocked = true;
                    MessageBox.Show($"Достижение разблокировано: {ach.Name}\n{ach.Description}", "Достижение");
                }
            }
        }

        private bool IsWithinWorkingHours(TaskItem task)
        {
            if (!TimeSpan.TryParse(task.StartTime, out TimeSpan start) ||
                !TimeSpan.TryParse(task.EndTime, out TimeSpan end))
                return false;

            TimeSpan dayStart = new TimeSpan(8, 0, 0);
            TimeSpan dayEnd = new TimeSpan(17, 0, 0);

            return start >= dayStart && end <= dayEnd && start < end;
        }

        private Employee FindBestEmployeeForTask(TaskItem task)
        {
            Employee best = null;
            double minLoad = double.MaxValue;

            foreach (var emp in Employees)
            {
                if (!emp.Skills.Any(s => s.Name == task.Skill))
                    continue;

                if (emp.AssignedTasks.Any(assigned => TimeIntersects(assigned, task)))
                    continue;

                double currentLoad = GetEmployeeWorkload(emp);
                double taskHours = (TimeSpan.Parse(task.EndTime) - TimeSpan.Parse(task.StartTime)).TotalHours;
                if (currentLoad + taskHours > 8)
                    continue;

                if (currentLoad < minLoad)
                {
                    minLoad = currentLoad;
                    best = emp;
                }
            }
            return best;
        }

        private void HireEmployeeButton_Click(object sender, RoutedEventArgs e)
        {
            if (SkillComboBox.SelectedItem is Skill selectedSkill)
            {
                var employee = new Employee
                {
                    Name = $"Сотрудник {Employees.Count + 1}",
                    Role = selectedSkill.Name
                };
                employee.Skills.Add(selectedSkill);
                Employees.Add(employee);

                EmployeesTimeline.ItemsSource = null;
                EmployeesTimeline.ItemsSource = Employees;
                UpdateAssignedCount();
                SaveAssignments();

                MessageBox.Show($"Сотрудник {employee.Name} нанят с навыком {selectedSkill.Name}.", "Успех");
            }
            else
            {
                MessageBox.Show("Выберите навык.");
            }
        }

        private void AutoAssignTasks()
        {
            bool anyAssigned;
            do
            {
                anyAssigned = false;
                var tasksToAssign = _tasks
                    .Where(IsWithinWorkingHours)
                    .OrderByDescending(t => (TimeSpan.Parse(t.EndTime) - TimeSpan.Parse(t.StartTime)).TotalMinutes)
                    .ToList();

                foreach (var task in tasksToAssign)
                {
                    Employee bestEmployee = FindBestEmployeeForTask(task);
                    if (bestEmployee != null)
                    {
                        bestEmployee.AssignedTasks.Add(task);
                        _tasks.Remove(task);
                        anyAssigned = true;
                    }
                }
            } while (anyAssigned);

            UpdateAssignedCount();
            EmployeesTimeline.ItemsSource = null;
            EmployeesTimeline.ItemsSource = Employees;
            SaveAssignments();
            MessageBox.Show("Автораспределение завершено", "Инфо");
        }

        private void Log(string message)
        {
            try
            {
                File.AppendAllText(LogFile, $"{DateTime.Now}: {message}\n");
            }
            catch { }
        }

        private void LogException(Exception ex)
        {
            try
            {
                File.AppendAllText(LogFile, $"{DateTime.Now}: {ex.Message}\n{ex.StackTrace}\n");
            }
            catch { }
        }

        private void ApplyMonth()
        {
            double season = GetSeasonModifier();
            _budgetManager.CalculateBudget(season);
            TriggerRandomEvent();
            AddToHistory();
            _month++;
            CheckAchievements();
            UpdateBudgetPanelVisibility();
            OnPropertyChanged(nameof(Revenue));
            OnPropertyChanged(nameof(GrossProfit));
            OnPropertyChanged(nameof(NetProfit));
            OnPropertyChanged(nameof(ProfitMargin));
            OnPropertyChanged(nameof(GuestCount));
            OnPropertyChanged(nameof(AverageCheck));
            OnPropertyChanged(nameof(UnitsSold));
            OnPropertyChanged(nameof(Turnover));
            OnPropertyChanged(nameof(MarkupPercent));
            OnPropertyChanged(nameof(ActiveProjects));
            OnPropertyChanged(nameof(AverageProjectValue));
            OnPropertyChanged(nameof(Budget));
            Log($"Месяц {_month} завершён, бюджет: {BudgetManager.Budget:C0}");

            if (_budgetManager.NetProfit >= 1000000)
            {
                MessageBox.Show($"Поздравляем! Вы достигли чистой прибыли {_budgetManager.NetProfit:C0} за месяц!\n" +
                                "Вы выиграли игру!", "Победа", MessageBoxButton.OK, MessageBoxImage.Information);
                if (MessageBox.Show("Начать новую игру?", "Победа", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
                {
                    System.Diagnostics.Process.Start(Application.ResourceAssembly.Location);
                    Application.Current.Shutdown();
                }
                else
                {
                    Close();
                }
            }
        }

        private void UpdateBudgetPanelVisibility()
        {
            if (CafeBudgetPanel != null && ClothingStoreBudgetPanel != null && ITCompanyBudgetPanel != null)
            {
                CafeBudgetPanel.Visibility = _businessType == "Cafe" ? Visibility.Visible : Visibility.Collapsed;
                ClothingStoreBudgetPanel.Visibility = _businessType == "ClothingStore" ? Visibility.Visible : Visibility.Collapsed;
                ITCompanyBudgetPanel.Visibility = _businessType == "ITCompany" ? Visibility.Visible : Visibility.Collapsed;
            }
        }

        private void LoadThemeAndBusinessFromFile()
        {
            try
            {
                string saveFilePath = "save.json";
                if (File.Exists(saveFilePath))
                {
                    var saveData = JsonConvert.DeserializeObject<Models.SaveData>(File.ReadAllText(saveFilePath));
                    if (saveData != null)
                    {
                        _isDarkTheme = saveData.IsDarkTheme;
                        _businessType = saveData.BusinessType;
                    }
                }
                if (string.IsNullOrEmpty(_businessType))
                    _businessType = "ITCompany";
            }
            catch (Exception ex) { LogException(ex); }
        }

        private void InitializeTasks()
        {
            _tasks.Clear();
            switch (_businessType)
            {
                case "Cafe":
                    _tasks.Add(new TaskItem { Name = "Приготовление завтраков", Skill = "Повар", StartTime = "08:00", EndTime = "09:30" });
                    _tasks.Add(new TaskItem { Name = "Приготовление обеда", Skill = "Повар", StartTime = "11:30", EndTime = "14:00" });
                    _tasks.Add(new TaskItem { Name = "Дегустация блюд", Skill = "Шеф-повар", StartTime = "13:00", EndTime = "14:30" });
                    _tasks.Add(new TaskItem { Name = "Обслуживание клиентов", Skill = "Официант", StartTime = "09:00", EndTime = "12:00" });
                    _tasks.Add(new TaskItem { Name = "Приём заказов по телефону", Skill = "Администратор", StartTime = "10:00", EndTime = "12:00" });
                    _tasks.Add(new TaskItem { Name = "Уборка зала", Skill = "Уборщик", StartTime = "14:00", EndTime = "15:30" });
                    _tasks.Add(new TaskItem { Name = "Закупка продуктов", Skill = "Менеджер", StartTime = "08:30", EndTime = "10:00" });
                    _tasks.Add(new TaskItem { Name = "Инвентаризация склада", Skill = "Кладовщик", StartTime = "16:00", EndTime = "17:00" });
                    _tasks.Add(new TaskItem { Name = "Управление кассой", Skill = "Администратор", StartTime = "13:40", EndTime = "15:30" });
                    break;
                case "ClothingStore":
                    _tasks.Add(new TaskItem { Name = "Выкладка товара", Skill = "Кладовщик", StartTime = "08:00", EndTime = "10:00" });
                    _tasks.Add(new TaskItem { Name = "Консультация покупателей", Skill = "Консультант", StartTime = "10:00", EndTime = "13:00" });
                    _tasks.Add(new TaskItem { Name = "Приёмка товара", Skill = "Кладовщик", StartTime = "08:30", EndTime = "10:30" });
                    _tasks.Add(new TaskItem { Name = "Оформление витрин", Skill = "Дизайнер", StartTime = "09:00", EndTime = "11:00" });
                    _tasks.Add(new TaskItem { Name = "Работа с кассой", Skill = "Администратор", StartTime = "11:00", EndTime = "13:00" });
                    _tasks.Add(new TaskItem { Name = "Возврат товара", Skill = "Продавец", StartTime = "16:00", EndTime = "17:00" });
                    _tasks.Add(new TaskItem { Name = "Инвентаризация", Skill = "Кладовщик", StartTime = "14:00", EndTime = "16:00" });
                    break;
                default:
                    _tasks.Add(new TaskItem { Name = "Создание макета", Skill = "Дизайнер", StartTime = "10:30", EndTime = "11:15" });
                    _tasks.Add(new TaskItem { Name = "Иллюстрации", Skill = "Дизайнер", StartTime = "11:15", EndTime = "13:00" });
                    _tasks.Add(new TaskItem { Name = "Иллюстрации 2", Skill = "Дизайнер", StartTime = "14:00", EndTime = "16:15" });
                    _tasks.Add(new TaskItem { Name = "Бэкенд логика", Skill = "Код", StartTime = "10:00", EndTime = "11:30" });
                    _tasks.Add(new TaskItem { Name = "Написание документации", Skill = "Код", StartTime = "08:00", EndTime = "09:30" });
                    _tasks.Add(new TaskItem { Name = "Финальное тестирование", Skill = "Тестирование", StartTime = "16:30", EndTime = "17:00" });
                    _tasks.Add(new TaskItem { Name = "Кроссбраузерное тестирование", Skill = "Тестирование", StartTime = "11:30", EndTime = "12:45" });
                    _tasks.Add(new TaskItem { Name = "Плагин", Skill = "Код", StartTime = "13:45", EndTime = "14:30" });
                    _tasks.Add(new TaskItem { Name = "Тестирование производительности", Skill = "Тестирование", StartTime = "12:00", EndTime = "14:15" });
                    _tasks.Add(new TaskItem { Name = "Типографика", Skill = "Дизайнер", StartTime = "10:00", EndTime = "11:30" });
                    _tasks.Add(new TaskItem { Name = "Интеграционные тесты", Skill = "Тестирование", StartTime = "15:00", EndTime = "17:00" });
                    _tasks.Add(new TaskItem { Name = "Проверка дизайна", Skill = "Дизайнер", StartTime = "16:00", EndTime = "17:00" });
                    break;
            }
        }

        private void InitializeEmployees()
        {
            Employees.Clear();
            var skillCatalog = GetSkillsForBusiness(_businessType);
            switch (_businessType)
            {
                case "Cafe":
                    var emp1 = new Employee { Name = "Анна", Role = "Шеф-повар" };
                    if (skillCatalog.ContainsKey("Шеф-повар")) emp1.Skills.Add(skillCatalog["Шеф-повар"]);
                    if (skillCatalog.ContainsKey("Повар")) emp1.Skills.Add(skillCatalog["Повар"]);
                    Employees.Add(emp1);

                    var emp2 = new Employee { Name = "Иван", Role = "Официант, Администратор" };
                    if (skillCatalog.ContainsKey("Официант")) emp2.Skills.Add(skillCatalog["Официант"]);
                    if (skillCatalog.ContainsKey("Администратор")) emp2.Skills.Add(skillCatalog["Администратор"]);
                    Employees.Add(emp2);

                    var emp3 = new Employee { Name = "Мария", Role = "Уборщик, Менеджер" };
                    if (skillCatalog.ContainsKey("Уборщик")) emp3.Skills.Add(skillCatalog["Уборщик"]);
                    if (skillCatalog.ContainsKey("Менеджер")) emp3.Skills.Add(skillCatalog["Менеджер"]);
                    if (skillCatalog.ContainsKey("Кладовщик")) emp3.Skills.Add(skillCatalog["Кладовщик"]);
                    if (skillCatalog.ContainsKey("Дизайнер")) emp3.Skills.Add(skillCatalog["Дизайнер"]);
                    Employees.Add(emp3);
                    break;
                case "ClothingStore":
                    var emp4 = new Employee { Name = "Ольга", Role = "Продавец-консультант" };
                    if (skillCatalog.ContainsKey("Продавец")) emp4.Skills.Add(skillCatalog["Продавец"]);
                    if (skillCatalog.ContainsKey("Консультант")) emp4.Skills.Add(skillCatalog["Консультант"]);
                    Employees.Add(emp4);

                    var emp5 = new Employee { Name = "Сергей", Role = "Кладовщик, Дизайнер" };
                    if (skillCatalog.ContainsKey("Кладовщик")) emp5.Skills.Add(skillCatalog["Кладовщик"]);
                    if (skillCatalog.ContainsKey("Дизайнер")) emp5.Skills.Add(skillCatalog["Дизайнер"]);
                    Employees.Add(emp5);

                    var emp6 = new Employee { Name = "Елена", Role = "Администратор" };
                    if (skillCatalog.ContainsKey("Администратор")) emp6.Skills.Add(skillCatalog["Администратор"]);
                    Employees.Add(emp6);
                    break;
                default:
                    var emp7 = new Employee { Name = "Мэри", Role = "Дизайнер, Код" };
                    if (skillCatalog.ContainsKey("Дизайнер")) emp7.Skills.Add(skillCatalog["Дизайнер"]);
                    if (skillCatalog.ContainsKey("Код")) emp7.Skills.Add(skillCatalog["Код"]);
                    Employees.Add(emp7);

                    var emp8 = new Employee { Name = "Джон", Role = "Код, Тестирование" };
                    if (skillCatalog.ContainsKey("Код")) emp8.Skills.Add(skillCatalog["Код"]);
                    if (skillCatalog.ContainsKey("Тестирование")) emp8.Skills.Add(skillCatalog["Тестирование"]);
                    Employees.Add(emp8);

                    var emp9 = new Employee { Name = "Гэри", Role = "Тестирование, Дизайнер" };
                    if (skillCatalog.ContainsKey("Тестирование")) emp9.Skills.Add(skillCatalog["Тестирование"]);
                    if (skillCatalog.ContainsKey("Дизайнер")) emp9.Skills.Add(skillCatalog["Дизайнер"]);
                    Employees.Add(emp9);
                    break;
            }
        }

        private Dictionary<string, Skill> GetSkillsForBusiness(string business)
        {
            var dict = new Dictionary<string, Skill>();

            var taskCooking = new TaskItem { Name = "Приготовление блюд", Skill = "Повар", StartTime = "09:00", EndTime = "12:00" };
            var taskServe = new TaskItem { Name = "Обслуживание гостей", Skill = "Официант", StartTime = "12:00", EndTime = "15:00" };
            var taskDesign = new TaskItem { Name = "Разработка дизайна", Skill = "Дизайнер", StartTime = "10:00", EndTime = "12:00" };
            var taskCode = new TaskItem { Name = "Разработка приложения", Skill = "Код", StartTime = "09:00", EndTime = "13:00" };
            var taskTest = new TaskItem { Name = "Тестирование функций", Skill = "Тестирование", StartTime = "13:00", EndTime = "15:00" };
            var taskSell = new TaskItem { Name = "Продажа товаров", Skill = "Продавец", StartTime = "09:00", EndTime = "12:00" };
            var taskMerch = new TaskItem { Name = "Мерчандайзинг", Skill = "Кладовщик", StartTime = "10:00", EndTime = "13:00" };
            var taskAdmin = new TaskItem { Name = "Управление запасами", Skill = "Администратор", StartTime = "11:00", EndTime = "14:00" };
            var taskCleaner = new TaskItem { Name = "Уборка помещения", Skill = "Уборщик", StartTime = "08:00", EndTime = "09:30" };
            var taskManager = new TaskItem { Name = "Управление персоналом", Skill = "Менеджер", StartTime = "14:00", EndTime = "16:00" };
            var taskStorekeeper = new TaskItem { Name = "Учет складских запасов", Skill = "Кладовщик", StartTime = "09:30", EndTime = "11:30" };

            dict["Шеф-повар"] = new Skill { Name = "Шеф-повар", AssociatedTask = taskCooking };
            dict["Повар"] = new Skill { Name = "Повар", AssociatedTask = taskCooking };
            dict["Официант"] = new Skill { Name = "Официант", AssociatedTask = taskServe };
            dict["Администратор"] = new Skill { Name = "Администратор", AssociatedTask = taskAdmin };
            dict["Уборщик"] = new Skill { Name = "Уборщик", AssociatedTask = taskCleaner };
            dict["Менеджер"] = new Skill { Name = "Менеджер", AssociatedTask = taskManager };
            dict["Кладовщик"] = new Skill { Name = "Кладовщик", AssociatedTask = taskStorekeeper };
            dict["Дизайнер"] = new Skill { Name = "Дизайнер", AssociatedTask = taskDesign };
            dict["Код"] = new Skill { Name = "Код", AssociatedTask = taskCode };
            dict["Тестирование"] = new Skill { Name = "Тестирование", AssociatedTask = taskTest };
            dict["Продавец"] = new Skill { Name = "Продавец", AssociatedTask = taskSell };
            dict["Консультант"] = new Skill { Name = "Консультант", AssociatedTask = taskSell };
            dict["Помощник"] = new Skill { Name = "Помощник", AssociatedTask = taskCleaner };
            return dict;
        }

        private void UpdateAssignedCount()
        {
            _assignedTasksCount = Employees.Sum(e => e.AssignedTasks.Count);
            AssignedCount.Text = $"Размещено: {_assignedTasksCount}/{TotalTasksCount}";
        }

        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                foreach (var employee in Employees)
                {
                    var container = EmployeesTimeline.ItemContainerGenerator.ContainerFromItem(employee);
                    if (container != null)
                    {
                        var tasksCanvas = FindVisualChild<Canvas>(container, "TasksCanvas");
                        if (tasksCanvas != null)
                            UpdateLinesAndLabels(tasksCanvas);
                    }
                }
            }), System.Windows.Threading.DispatcherPriority.Background);
        }

        private void EmployeeCanvas_Drop(object sender, DragEventArgs e)
        {
            if (e.Data.GetDataPresent(typeof(TaskItem)))
            {
                var task = e.Data.GetData(typeof(TaskItem)) as TaskItem;
                var canvas = sender as Canvas;
                var employee = canvas?.Tag as Employee;

                if (task != null && employee != null)
                {
                    if (!employee.Skills.Any(s => s.Name == task.Skill))
                    {
                        MessageBox.Show($"Сотрудник {employee.Name} не может выполнять задачу типа '{task.Skill}'!\nДоступные навыки: {string.Join(", ", employee.Skills.Select(s => s.Name))}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

                    if (!IsWithinWorkingHours(task))
                    {
                        MessageBox.Show("Задача выходит за рамки рабочего дня (08:00–17:00)!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

                    if (employee.AssignedTasks.Any(assigned => TimeIntersects(assigned, task)))
                    {
                        MessageBox.Show("Время задачи пересекается с уже назначенной задачей!", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

                    double currentHours = GetEmployeeWorkload(employee);
                    double taskHours = (TimeSpan.Parse(task.EndTime) - TimeSpan.Parse(task.StartTime)).TotalHours;
                    if (currentHours + taskHours > 8)
                    {
                        MessageBox.Show("Сотрудник перегружен! Максимум 8 часов в день.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }

                    employee.AssignedTasks.Add(task);
                    _tasks.Remove(task);
                    UpdateAssignedCount();
                    SaveAssignments();
                }
            }
        }

        private bool TimeIntersects(TaskItem a, TaskItem b)
        {
            try
            {
                var aStart = TimeSpan.Parse(a.StartTime);
                var aEnd = TimeSpan.Parse(a.EndTime);
                var bStart = TimeSpan.Parse(b.StartTime);
                var bEnd = TimeSpan.Parse(b.EndTime);
                return bStart < aEnd && bEnd > aStart;
            }
            catch { return true; }
        }

        private void ResetButton_Click(object sender, RoutedEventArgs e)
        {
            foreach (var emp in Employees)
            {
                foreach (var task in emp.AssignedTasks.ToList())
                {
                    _tasks.Add(task);
                    emp.AssignedTasks.Remove(task);
                }
            }
            UpdateAssignedCount();
            SaveAssignments();
        }

        private T FindVisualChild<T>(DependencyObject parent, string childName) where T : FrameworkElement
        {
            if (parent == null) return null;
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
            {
                var child = VisualTreeHelper.GetChild(parent, i);
                if (child is T element && element.Name == childName) return element;
                var result = FindVisualChild<T>(child, childName);
                if (result != null) return result;
            }
            return null;
        }

        private T GetAncestor<T>(DependencyObject current) where T : DependencyObject
        {
            while (current != null && !(current is T))
                current = VisualTreeHelper.GetParent(current);
            return current as T;
        }

        private void TasksCanvas_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (sender is Canvas canvas && canvas.ActualWidth > 0)
                UpdateLinesAndLabels(canvas);
        }

        private void UpdateLinesAndLabels(Canvas canvas)
        {
            var linesCanvas = canvas.FindName("LinesCanvas") as Canvas;
            if (linesCanvas != null)
                DrawTimelineLines(linesCanvas, canvas.ActualWidth);
            UpdateTimeLabelsPosition(canvas);
        }

        private void DrawTimelineLines(Canvas linesCanvas, double totalWidth)
        {
            if (totalWidth <= 0) return;
            linesCanvas.Children.Clear();
            var dayStart = new TimeSpan(8, 0, 0);
            var dayEnd = new TimeSpan(17, 0, 0);
            double height = linesCanvas.ActualHeight > 0 ? linesCanvas.ActualHeight : 85;
            double totalMinutes = (dayEnd - dayStart).TotalMinutes;

            for (int hour = 8; hour <= 17; hour++)
            {
                var time = new TimeSpan(hour, 0, 0);
                double left = ((time - dayStart).TotalMinutes / totalMinutes) * totalWidth;
                linesCanvas.Children.Add(new Line { X1 = left, Y1 = 0, X2 = left, Y2 = height, Stroke = Brushes.DarkGray, StrokeThickness = 1.5 });
            }
            for (int hour = 8; hour <= 16; hour++)
            {
                var time = new TimeSpan(hour, 30, 0);
                double left = ((time - dayStart).TotalMinutes / totalMinutes) * totalWidth;
                linesCanvas.Children.Add(new Line { X1 = left, Y1 = 0, X2 = left, Y2 = height, Stroke = Brushes.Gray, StrokeThickness = 1, StrokeDashArray = new DoubleCollection { 4, 4 } });
            }
        }

        private void UpdateTimeLabelsPosition(Canvas tasksCanvas)
        {
            var dayStart = new TimeSpan(8, 0, 0);
            var dayEnd = new TimeSpan(17, 0, 0);
            double totalMinutes = (dayEnd - dayStart).TotalMinutes;
            double canvasWidth = tasksCanvas.ActualWidth;

            var parent = tasksCanvas.Parent as FrameworkElement;
            while (parent != null && !(parent is ContentPresenter))
                parent = VisualTreeHelper.GetParent(parent) as FrameworkElement;

            if (parent != null)
            {
                var timeLabelsCanvas = FindVisualChild<Canvas>(parent, "TimeLabelsCanvas");
                if (timeLabelsCanvas != null)
                {
                    timeLabelsCanvas.Children.Clear();
                    for (int hour = 8; hour <= 17; hour++)
                    {
                        double left = ((new TimeSpan(hour, 0, 0) - dayStart).TotalMinutes / totalMinutes) * canvasWidth;
                        var textBlock = new TextBlock { Text = $"{hour}:00", Width = 50, TextAlignment = TextAlignment.Center, Foreground = (Brush)Resources["TextBrush"] };
                        Canvas.SetLeft(textBlock, left - 25);
                        Canvas.SetTop(textBlock, 0);
                        timeLabelsCanvas.Children.Add(textBlock);
                    }
                }
            }
        }

        private void TasksScrollViewer_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
        {
            var scrollViewer = sender as ScrollViewer;
            if (scrollViewer != null)
            {
                scrollViewer.ScrollToVerticalOffset(scrollViewer.VerticalOffset - e.Delta);
                e.Handled = true;
            }
        }

        private void Task_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is ListView listView)
            {
                var item = GetAncestor<ListViewItem>((DependencyObject)e.OriginalSource);
                if (item?.DataContext is TaskItem task)
                    DragDrop.DoDragDrop(listView, task, DragDropEffects.Move);
            }
        }

        private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
                DragMove();
        }

        private void ThemeButton_Click(object sender, RoutedEventArgs e)
        {
            _isDarkTheme = !_isDarkTheme;
            ApplyTheme();
            SaveThemePreference();
        }

        private void SaveThemePreference()
        {
            try
            {
                string filePath = "save.json";
                Models.SaveData saveData;
                if (File.Exists(filePath))
                {
                    saveData = JsonConvert.DeserializeObject<Models.SaveData>(File.ReadAllText(filePath));
                    if (saveData == null) saveData = new Models.SaveData();
                }
                else
                {
                    saveData = new Models.SaveData();
                }
                saveData.IsDarkTheme = _isDarkTheme;
                saveData.BusinessType = _businessType;
                File.WriteAllText(filePath, JsonConvert.SerializeObject(saveData));
            }
            catch { }
        }

        private void MinimizeButton_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
        private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();

        private void RefreshAllTimeLabels()
        {
            foreach (var employee in Employees)
            {
                var container = EmployeesTimeline.ItemContainerGenerator.ContainerFromItem(employee);
                if (container != null)
                {
                    var tasksCanvas = FindVisualChild<Canvas>(container, "TasksCanvas");
                    if (tasksCanvas != null)
                        UpdateTimeLabelsPosition(tasksCanvas);
                }
            }
        }

        private void ApplyTheme()
        {
            if (_isDarkTheme)
            {
                Resources["BackgroundBrush"] = new SolidColorBrush(Color.FromRgb(30, 30, 45));
                Resources["PanelBrush"] = new SolidColorBrush(Color.FromRgb(45, 45, 60));
                Resources["TextBrush"] = new SolidColorBrush(Colors.White);
                Resources["ButtonBrush"] = new SolidColorBrush(Color.FromRgb(58, 143, 191));
                TitleBar.Background = new SolidColorBrush(Color.FromRgb(45, 45, 60));
                ThemeButton.Content = "🌙";

                var comboBoxStyle = new Style(typeof(ComboBox));
                comboBoxStyle.Setters.Add(new Setter(ComboBox.BackgroundProperty, new SolidColorBrush(Color.FromRgb(45, 45, 60))));
                comboBoxStyle.Setters.Add(new Setter(ComboBox.ForegroundProperty, new SolidColorBrush(Colors.Black)));
                comboBoxStyle.Setters.Add(new Setter(ComboBox.BorderBrushProperty, new SolidColorBrush(Color.FromRgb(58, 143, 191))));
                Resources[typeof(ComboBox)] = comboBoxStyle;

                var comboBoxItemStyle = new Style(typeof(ComboBoxItem));
                comboBoxItemStyle.Setters.Add(new Setter(ComboBoxItem.ForegroundProperty, new SolidColorBrush(Colors.White)));
                comboBoxItemStyle.Setters.Add(new Setter(ComboBoxItem.BackgroundProperty, new SolidColorBrush(Color.FromRgb(45, 45, 60))));
                Resources[typeof(ComboBoxItem)] = comboBoxItemStyle;
            }
            else
            {
                Resources["BackgroundBrush"] = new SolidColorBrush(Colors.White);
                Resources["PanelBrush"] = new SolidColorBrush(Color.FromRgb(240, 240, 240));
                Resources["TextBrush"] = new SolidColorBrush(Colors.Black);
                Resources["ButtonBrush"] = new SolidColorBrush(Color.FromRgb(58, 143, 191));
                TitleBar.Background = new SolidColorBrush(Color.FromRgb(74, 144, 226));
                ThemeButton.Content = "☀";

                var comboBoxStyle = new Style(typeof(ComboBox));
                comboBoxStyle.Setters.Add(new Setter(ComboBox.BackgroundProperty, new SolidColorBrush(Color.FromRgb(240, 240, 240))));
                comboBoxStyle.Setters.Add(new Setter(ComboBox.ForegroundProperty, new SolidColorBrush(Colors.Black)));
                comboBoxStyle.Setters.Add(new Setter(ComboBox.BorderBrushProperty, new SolidColorBrush(Color.FromRgb(58, 143, 191))));
                Resources[typeof(ComboBox)] = comboBoxStyle;

                var comboBoxItemStyle = new Style(typeof(ComboBoxItem));
                comboBoxItemStyle.Setters.Add(new Setter(ComboBoxItem.ForegroundProperty, new SolidColorBrush(Colors.Black)));
                comboBoxItemStyle.Setters.Add(new Setter(ComboBoxItem.BackgroundProperty, new SolidColorBrush(Color.FromRgb(240, 240, 240))));
                Resources[typeof(ComboBoxItem)] = comboBoxItemStyle;
            }
            RefreshAllTimeLabels();
        }

        private void ApplyMonthButton_Click(object sender, RoutedEventArgs e)
        {
            if (_tasks.Count > 0)
            {
                MessageBox.Show($"Нераспределённых задач: {_tasks.Count}. Сначала распределите все задачи.",
                                "Невозможно применить месяц", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            ApplyMonth();
        }

        private void AddTaskButton_Click(object sender, RoutedEventArgs e)
        {
            if (SkillComboBox.SelectedItem is Skill selectedSkill)
            {
                int duration = 90;
                if (HasAnyEmployeeWithFreeSlot(selectedSkill.Name, duration, out Employee freeEmployee))
                {
                    var slot = FindFreeSlotForEmployee(freeEmployee, duration);
                    if (slot.HasValue)
                    {
                        double currentLoad = GetEmployeeWorkload(freeEmployee);
                        double taskHours = duration / 60.0;
                        if (currentLoad + taskHours > 8)
                        {
                            MessageBox.Show("Сотрудник будет перегружен! Максимум 8 часов в день.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                            return;
                        }

                        var newTask = new TaskItem
                        {
                            Name = $"{selectedSkill.Name} (доп.) {slot.Value.start:hh\\:mm}-{slot.Value.end:hh\\:mm}",
                            Skill = selectedSkill.Name,
                            StartTime = slot.Value.start.ToString(@"hh\:mm"),
                            EndTime = slot.Value.end.ToString(@"hh\:mm")
                        };
                        _tasks.Add(newTask);
                        TasksListView.ItemsSource = null;
                        TasksListView.ItemsSource = _tasks;
                        SaveAssignments();
                        MessageBox.Show($"Задача добавлена: {newTask.Name}", "Успех");
                    }
                    else
                    {
                        MessageBox.Show("Не удалось найти свободное окно.", "Ошибка");
                    }
                }
                else
                {
                    MessageBox.Show("Нет сотрудников с таким навыком, у которых есть свободное время.", "Ошибка");
                }
            }
            else
            {
                MessageBox.Show("Выберите навык.");
            }
        }

        private void ShowGraphButton_Click(object sender, RoutedEventArgs e) => ShowGraph();
        private void AutoAssignButton_Click(object sender, RoutedEventArgs e) => AutoAssignTasks();

        private void FireButton_Click(object sender, RoutedEventArgs e)
        {
            if (Employees.Count > 0)
                FireEmployee(Employees.Last());
        }

        public int TotalTasksCount => _tasks.Count + Employees.Sum(e => e.AssignedTasks.Count);

        
    }
}