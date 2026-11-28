# NutriWeek

NutriWeek is an ASP.NET Core MVC web application for planning meals, organizing weekly menus, managing pantry ingredients, and automatically calculating shopping lists.

The project started as an ASP.NET Fundamentals application and was extended for the ASP.NET Advanced course with a layered architecture, ASP.NET Core Identity roles, an Administration Area, service-layer unit tests, pagination, search and filtering, API endpoints, security checks, structured ingredient management, and automated shopping-list calculations.

## Project Statistics

- 40 Razor views
- 13 MVC / API controllers
- 7 domain entity models
- 6 tested business services
- 85 automated service-layer tests
- 84.61% line coverage for `NutriWeek.Services.Core`


The raw Cobertura report also includes data access, migrations, generated code,
and other non-service assemblies. The figures above refer specifically to
`NutriWeek.Services.Core`, which contains the business logic targeted by the
exam coverage requirement.

This exceeds the project requirement of at least 65% coverage of business logic implemented in services.

## Features

### Dishes

- Create, view, edit, and soft-delete personal dishes.
- Use shared dishes available to all registered users.
- Categorize dishes as Meat, Fish, Vegetarian, or Vegan.
- Store calories, preparation time, portions, image URL, instructions, and structured ingredients.
- Search, filter, sort, and paginate the dishes catalogue.
- Restrict private dish modification to the owning user.

### Meals and Menus

- Add meals for a specific date and meal type.
- Edit, delete, and inspect meal details.
- Organize meals into daily menus.
- Automatically organize daily menus into weekly menus.
- Display daily and weekly totals such as calories, preparation time, portions, and meal counts.
- Keep each user's menus isolated from other users.

### Pantry

- Maintain a personal pantry for each user.
- Search existing ingredients when adding pantry items.
- Store quantities using grams, kilograms, milliliters, liters, and pieces.
- Edit and delete individual pantry items.
- Clear the current user's pantry.
- Move purchased shopping-list items directly into the pantry.
- Normalize compatible measurement units when quantities are combined.

### Shopping List

- Generate shopping lists dynamically from planned meals.
- Calculate required ingredients for an entire week or a selected day.
- Subtract ingredients already available in the user's pantry.
- Aggregate repeated ingredients across multiple dishes.
- Convert compatible units such as kilograms to grams and liters to milliliters before calculations.
- Avoid storing a separate ShoppingList entity; the list is calculated from the current menu and pantry state.

### Administration

NutriWeek contains a dedicated MVC `Admin` Area available only to users in the `Administrator` role.

Administrators can:

- View registered users and their roles.
- Assign and remove supported roles.
- Manage shared dishes.
- Add new shared dishes.
- Soft-delete and restore shared dishes.

The application prevents an administrator from removing their own `Administrator` role.

## Authentication and Authorization

NutriWeek uses ASP.NET Core Identity with the following roles:

- `User`
- `Administrator`

New application data is associated with the authenticated user's Identity ID where appropriate. Service-layer ownership checks prevent users from reading or modifying resources that belong to another user.

The `Admin` Area is protected with role-based authorization:

```csharp
[Area("Admin")]
[Authorize(Roles = AdministratorRoleName)]
```

## Architecture

The solution is separated into focused projects and layers:

```text
NutriWeekProject
│
├── NutriWeek.Web                     Web / MVC layer
│   ├── Controllers
│   ├── Areas/Admin
│   ├── Views
│   ├── API Controllers
│   └── Program.cs
├── NutriWeek.Web.ViewModels      MVC view models

├── NutriWeek.Data.Models         Entity models and enums
├── NutriWeek.Data                EF Core, repositories, configurations,
│                                 migrations and seeding
├── NutriWeek.Services.Core       Business logic services
├── NutriWeek.Services.Core.Data  Service request/response models
└── NutriWeek.Services.Tests      NUnit service-layer tests

├── NutriWeek.GCommon             Shared constants, validation and utilities

```

The application follows a Controller -> Service -> Repository -> Database flow. Controllers are responsible for HTTP and view concerns, services contain business rules, and repositories provide data access through Entity Framework Core.

Dependencies are registered through the built-in ASP.NET Core dependency injection container.

## Main Entity Models

NutriWeek contains seven main domain entities:

- `Dish`
- `Meal`
- `WeeklyMenu`
- `DailyMenu`
- `Ingredient`
- `DishIngredient`
- `PantryItem`

The central meal-planning relationship is:

```text
WeeklyMenu
    └── DailyMenu
            └── Meal
                    └── Dish
```

Structured recipe ingredients use a many-to-many-style join entity:

```text
Dish
    └── DishIngredient
            └── Ingredient
```

Pantry items reference the same `Ingredient` records, which allows shopping-list calculations to compare recipe requirements with pantry quantities by ingredient ID rather than by free-text matching.

## Design Decisions

### Structured Ingredients

Recipes keep structured ingredient rows with an ingredient name, quantity, and measurement unit. This enables reliable pantry and shopping-list calculations while the dish also keeps a readable ingredient summary for display.

### Dynamic Shopping Lists

Shopping lists are calculated dynamically instead of being persisted as separate entities. This avoids stale shopping-list data when a meal, recipe, or pantry quantity changes.

### Soft Delete

Dishes and menu-related entities support soft-delete behavior where appropriate. Deleted resources are excluded from normal user operations while shared dishes can be restored by an administrator.

### User Ownership

User-specific queries are filtered by the currently authenticated user. Ownership is verified again in service operations such as edit and delete to reduce parameter-tampering risks.

## Validation and Security

The application applies validation and security at several levels:

