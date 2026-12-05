# PlateWise

A recipe sharing and weekly meal planning web application built with ASP.NET Core (.NET 10).

## Concept

## Features

- Registration, login and logout with ASP.NET Identity and two roles (User, Administrator)
- Browse recipes and view details with ingredients, times, difficulty and rating summary
- Create recipes with a dynamic ingredient list (add and remove rows, default units)
- Plain-text rendering of user content: HTML tags such as <script> or <br /> are escaped, and line breaks are kept with CSS
- Search recipes by title, description or ingredient; filter by category, difficulty and maximum total time; sort by date, title, rating or speed
- Server-side pagination that keeps all active filters in the page links
- Edit and delete recipes: only the author or an administrator can change a recipe (soft delete)
- Reviews with a 1-5 rating and comment: one active review per user per recipe, no reviews on your own recipes, authors and administrators can delete reviews; the average rating is calculated in SQL
- Favorites with an AJAX toggle button (progressive enhancement: it also works without JavaScript) and a paginated "My favorites" page
- Private weekly meal plans: add recipes to a day and meal (breakfast, lunch, dinner, snack) with the number of servings
- Shopping list generated from a plan: ingredient quantities are scaled to the planned servings, added up per ingredient and unit (kg and g, l and ml are combined), sorted alphabetically and printable
- Admin area (Admin, Administrator role only): dashboard with site statistics, category management (create, edit, delete with usage check), recipe moderation (search, pagination, delete) and user management (search, grant or remove the Administrator role)
- Live notifications with SignalR: recipe authors who are online get a toast when someone reviews or favorites their recipe (live only, notifications are not stored)
- Custom 404, 500 and generic error pages; unexpected errors are logged and users only see a reference code

## Architecture

Project | Responsibility

PlateWise.Common | Enums, role names and validation constants shared by all layers
PlateWise.Data | Entities, EF Core DbContext, Fluent API configurations, migrations, seeding
PlateWise.Services | Business logic behind interfaces, plus the models services return
PlateWise.Web | MVC controllers, Razor views, view models, Areas, SignalR hubs
PlateWise.Tests | Unit tests for the service layer

The Admin area uses the same services as the public site wherever possible (for example IRecipeService.DeleteAsync with the administrator flag), and adds services only for admin-specific rules.

Dependencies point one way only: Web -> Services -> Data -> Common. Controllers stay thin and depend on service interfaces.

### Real-time notifications

INotificationService (Services layer) builds the message and its recipient. IActivityNotifier (Web layer) delivers it through the NotificationHub with IHubContext, so the service layer stays free of SignalR. Controllers call the notifier after a successful action, and a failed notification is logged but never fails the request. The hub accepts authenticated users only and exposes no client-callable methods.

### UI structure

- _Layout defines the Styles and Scripts sections
- Partial views: _Navbar, _Footer, _LoginPartial, _Notifications, _RecipeCard, _Pagination
- Responsive Bootstrap 5 layout with a custom green theme in site.css
- View components: RecipeReviews and FavoriteButton load their own data and can be placed on any page
- MVC Area Admin with its own _ViewImports, _ViewStart and a nested layout (_AdminLayout) that adds the admin menu on top of the main layout

## Technologies

- SignalR (WebSockets with automatic fallback) for real-time notifications

## Database Design

Entity | Description

ApplicationUser | ASP.NET Identity user with a display name
Category | Recipe category (unique name)
Ingredient | Ingredient with a default measurement unit (unique name)
Recipe | Recipe with author, category, difficulty, times and servings
RecipeIngredient | Many-to-many link between recipes and ingredients with quantity and unit
Review | Rating (1-5) and comment; one active review per user per recipe
Favorite | Saved recipe per user (composite key prevents duplicates)
MealPlan | A user's named plan starting on a given date
MealPlanEntry | Recipe assigned to a date, meal type and number of servings

*Design decisions:*
- All entities except the join table inherit from BaseEntity (Id, CreatedOn, IsDeleted).
- Recipes and ingredients use soft delete through EF Core global query filters.
- Foreign keys use Restrict delete behavior so that referenced data cannot be removed by accident.
- Validation limits live in ValidationConstants and are shared by the database configuration, view models and tests.
- Database check constraints enforce review ratings (1-5) and meal plan servings.
- A filtered unique index allows a user to review a recipe again after deleting an earlier review.
- The shopping list is not stored: it is generated from meal plan entries and recipe ingredients.
- The shopping list is calculated on the fly and not stored, so it always matches the current plan and recipes.

## Services

Business logic lives in PlateWise.Services behind interfaces (Contracts), implemented in Implementations and registered in the DI container as scoped services.

Service | Responsibility

IRecipeService | Latest recipes, recipe details with rating summary, recipe creation
ICategoryService | Category lookup for forms
IIngredientService | Ingredient lookup for forms
IRecipeService (continued) | Search, filtering, sorting and pagination; edit and soft delete with ownership rules
IReviewService | Review listing, creation (duplicate and own-recipe rules) and soft delete with ownership checks
IFavoriteService | Favorite toggle, favorite state and paginated list of a user's favorites
IMealPlanService | Meal plans and entries with ownership and week rules; shopping list generation
IAdminCategoryService | Category CRUD for administrators: unique names, deletion only when no recipe uses the category
IAdminUserService | User listing with search and pagination; granting and removing the Administrator role
IAdminDashboardService | Site-wide statistics for the admin dashboard
INotificationService | Decides who is notified about a review or favorite and builds the message (no SignalR dependency)

