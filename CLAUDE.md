# Project Overview

Project: MahamayaTraderERP

Important Rule
- Never create placeholder code.
- Always build and verify after changes.
- Do not mark tasks complete until the solution compiles successfully.
- Prefer production-ready implementations over examples.
- Use .NET 10, PostgreSQL, EF Core, MediatR, FluentValidation, and MudBlazor.

Technology:
- .NET 10
- Blazor Web App
- ASP.NET Core Web API
- PostgreSQL
- Entity Framework Core
- Clean Architecture

Architecture Rules:
- Domain has no external dependencies.
- All database access goes through Persistence.
- Web never accesses database directly.
- API contains controllers only.
- Business logic belongs in Application.
- Use dependency injection.
- Use async/await everywhere.

Coding Standards:
- C# 13
- Nullable enabled
- XML documentation on public APIs
- Avoid static state
- Prefer constructor injection
- Use Result pattern for business operations

Modules:
- Authentication
- Inventory
- Products
- Suppliers
- Customers
- Purchases
- Sales
- Returns
- Reports