- Data Annotation validation on entities and view/request models.
- Server-side `ModelState` validation.
- Additional business validation in services through `BasicModelValidator` and explicit checks.
- Entity Framework Core constraints and unique indexes.
- ASP.NET Core Identity authentication and role-based authorization.
- User ownership checks for private resources.
- Global automatic antiforgery validation for unsafe MVC requests.
- Explicit antiforgery tokens for AJAX operations.
- Razor output encoding to reduce XSS risks.
- EF Core parameterized queries instead of manually composed SQL.
- Validation of enum values, identifiers, dates, quantities, and measurement units.
- Custom handling for not-found and server-error responses.

The application includes custom error pages for:

- `404 Not Found`
- `500 Server Error`

## Search, Filtering, and Pagination

The dishes catalogue supports server-side search, filtering, sorting, and pagination.

Users can filter by criteria such as:

- Dish type
- Cooking time
- Calories

Sorting options are also supported, and pagination prevents large result sets from being displayed on a single page.

The navigation search also supports filtering relevant content on the current page.

## API and AJAX

NutriWeek includes authenticated API controllers used by interactive front-end functionality.

Examples include:

```text
/api/pantry
/api/pantry/ingredients
/api/pantry/units
/api/shopping-list/week/{weeklyMenuId}
/api/shopping-list/day/{date}
```

These endpoints support pantry management, ingredient autocomplete, measurement-unit loading, and dynamic shopping-list retrieval.

## Database Seeding

The database is seeded with four shared dishes:

- Chicken Rice Bowl
- Vegetarian Pasta
- Salmon with Vegetables
- Vegan Oatmeal

Structured ingredients and quantities are added for the seeded shared dishes at application startup in an idempotent way.

Identity roles are also seeded at startup:

- `User`
- `Administrator`

An administrator account is created from configuration values rather than from credentials committed to source control.

## Unit Tests

The business/service layer is tested with:

- NUnit
- Moq
- MockQueryable.Moq
- coverlet.collector

The test project follows the same service-testing approach used during the ASP.NET Advanced course exercises: repository dependencies are mocked and service behavior is verified independently from the real database.

Current test result:

```text
Total tests: 85
Passed:      85
Failed:      0
Skipped:     0
```

Current coverage for `NutriWeek.Services.Core`:

```text
Line coverage:   84.61%
Branch coverage: 84.18%
```

This exceeds the project requirement of at least 65% coverage of business logic implemented in services.

Run the tests with:

```bash
dotnet test
```

Generate a coverage report with:

```bash
dotnet test --collect:"XPlat Code Coverage"
```

## Technology Stack

- .NET 8
- ASP.NET Core MVC
- C#
- Razor Views
- ASP.NET Core Identity
- Entity Framework Core
- Microsoft SQL Server
- Bootstrap
- HTML5 / CSS / JavaScript
- AJAX / REST-style API endpoints
- NUnit
- Moq
- MockQueryable.Moq
- Coverlet
- Git / GitHub

## Getting Started

### Prerequisites

Install:

- .NET 8 SDK
- Visual Studio 2022 or JetBrains Rider
- Microsoft SQL Server / SQL Server Express / LocalDB
- Entity Framework Core CLI tools if migrations will be applied from the command line

### 1. Clone the repository

```bash
git clone https://github.com/SandraNovovic/NutriWeek.git
cd NutriWeek
```

### 2. Restore dependencies

```bash
dotnet restore
```

### 3. Configure local secrets

The application reads the development SQL Server connection from `ConnectionStrings:SqlServerDev` and reads the seeded administrator credentials from configuration.

For local development, store these values with User Secrets instead of committing credentials to the repository:

```bash
dotnet user-secrets set --project NutriWeek "ConnectionStrings:SqlServerDev" "Server=.;Database=NutriWeek;Trusted_Connection=True;TrustServerCertificate=True;"
dotnet user-secrets set --project NutriWeek "UserSeed:AdminAccount:Email" "admin@example.com"
dotnet user-secrets set --project NutriWeek "UserSeed:AdminAccount:Password" "<strong-admin-password>"
```

Use a password that satisfies the configured ASP.NET Core Identity password requirements.

### 4. Apply the database migrations

```bash
dotnet ef database update --project NutriWeek.Data --startup-project NutriWeek
```

Alternatively, use Visual Studio Package Manager Console:

```powershell
Update-Database -Project NutriWeek.Data -StartupProject NutriWeek
```

### 5. Run the application

```bash
dotnet run --project NutriWeek
```

The exact local URL is shown in the console or in the Visual Studio launch profile.

## Error Handling

Unexpected production errors are routed to the custom server-error page. HTTP status-code handling re-executes the configured error route so that users receive a friendly 404 page instead of the default response.

During development, ASP.NET Core developer tooling is enabled to make debugging easier.

## Responsive UI

The interface uses Razor Views, Bootstrap, custom CSS, and JavaScript. The main pages are designed for modern desktop and mobile browsers and include reusable partial views and shared navigation.

## Project Highlights

- Layered ASP.NET Core architecture
- MVC Areas
- Identity users and roles
- Administrator dashboard
- Personal and shared dishes
- Structured recipe ingredients
- Daily and weekly meal planning
- Personal pantry
- Dynamic shopping-list generation
- Unit conversion during ingredient calculations
- Search, filtering, sorting, and pagination
- API/AJAX functionality
- Soft delete and restore
- Custom 404 / 500 pages
- Security and ownership checks
- Service-layer unit testing above the required coverage threshold

## Author

**Aleksandra Novovich**

ASP.NET Advanced Final Project - SoftUni, 2026