*Design decisions*
- Services return purpose-built models (RecipeCardModel, RecipeDetailsModel) instead of entities, using AsNoTracking and projections so only needed columns are loaded.
- Business rules (existing category, unique ingredients, http/https image URL) are enforced in the service in addition to form validation, throwing BusinessRuleException.
- Controllers stay thin and only depend on service interfaces.

## Validation & Security

- Client-side validation (jQuery Validation), server-side validation (ModelState) and database constraints
- Global AutoValidateAntiforgeryToken filter protects all POST requests against CSRF
- Razor encodes all output by default, protecting against XSS
- Passwords are hashed by ASP.NET Identity; account lockout after repeated failed logins
- Login errors are generic, so registered emails can't be discovered
- returnUrl is checked with Url.IsLocalUrl, preventing open redirects
- Recipe author is taken from the authenticated user's claim, never from the form
- Enum values and ingredient ids are validated on the server to prevent parameter tampering
- Image URLs are restricted to http/https
- Ownership is enforced in the service layer (ForbiddenOperationException), not only by hiding buttons: editing or deleting someone else's recipe results in an Access Denied page
- The recipe id on edit comes from the route, never from the form body
- Search text is passed as an SQL parameter; page and page size are clamped, and invalid query strings fall back to the default list
- Review rules are enforced at four levels: data annotations, service checks, a database CHECK constraint on the rating, and a filtered unique index (one active review per user per recipe)
- The AJAX favorite toggle sends the antiforgery token with every request and is protected by the global AutoValidateAntiforgeryToken filter
- Review comments are HTML-encoded by Razor; line breaks are preserved with CSS only
- Meal plans are private: every query filters by the logged-in user's id, so another user's plan, entry or shopping list returns 404 instead of leaking data
- Entry dates must fall inside the plan's week, servings are range-checked in the service and by a database check constraint, and duplicate meals are rejected
- All controllers in the Admin area inherit AdminBaseController, which declares [Area("Admin")] and [Authorize(Roles = "Administrator")] once; a unit test fails if any admin controller loses that protection
- Administrators can't change their own role, so the last administrator can't lock themselves out; role changes update the user's security stamp and the login cookie is re-validated every minute, so removed rights stop working quickly
- Custom error pages: unhandled exceptions show a generic 500 page with a request reference, no stack trace; the error controller ignores antiforgery so failed POST requests can still render it
- Security headers on every response: X-Content-Type-Options, X-Frame-Options, Referrer-Policy, Permissions-Policy and a partial Content-Security-Policy
- An automated test fails if any POST action is reachable by anonymous users, other than login and registration
- Notification text is inserted into the page with textContent, never innerHTML

## Seeding

On startup the application applies pending migrations and seeds:

- the roles Administrator and User
- a demo administrator account, read from the Seed section of configuration

Demo administrator (development only):

Email | Password
admin@platewise.com | Admin12345

In production these values are supplied through environment variables, never from source control.

The application also seeds, when the database is empty:

- 10 categories and 40 ingredients with default units (ReferenceDataSeeder)
- 6 sample recipes written by the administrator (SampleDataSeeder), enabled with the Seed:SampleRecipes setting

All seeders are idempotent and are covered by unit tests.

## Testing

Unit tests use xUnit with the EF Core InMemory provider. Every test gets its own isolated database through TestDbContextFactory.

Run all tests:

    dotnet test



Unit tests use xUnit, Moq and the EF Core InMemory provider. Every test gets its own isolated database.

Area | What is tested

Services | Business rules, ownership checks, search and paging, shopping list maths, admin rules, notifications
Controllers | Action results, model state handling, redirects, authorization attributes
Infrastructure | Security headers, SignalR notifier, seeding, paging model

**Coverage:** the PlateWise.Services layer has 98% line coverage (measured with Coverlet).

```powershell
dotnet test
./scripts/coverage.ps1
```

## Setup Instructions

**Prerequisites:** .NET 10 SDK, SQL Server (LocalDB comes with Visual Studio) and Git.

```powershell
git clone https://github.com/Kristiyan67/PlateWise.git
cd PlateWise
dotnet run --project PlateWise.Web
```

Or open PlateWise.sln in Visual Studio and press **F5** with PlateWise.Web as the startup project.

On the first start the application creates the database, applies the migrations and seeds the data (see **Seeding**). The default connection string uses LocalDB ((localdb)\MSSQLLocalDB).

The demo administrator and the sample recipes are configured in appsettings.Development.json, which the default launch profile uses.

Log in with the demo administrator: admin@platewise.com / Admin12345.

## Deployment readiness

The application is not hosted publicly. It runs locally (see **Setup Instructions**), and it is prepared for hosting on Azure App Service with Azure SQL or any host that runs ASP.NET Core:

- Migrations and seeding run automatically at startup
- All configuration comes from appsettings*.json or environment variables, so no secrets are stored in the repository: connection string (ConnectionStrings__DefaultConnection), administrator (Seed__AdminEmail, Seed__AdminPassword, Seed__AdminDisplayName) and sample data (Seed__SampleRecipes)
- Transient SQL errors are retried automatically (EnableRetryOnFailure), which suits databases that pause when idle
- Custom error pages hide exception details in Production
- SignalR uses WebSockets with automatic fallback to long polling

## Bonus features

- **SignalR** live notifications for recipe authors (reviews and favorites)
- **AJAX** favorite toggle with progressive enhancement (works without JavaScript)
- **View components** (RecipeReviews, FavoriteButton) and a nested layout for the Admin area
- **Security extras**: response security headers and automated authorization tests
- **Coverage script** (scripts/coverage.ps1) that reproduces the coverage number