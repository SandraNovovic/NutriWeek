namespace NutriWeek.Services.Tests
{
    using System.Globalization;

    using MockQueryable;
    using Moq;

    using Data.Models;
    using Data.Models.Enums;
    using Data.Repository.Interfaces;
    using Services.Core.Data.WeeklyMenu.Response;
    using Services.Core.Interfaces;
    using Services.Core.Services;

    [TestFixture]
    public class WeeklyMenuServiceTests
    {
        private Mock<IWeeklyMenuRepository> weeklyMenuRepositoryMock = null!;

        [SetUp]
        public void SetUp()
        {
            this.weeklyMenuRepositoryMock = new Mock<IWeeklyMenuRepository>();
        }

        [Test]
        [Property("Requirement", "REQ-WMS-GETALL-01")]
        public async Task GetAllAsync_ReturnsAllWeeksForSelectedYear_Positive()
        {
            int year = 2026;

            this.weeklyMenuRepositoryMock
                .Setup(r => r.GetAllAsNoTracking())
                .Returns(new List<WeeklyMenu>().BuildMock());

            IWeeklyMenuService weeklyMenuService = this.CreateWeeklyMenuService();

            List<WeeklyMenuResponseModel> actualResult =
                await weeklyMenuService.GetAllAsync(year, "user-1");

            Assert.Multiple(() =>
            {
                Assert.That(actualResult.Count, Is.EqualTo(ISOWeek.GetWeeksInYear(year)));
                Assert.That(actualResult.All(w => w.Id == 0), Is.True);
                Assert.That(actualResult.All(w => w.TotalMeals == 0), Is.True);
            });
        }

        [Test]
        [Property("Requirement", "REQ-WMS-GETALL-02")]
        public async Task GetAllAsync_MapsExistingWeekTotalsAndDailyMenus_Positive()
        {
            int year = 2026;
            DateTime weekStart = ISOWeek.ToDateTime(year, 10, DayOfWeek.Monday);

            WeeklyMenu weeklyMenu = CreateWeeklyMenu(1, "user-1", weekStart);
            DailyMenu dailyMenu = CreateDailyMenu(1, weeklyMenu, weekStart.AddDays(1));

            Dish breakfastDish = CreateDish(1, "Oatmeal", 300, 10, 1, DishType.Vegan);
            Dish lunchDish = CreateDish(2, "Chicken Bowl", 500, 30, 2, DishType.Meat);

            dailyMenu.Meals.Add(CreateMeal(1, dailyMenu, breakfastDish, MealType.Breakfast));
            dailyMenu.Meals.Add(CreateMeal(2, dailyMenu, lunchDish, MealType.Lunch));
            weeklyMenu.DailyMenus.Add(dailyMenu);

            this.weeklyMenuRepositoryMock
                .Setup(r => r.GetAllAsNoTracking())
                .Returns(new List<WeeklyMenu>() { weeklyMenu }.BuildMock());

            IWeeklyMenuService weeklyMenuService = this.CreateWeeklyMenuService();

            List<WeeklyMenuResponseModel> actualResult =
                await weeklyMenuService.GetAllAsync(year, "user-1");

            WeeklyMenuResponseModel plannedWeek =
                actualResult.Single(w => w.StartDate.Date == weekStart.Date);

            Assert.Multiple(() =>
            {
                Assert.That(plannedWeek.Id, Is.EqualTo(1));
                Assert.That(plannedWeek.TotalCalories, Is.EqualTo(800));
                Assert.That(plannedWeek.TotalPreparationTime, Is.EqualTo(40));
                Assert.That(plannedWeek.TotalMeals, Is.EqualTo(2));
                Assert.That(plannedWeek.TotalPortions, Is.EqualTo(3));
                Assert.That(plannedWeek.DailyMenus.Count, Is.EqualTo(1));
                Assert.That(plannedWeek.DailyMenus[0].BreakfastMeals.Count, Is.EqualTo(1));
                Assert.That(plannedWeek.DailyMenus[0].LunchMeals.Count, Is.EqualTo(1));
                Assert.That(plannedWeek.DailyMenus[0].DinnerMeals, Is.Empty);
            });
        }

        [Test]
        [Property("Requirement", "REQ-WMS-GETALL-03")]
        public async Task GetAllAsync_DoesNotMapAnotherUsersWeek_Negative()
        {
            int year = 2026;
            DateTime weekStart = ISOWeek.ToDateTime(year, 15, DayOfWeek.Monday);

            WeeklyMenu weeklyMenu = CreateWeeklyMenu(1, "user-2", weekStart);

            this.weeklyMenuRepositoryMock
                .Setup(r => r.GetAllAsNoTracking())
                .Returns(new List<WeeklyMenu>() { weeklyMenu }.BuildMock());

            IWeeklyMenuService weeklyMenuService = this.CreateWeeklyMenuService();

            List<WeeklyMenuResponseModel> actualResult =
                await weeklyMenuService.GetAllAsync(year, "user-1");

            WeeklyMenuResponseModel selectedWeek =
                actualResult.Single(w => w.StartDate.Date == weekStart.Date);

            Assert.That(selectedWeek.Id, Is.EqualTo(0));
        }

        [Test]
        [Property("Requirement", "REQ-WMS-CURRENT-01")]
        public async Task GetCurrentWeekAsync_ReturnsEmptyWeekWhenNoMenuExists_Positive()
        {
            this.weeklyMenuRepositoryMock
                .Setup(r => r.GetAllAsNoTracking())
                .Returns(new List<WeeklyMenu>().BuildMock());

            IWeeklyMenuService weeklyMenuService = this.CreateWeeklyMenuService();

            WeeklyMenuResponseModel? actualResult =
                await weeklyMenuService.GetCurrentWeekAsync("user-1");

            Assert.That(actualResult, Is.Not.Null);
            Assert.Multiple(() =>
            {
                Assert.That(actualResult!.Id, Is.EqualTo(0));
                Assert.That(actualResult.TotalMeals, Is.EqualTo(0));
                Assert.That(actualResult.TotalCalories, Is.EqualTo(0));
                Assert.That(actualResult.DailyMenus, Is.Empty);
            });
        }

        [Test]
        [Property("Requirement", "REQ-WMS-CURRENT-02")]
        public async Task GetCurrentWeekAsync_ReturnsMappedCurrentWeek_Positive()
        {
            DateTime today = DateTime.Today;
            int currentYear = ISOWeek.GetYear(today);
            int currentWeekNumber = ISOWeek.GetWeekOfYear(today);
            DateTime currentWeekStart =
                ISOWeek.ToDateTime(currentYear, currentWeekNumber, DayOfWeek.Monday);

            WeeklyMenu weeklyMenu = CreateWeeklyMenu(1, "user-1", currentWeekStart);
            DailyMenu dailyMenu = CreateDailyMenu(1, weeklyMenu, currentWeekStart);
            Dish dish = CreateDish(1, "Dinner", 600, 40, 3, DishType.Fish);
            dailyMenu.Meals.Add(CreateMeal(1, dailyMenu, dish, MealType.Dinner));
            weeklyMenu.DailyMenus.Add(dailyMenu);

            this.weeklyMenuRepositoryMock
                .Setup(r => r.GetAllAsNoTracking())
                .Returns(new List<WeeklyMenu>() { weeklyMenu }.BuildMock());

            IWeeklyMenuService weeklyMenuService = this.CreateWeeklyMenuService();

            WeeklyMenuResponseModel? actualResult =
                await weeklyMenuService.GetCurrentWeekAsync("user-1");

            Assert.That(actualResult, Is.Not.Null);
            Assert.Multiple(() =>
            {
                Assert.That(actualResult!.Id, Is.EqualTo(1));
                Assert.That(actualResult.TotalMeals, Is.EqualTo(1));
                Assert.That(actualResult.TotalCalories, Is.EqualTo(600));
                Assert.That(actualResult.TotalPreparationTime, Is.EqualTo(40));
                Assert.That(actualResult.TotalPortions, Is.EqualTo(3));
                Assert.That(actualResult.DailyMenus[0].DinnerMeals.Count, Is.EqualTo(1));
            });
        }

        [Test]
        [Property("Requirement", "REQ-WMS-CURRENT-03")]
        public async Task GetCurrentWeekAsync_DoesNotReturnAnotherUsersMenu_Negative()
        {
            DateTime today = DateTime.Today;
            int currentYear = ISOWeek.GetYear(today);
            int currentWeekNumber = ISOWeek.GetWeekOfYear(today);
            DateTime currentWeekStart =
                ISOWeek.ToDateTime(currentYear, currentWeekNumber, DayOfWeek.Monday);

            WeeklyMenu weeklyMenu = CreateWeeklyMenu(1, "user-2", currentWeekStart);

            this.weeklyMenuRepositoryMock
                .Setup(r => r.GetAllAsNoTracking())
                .Returns(new List<WeeklyMenu>() { weeklyMenu }.BuildMock());

            IWeeklyMenuService weeklyMenuService = this.CreateWeeklyMenuService();

            WeeklyMenuResponseModel? actualResult =
                await weeklyMenuService.GetCurrentWeekAsync("user-1");

            Assert.That(actualResult, Is.Not.Null);
            Assert.That(actualResult!.Id, Is.EqualTo(0));
        }

        private IWeeklyMenuService CreateWeeklyMenuService()
        {
            return new WeeklyMenuService(
                this.weeklyMenuRepositoryMock.Object);
        }

        private static WeeklyMenu CreateWeeklyMenu(
            int id,
            string userId,
            DateTime weekStartDate)
        {
            return new WeeklyMenu()
            {
                Id = id,
                Title = "Weekly Menu",
                UserId = userId,
                WeekStartDate = weekStartDate,
                IsDeleted = false
            };
        }

        private static DailyMenu CreateDailyMenu(
            int id,
            WeeklyMenu weeklyMenu,
            DateTime date)
        {
            return new DailyMenu()
            {
                Id = id,
                Date = date,
                WeeklyMenuId = weeklyMenu.Id,
                WeeklyMenu = weeklyMenu,
                IsDeleted = false
            };
        }

        private static Dish CreateDish(
            int id,
            string name,
            int calories,
            int preparationTime,
            int portions,
            DishType dishType)
        {
            return new Dish()
            {
                Id = id,
                Name = name,
                Description = "Description",
                Ingredients = "Ingredients",
                Instructions = "Instructions",
                Calories = calories,
                PreparationTime = preparationTime,
                Portions = portions,
                DishType = dishType,
                IsDeleted = false
            };
        }

        private static Meal CreateMeal(
            int id,
            DailyMenu dailyMenu,
            Dish dish,
            MealType mealType)
        {
            return new Meal()
            {
                Id = id,
                DailyMenuId = dailyMenu.Id,
                DailyMenu = dailyMenu,
                DishId = dish.Id,
                Dish = dish,
                MealType = mealType,
                IsDeleted = false
            };
        }
    }
}
