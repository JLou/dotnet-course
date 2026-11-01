# Démo : solution de la partie 1

Ce dossier contient une solution complète de la
[partie 1 du TP](../partie-1-api-blazor.md), exercices compris : composant
`TodoRow`, page de détail et tests du validateur. Elle a été obtenue en
suivant le TP pas à pas, à partir de `aspire new aspire-starter`.

Essayez d'abord de réaliser le TP par vous-même : servez-vous de cette démo
pour comparer ou pour vous débloquer, pas comme point de départ.

## Prérequis

- SDK .NET 10 ;
- Aspire CLI ;
- Docker Desktop démarré.

## Lancer

```powershell
cd MyApp
dotnet run --project MyApp.AppHost
```

Ouvrez le dashboard dont l'URL s'affiche dans la console, puis la ressource
`webfrontend`. Arrêtez l'AppHost avec `Ctrl+C`.

## Tester

```powershell
cd MyApp
dotnet test MyApp.Contracts.Tests
```

`MyApp.ApiService/MyApp.ApiService.http` contient quelques requêtes vers l'API ;
adaptez le port à celui affiché dans le dashboard.

## Contenu

| Projet | Contenu |
|---|---|
| `MyApp.AppHost` | SQL Server avec volume, API et front (section 1.3) |
| `MyApp.ApiService` | API minimale, EF Core, FluentValidation (sections 2 à 4) |
| `MyApp.Contracts` | DTO et `CreateTodoValidator` (sections 3 et 4) |
| `MyApp.Contracts.Tests` | Tests du validateur (exercice 4.4) |
| `MyApp.Persistence` | `TodoItem` et `TodoDbContext` (section 3) |
| `MyApp.Web` | Front Blazor SSR : liste, détail, création (sections 5 et 6) |
