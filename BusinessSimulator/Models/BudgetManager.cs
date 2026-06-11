using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace BusinessSimulator.Models
{
    public class BudgetManager : INotifyPropertyChanged
    {
        private double _budget;
        private double _taxRate;
        private double _foodCost, _salaryCost, _rentCost, _utilitiesCost, _insuranceCost;
        private double _purchaseCost, _marketingCost;
        private double _developerSalaries, _officeRent, _licensesCost;

        private string _businessType;
        private Random _rnd = new Random();

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string name = null) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

        public double Budget { get => _budget; set { _budget = value; OnPropertyChanged(); } }
        public double TaxRate { get => _taxRate; set { _taxRate = value; OnPropertyChanged(); } }

        public double Revenue { get; set; }
        public double GrossProfit { get; set; }
        public double NetProfit { get; set; }
        public double ProfitMargin { get; set; }

        // Кафе
        public double AverageCheck { get; set; }
        public int GuestCount { get; set; }
        public double FoodCost { get => _foodCost; set { _foodCost = value; OnPropertyChanged(); } }
        public double SalaryCost { get => _salaryCost; set { _salaryCost = value; OnPropertyChanged(); } }
        public double RentCost { get => _rentCost; set { _rentCost = value; OnPropertyChanged(); } }
        public double UtilitiesCost { get => _utilitiesCost; set { _utilitiesCost = value; OnPropertyChanged(); } }
        public double InsuranceCost { get => _insuranceCost; set { _insuranceCost = value; OnPropertyChanged(); } }

        // Магазин одежды
        public double Turnover { get; set; }
        public int UnitsSold { get; set; }
        public double PurchaseCost { get => _purchaseCost; set { _purchaseCost = value; OnPropertyChanged(); } }
        public double MarketingCost { get => _marketingCost; set { _marketingCost = value; OnPropertyChanged(); } }
        public double MarkupPercent { get; set; }

        // IT
        public int ActiveProjects { get; set; }
        public double AverageProjectValue { get; set; }
        public double DeveloperSalaries { get => _developerSalaries; set { _developerSalaries = value; OnPropertyChanged(); } }
        public double OfficeRent { get => _officeRent; set { _officeRent = value; OnPropertyChanged(); } }
        public double LicensesCost { get => _licensesCost; set { _licensesCost = value; OnPropertyChanged(); } }

        public void SetBusinessType(string businessType)
        {
            _businessType = businessType;
            InitParameters();
            CalculateBudget();
        }

        private void InitParameters()
        {
            switch (_businessType)
            {
                case "Cafe":
                    Budget = 30000;
                    TaxRate = 10;
                    FoodCost = 15000;
                    SalaryCost = 25000;
                    RentCost = 10000;
                    UtilitiesCost = 5000;
                    InsuranceCost = 3000;
                    break;
                case "ClothingStore":
                    Budget = 40000;
                    TaxRate = 12;
                    PurchaseCost = 20000;
                    SalaryCost = 20000;
                    RentCost = 15000;
                    MarketingCost = 5000;
                    break;
                default:
                    Budget = 50000;
                    TaxRate = 15;
                    DeveloperSalaries = 40000;
                    OfficeRent = 20000;
                    LicensesCost = 5000;
                    MarketingCost = 10000;
                    break;
            }
            CalculateBudget();
        }

        public void CalculateBudget(double seasonModifier = 1.0)
        {
            if (_businessType == "Cafe")
            {
                GuestCount = 300 + _rnd.Next(-50, 100);
                AverageCheck = 400 + (TaxRate * 5);
                Revenue = GuestCount * AverageCheck * seasonModifier;
                double totalExpenses = FoodCost + SalaryCost + RentCost + UtilitiesCost + InsuranceCost;
                GrossProfit = Revenue - totalExpenses;
                double taxAmount = GrossProfit * (TaxRate / 100);
                NetProfit = GrossProfit - taxAmount;
                ProfitMargin = (NetProfit / Revenue) * 100;
                Budget += NetProfit;
                if (Budget < 0) Budget = 0;
            }
            else if (_businessType == "ClothingStore")
            {
                UnitsSold = 200 + _rnd.Next(-30, 80);
                double avgPrice = 1500;
                Revenue = UnitsSold * avgPrice * seasonModifier;
                Turnover = Revenue;
                double totalExpenses = PurchaseCost + SalaryCost + RentCost + MarketingCost;
                GrossProfit = Revenue - totalExpenses;
                double taxAmount = GrossProfit * (TaxRate / 100);
                NetProfit = GrossProfit - taxAmount;
                MarkupPercent = (Revenue - PurchaseCost) / PurchaseCost * 100;
                Budget += NetProfit;
                if (Budget < 0) Budget = 0;
            }
            else
            {
                ActiveProjects = 3 + _rnd.Next(-1, 2);
                AverageProjectValue = 50000 + _rnd.Next(-10000, 20000);
                Revenue = ActiveProjects * AverageProjectValue * seasonModifier;
                double totalExpenses = DeveloperSalaries + OfficeRent + LicensesCost + MarketingCost;
                GrossProfit = Revenue - totalExpenses;
                double taxAmount = GrossProfit * (TaxRate / 100);
                NetProfit = GrossProfit - taxAmount;
                ProfitMargin = (NetProfit / Revenue) * 100;
                Budget += NetProfit;
                if (Budget < 0) Budget = 0;
            }

            OnPropertyChanged(nameof(Revenue));
            OnPropertyChanged(nameof(GrossProfit));
            OnPropertyChanged(nameof(NetProfit));
            OnPropertyChanged(nameof(ProfitMargin));
            OnPropertyChanged(nameof(Budget));
            if (_businessType == "Cafe")
            {
                OnPropertyChanged(nameof(GuestCount));
                OnPropertyChanged(nameof(AverageCheck));
            }
            else if (_businessType == "ClothingStore")
            {
                OnPropertyChanged(nameof(UnitsSold));
                OnPropertyChanged(nameof(Turnover));
                OnPropertyChanged(nameof(MarkupPercent));
            }
            else
            {
                OnPropertyChanged(nameof(ActiveProjects));
                OnPropertyChanged(nameof(AverageProjectValue));
            }
        }

        public void RecalculateStats(double seasonModifier = 1.0)
        {
            if (_businessType == "Cafe")
            {
                GuestCount = 300 + _rnd.Next(-50, 100);
                AverageCheck = 400 + (TaxRate * 5);
                Revenue = GuestCount * AverageCheck * seasonModifier;
                double totalExpenses = FoodCost + SalaryCost + RentCost + UtilitiesCost + InsuranceCost;
                GrossProfit = Revenue - totalExpenses;
                double taxAmount = GrossProfit * (TaxRate / 100);
                NetProfit = GrossProfit - taxAmount;
                ProfitMargin = (NetProfit / Revenue) * 100;
            }
            else if (_businessType == "ClothingStore")
            {
                UnitsSold = 200 + _rnd.Next(-30, 80);
                double avgPrice = 1500;
                Revenue = UnitsSold * avgPrice * seasonModifier;
                Turnover = Revenue;
                double totalExpenses = PurchaseCost + SalaryCost + RentCost + MarketingCost;
                GrossProfit = Revenue - totalExpenses;
                double taxAmount = GrossProfit * (TaxRate / 100);
                NetProfit = GrossProfit - taxAmount;
                MarkupPercent = (Revenue - PurchaseCost) / PurchaseCost * 100;
            }
            else
            {
                ActiveProjects = 3 + _rnd.Next(-1, 2);
                AverageProjectValue = 50000 + _rnd.Next(-10000, 20000);
                Revenue = ActiveProjects * AverageProjectValue * seasonModifier;
                double totalExpenses = DeveloperSalaries + OfficeRent + LicensesCost + MarketingCost;
                GrossProfit = Revenue - totalExpenses;
                double taxAmount = GrossProfit * (TaxRate / 100);
                NetProfit = GrossProfit - taxAmount;
                ProfitMargin = (NetProfit / Revenue) * 100;
            }

            OnPropertyChanged(nameof(Revenue));
            OnPropertyChanged(nameof(GrossProfit));
            OnPropertyChanged(nameof(NetProfit));
            OnPropertyChanged(nameof(ProfitMargin));
            if (_businessType == "Cafe")
            {
                OnPropertyChanged(nameof(GuestCount));
                OnPropertyChanged(nameof(AverageCheck));
            }
            else if (_businessType == "ClothingStore")
            {
                OnPropertyChanged(nameof(UnitsSold));
                OnPropertyChanged(nameof(Turnover));
                OnPropertyChanged(nameof(MarkupPercent));
            }
            else
            {
                OnPropertyChanged(nameof(ActiveProjects));
                OnPropertyChanged(nameof(AverageProjectValue));
            }
        }
    }
}