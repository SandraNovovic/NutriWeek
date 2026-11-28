namespace NutriWeek.Services.Tests
{
    using MockQueryable;
    using Moq;

    using Data.Models;
    using Data.Models.Enums;
    using Data.Repository.Interfaces;
    using Services.Core.Data.DailyMenu.Response;
    using Services.Core.Interfaces;
    using Services.Core.Services;

    [TestFixture]
    public class DailyMenuServiceTests
    {
        private Mock<IDailyMenuRepository> dailyMenuRepositoryMock = null!;

        [SetUp]
        public void SetUp()
        {
            this.dailyMenuRepositoryMock = new Mock<IDailyMenuRepository>();
        }

        [Test]
        [Property("Requirement", "REQ-DMS-GETALL-01")]
        public async Task GetAllAsync_ReturnsOnlyCurrentUsersDailyMenusOrderedByDate_Positive()
        {
            WeeklyMenu userWeeklyMenu = CreateWeeklyMenu(1, "user-1");
            WeeklyMenu otherWeeklyMenu = CreateWeeklyMenu(2, "user-2");

            DailyMenu laterMenu = CreateDailyMenu(1, userWeeklyMenu, new DateTime(2026, 11, 25));
            DailyMenu earlierMenu = CreateDailyMenu(2, userWeeklyMenu, new DateTime(2026, 11, 24));
            DailyMenu otherUserMenu = CreateDailyMenu(3, otherWeeklyMenu, new DateTime(2026, 11, 23));

            this.dailyMenuRepositoryMock
                .Setup(r => r.GetAllAsNoTracking())
                .Returns(
                    new List<DailyMenu>()
                    {
                        laterMenu,
                        earlierMenu,
                        otherUserMenu
                    }.BuildMock());

            IDailyMenuService dailyMenuService = this.CreateDailyMenuService();

            List<GetAllDailyMenusResponseModel> actualResult =
                await dailyMenuService.GetAllAsync("user-1");

            Assert.Multiple(() =>
            {
                Assert.That(actualResult.Count, Is.EqualTo(2));
                Assert.That(actualResult[0].Id, Is.EqualTo(2));
                Assert.That(actualResult[1].Id, Is.EqualTo(1));
            });
        }

        [Test]
        [Property("Requirement", "REQ-DMS-GETALL-02")]
        public async Task GetAllAsync_MapsTotalsAndMealsByType_Positive()
        {
            WeeklyMenu weeklyMenu = CreateWeeklyMenu(1, "user-1");
            DailyMenu dailyMenu = CreateDailyMenu(1, weeklyMenu, new DateTime(2026, 11, 24));

            Dish breakfastDish = CreateDish(1, "Oatmeal", 300, 10, 1, DishType.Vegan);
            Dish lunchDish = CreateDish(2, "Chicken", 500, 30, 2, DishType.Meat);
            Dish dinnerDish = CreateDish(3, "Salmon", 600, 40, 2, DishType.Fish);

            dailyMenu.Meals.Add(CreateMeal(1, dailyMenu, breakfastDish, MealType.Breakfast));
            dailyMenu.Meals.Add(CreateMeal(2, dailyMenu, lunchDish, MealType.Lunch));
            dailyMenu.Meals.Add(CreateMeal(3, dailyMenu, dinnerDish, MealType.Dinner));

            this.dailyMenuRepositoryMock
                .Setup(r => r.GetAllAsNoTracking())
                .Returns(new List<DailyMenu>() { dailyMenu }.BuildMock());

            IDailyMenuService dailyMenuService = this.CreateDailyMenuService();

            List<GetAllDailyMenusResponseModel> actualResult =
                await dailyMenuService.GetAllAsync("user-1");

            Assert.That(actualResult.Count, Is.EqualTo(1));

            GetAllDailyMenusResponseModel menu = actualResult[0];

            Assert.Multiple(() =>
            {
                Assert.That(menu.Calories, Is.EqualTo(1400));
                Assert.That(menu.PreparationTime, Is.EqualTo(80));
                Assert.That(menu.TotalMeals, Is.EqualTo(3));
                Assert.That(menu.Portions, Is.EqualTo(5));
                Assert.That(menu.BreakfastMeals.Count, Is.EqualTo(1));
                Assert.That(menu.LunchMeals.Count, Is.EqualTo(1));
                Assert.That(menu.DinnerMeals.Count, Is.EqualTo(1));
                Assert.That(menu.BreakfastMeals[0].DishName, Is.EqualTo("Oatmeal"));
                Assert.That(menu.LunchMeals[0].DishType, Is.EqualTo(DishType.Meat.ToString()));
                Assert.That(menu.DinnerMeals[0].MealType, Is.EqualTo(MealType.Dinner.ToString()));
            });
        }

        [Test]
        [Property("Requirement", "REQ-DMS-GETALL-03")]
        public async Task GetAllAsync_ReturnsEmptyCollectionWhenNoDailyMenusExist_Positive()
        {
            this.dailyMenuRepositoryMock
                .Setup(r => r.GetAllAsNoTracking())
                .Returns(new List<DailyMenu>().BuildMock());

            IDailyMenuService dailyMenuService = this.CreateDailyMenuService();

            List<GetAllDailyMenusResponseModel> actualResult =
                await dailyMenuService.GetAllAsync("user-1");

            Assert.NotNull(actualResult);
            Assert.Zero(actualResult.Count);
        }

        [Test]
        [Property("Requirement", "REQ-DMS-GETALL-04")]
        public async Task GetAllAsync_ReturnsDailyMenuWithEmptyMealCollections_Positive()
        {
            WeeklyMenu weeklyMenu = CreateWeeklyMenu(1, "user-1");
            DailyMenu dailyMenu = CreateDailyMenu(1, weeklyMenu, new DateTime(2026, 11, 24));

            this.dailyMenuRepositoryMock
                .Setup(r => r.GetAllAsNoTracking())
                .Returns(new List<DailyMenu>() { dailyMenu }.BuildMock());

            IDailyMenuService dailyMenuService = this.CreateDailyMenuService();

            List<GetAllDailyMenusResponseModel> actualResult =
                await dailyMenuService.GetAllAsync("user-1");

            Assert.That(actualResult.Count, Is.EqualTo(1));
            Assert.Multiple(() =>
            {
                Assert.That(actualResult[0].Calories, Is.EqualTo(0));
                Assert.That(actualResult[0].TotalMeals, Is.EqualTo(0));
                Assert.That(actualResult[0].BreakfastMeals, Is.Empty);
                Assert.That(actualResult[0].LunchMeals, Is.Empty);
                Assert.That(actualResult[0].DinnerMeals, Is.Empty);
            });
        }

        private IDailyMenuService CreateDailyMenuService()
        {
            return new DailyMenuService(
                this.dailyMenuRepositoryMock.Object);
        }

        private static WeeklyMenu CreateWeeklyMenu(int id, string userId)
        {
            return new WeeklyMenu()
            {
                Id = id,
                Title = "Weekly Menu",
                UserId = userId,
                WeekStartDate = new DateTime(2026, 11, 23),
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
