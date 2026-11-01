# Partie 1 — Comprendre et construire l'API et le front

[Présentation et prérequis](./README.md) · [Partie 2](./partie-2-keycloak.md)

## Objectifs

À la fin de cette partie, vous devez pouvoir suivre une requête depuis le
navigateur jusqu'à SQL Server, puis expliquer comment sa réponse devient du HTML.
Vous devez également pouvoir refuser une saisie invalide, **même si elle ne passe
pas par le formulaire Blazor**.

### Comment lire ce TP

Vous savez déjà programmer : ce TP ne réexplique pas les classes, les boucles ou
les conditions. En revanche, il prend le temps de présenter **ce qui est propre à
.NET** : l'organisation des projets, les packages NuGet, le démarrage d'une
application ASP.NET Core, l'injection de dépendances, EF Core, Razor, etc.

Chaque section suit le même schéma :

1. **La notion** : de quoi s'agit-il et pourquoi en a-t-on besoin ?
2. **Le code** : à recopier, mais surtout à lire ligne par ligne.
3. **Les vérifications** : ce que vous devez observer pour confirmer que vous
   avez compris.

Ne copiez pas les blocs sans lire les explications qui les suivent : les
critères de réussite de la fin portent sur votre compréhension, pas seulement
sur une application qui démarre. Un [glossaire](#glossaire) en fin de document
récapitule le vocabulaire.

## 1. Créer la solution et identifier les responsabilités

### 1.0 Solution, projets, packages : le vocabulaire de base

Une application .NET est organisée en plusieurs niveaux :

- **Le SDK .NET** fournit la commande `dotnet`, le compilateur C# et les outils
  de build. `dotnet --version` indique la version installée.
- **Un projet** (`.csproj`) est un fichier XML qui décrit **une unité de
  compilation** : le framework cible (`net10.0`), les dépendances et le type de
  sortie. Compiler un projet produit un **assembly** (`.dll`) : une bibliothèque
  réutilisable ou un programme exécutable.
- **Une solution** (`.sln` ou `.slnx`) regroupe plusieurs projets pour les
  ouvrir, compiler et tester ensemble. Elle ne contient pas de code.
- **Une référence de projet** permet à un projet d'utiliser les types publics
  d'un autre projet de la solution. Les références ont un sens : si l'API
  référence `Persistence`, `Persistence` ne connaît pas l'API.
- **Un package NuGet** est une bibliothèque publiée sur
  [nuget.org](https://www.nuget.org/), l'équivalent .NET de npm ou Maven.
  `dotnet add package` l'ajoute au `.csproj` ; la commande `dotnet restore`
  (lancée automatiquement par `build` et `run`) le télécharge.
- **Un namespace** (`namespace MyApp.Contracts;`) organise les types, comme un
  package Java. Une directive `using MyApp.Contracts;` permet ensuite d'utiliser
  ces types sans écrire leur nom complet.

Un **template** (`dotnet new ...`) génère un projet de départ. Par exemple,
`classlib` crée une bibliothèque sans point d'entrée, tandis que `webapi` crée
une application web exécutable. Ouvrez un `.csproj` après sa création : il est
court et lisible.

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
  </PropertyGroup>
</Project>
```

- `Sdk="Microsoft.NET.Sdk"` désigne une bibliothèque ou une application console.
  Une application web utilise `Microsoft.NET.Sdk.Web`, qui ajoute ASP.NET Core.
- `ImplicitUsings` ajoute automatiquement les `using` les plus courants
  (`System`, `System.Linq`, `System.Threading.Tasks`, etc.).
- `Nullable` active les **types références nullables** : `string` ne doit pas
  être `null`, `string?` peut l'être. Le compilateur signale alors les risques
  de `NullReferenceException` par des avertissements.

### 1.1 Créer la solution

Depuis le dossier qui accueillera votre application :

```powershell
aspire new aspire-starter -n MyApp -o MyApp
cd MyApp
dotnet new classlib -n MyApp.Contracts -f net10.0
dotnet new classlib -n MyApp.Persistence -f net10.0
dotnet sln add MyApp.Contracts\MyApp.Contracts.csproj MyApp.Persistence\MyApp.Persistence.csproj
dotnet add MyApp.ApiService reference MyApp.Contracts MyApp.Persistence
dotnet add MyApp.Web reference MyApp.Contracts
dotnet add MyApp.AppHost package Aspire.Hosting.SqlServer
dotnet add MyApp.Persistence package Microsoft.EntityFrameworkCore.SqlServer
dotnet add MyApp.Contracts package FluentValidation
```

Ligne par ligne :

| Commande | Effet |
|---|---|
| `aspire new aspire-starter ...` | Crée une solution avec AppHost, ServiceDefaults, une API et un front Blazor d'exemple |
| `dotnet new classlib -n ... -f net10.0` | Crée une bibliothèque de classes ciblant .NET 10 |
| `dotnet sln add ...` | Ajoute les nouveaux projets à la solution |
| `dotnet add X reference Y` | Permet au projet `X` d'utiliser les types publics de `Y` |
| `dotnet add X package P` | Ajoute la dépendance NuGet `P` au projet `X` |

Vérifiez le résultat avec `dotnet build` depuis le dossier de la solution :
tous les projets doivent compiler. Ouvrez ensuite les `.csproj` modifiés et
repérez les éléments `<ProjectReference>` et `<PackageReference>` ajoutés.

Le starter fournit l'AppHost, ServiceDefaults, l'API et le front `MyApp.Web`.
Choisissez le starter C# si la CLI propose plusieurs langages. Utilisez des
versions EF Core `10.x`, cohérentes entre les packages EF ajoutés par la suite.

Pourquoi autant de projets pour une liste de tâches ? Parce que chaque
projet a **une responsabilité** et que les références empêchent de mélanger les
couches. Par exemple, `MyApp.Web` ne référence pas `MyApp.Persistence` : il est
donc **impossible**, et pas seulement déconseillé, que le front interroge
directement la base. Le compilateur fait respecter l'architecture.

```text
MyApp.Web ─────────► MyApp.Contracts ◄───────── MyApp.ApiService
                                                       │
                                                       ▼
                                                MyApp.Persistence
```

| Projet | Responsabilité | Ne doit pas faire |
|---|---|---|
| `MyApp.AppHost` | Décrire les processus, conteneurs et dépendances | Traiter les requêtes métier |
| `MyApp.ServiceDefaults` | Configuration commune : découverte, télémétrie, santé | Contenir le domaine |
| `MyApp.Contracts` | DTO et règles de validation de la saisie | Accéder à SQL Server |
| `MyApp.Persistence` | Entités et contexte EF Core | Décider d'un statut HTTP |
| `MyApp.ApiService` | Contrat HTTP, validation et accès aux données | Produire l'interface utilisateur |
| `MyApp.Web` | Composants Blazor et client HTTP de l'API | Référencer le contexte EF |

Supprimez les exemples météo et compteur du starter, leurs liens de navigation,
leur client HTTP et les éventuels enregistrements Redis/cache de démonstration.
Concrètement, dans `MyApp.Web` :

- supprimez `Components/Pages/Counter.razor`, `Components/Pages/Weather.razor`
  et `WeatherApiClient.cs` ;
- dans `Components/Layout/NavMenu.razor`, retirez les liens « Counter » et
  « Weather » ;
- dans `Program.cs`, retirez l'enregistrement
  `builder.Services.AddHttpClient<WeatherApiClient>(...)` : sinon le projet ne
  compile plus, puisque la classe n'existe plus. Ce fichier sera entièrement
  remplacé en 5.3.

Supprimez aussi les fichiers `Class1.cs` générés dans `MyApp.Contracts` et
`MyApp.Persistence`, puis relancez `dotnet build`.

Dans l'AppHost, remplacez l'exemple généré par l'orchestration ci-dessous ;
ne déclarez pas deux fois la même API.

### 1.2 Qu'est-ce qu'Aspire ?

Une application web réelle comporte plusieurs **processus** : ici, une API, un
front et un serveur SQL Server. Sans outil, il faudrait lancer chacun d'eux à la
main, démarrer un conteneur Docker pour la base, puis recopier les adresses et
mots de passe dans la configuration de chaque projet.

**Aspire** décrit cet ensemble **en C#**, dans le projet `AppHost` :

- chaque élément est une **ressource** : un projet .NET, un conteneur, une base ;
- les **références** entre ressources indiquent qui a besoin de qui ;
- au lancement, Aspire démarre les ressources, injecte la configuration
  nécessaire (adresses, chaînes de connexion) et ouvre un **dashboard**
  affichant leur état, leurs logs et les **traces** des requêtes.

Le projet `ServiceDefaults` est une bibliothèque partagée par l'API et le front.
Sa méthode `AddServiceDefaults()` active des comportements communs :
découverte de services, télémétrie (OpenTelemetry), health checks et
résilience des appels HTTP. Ouvrez son fichier `Extensions.cs` pour les repérer.

Aspire sert ici au **développement local**. Il ne remplace ni ASP.NET Core,
qui traite les requêtes HTTP, ni EF Core, qui accède à la base.

### 1.3 Orchestrer SQL Server, l'API et le front

Dans le point d'entrée de l'AppHost :

```csharp
var builder = DistributedApplication.CreateBuilder(args);

var database = builder.AddSqlServer("sql")
    .WithDataVolume()
    .AddDatabase("todos");

var api = builder.AddProject<Projects.MyApp_ApiService>("apiservice")
    .WithReference(database)
    .WaitFor(database);

builder.AddProject<Projects.MyApp_Web>("webfrontend")
    .WithReference(api)
    .WaitFor(api);

builder.Build().Run();
```

Ce code utilise le **pattern builder**, omniprésent en .NET : on crée un
`builder`, on le configure par des appels chaînés, puis `Build()` produit
l'objet final que `Run()` démarre. Chaque méthode `With...` renvoie la
ressource configurée, ce qui permet d'enchaîner les appels.

- `AddSqlServer("sql")` déclare un conteneur SQL Server ; Aspire génère son mot
  de passe administrateur. `AddDatabase("todos")` déclare une base dans ce serveur.
- `Projects.MyApp_ApiService` est un type **généré automatiquement** à partir
  des références de projets de l'AppHost (les points du nom deviennent `_`).
  Il permet de désigner le projet sans écrire son chemin.
- Les noms `"sql"`, `"todos"`, `"apiservice"` et `"webfrontend"` identifient les
  ressources dans le dashboard et dans la configuration injectée.

- `WithReference(database)` transmet notamment `ConnectionStrings__todos` à
  l'API. Il ne crée ni vos tables ni vos migrations.
- `WithReference(api)` permet au front de découvrir l'adresse de l'API.
- `WaitFor` attend que la dépendance soit prête selon les informations de santé
  disponibles. Cela ne remplace pas l'initialisation du schéma applicatif.
- Le volume conserve les données quand le conteneur est recréé. Ce n'est pas
  une sauvegarde et ce n'est pas un mécanisme de migration.

**Comment la chaîne de connexion arrive-t-elle dans l'API ?** Aspire définit une
**variable d'environnement** `ConnectionStrings__todos` pour le processus de
l'API. La configuration .NET lit plusieurs sources (`appsettings.json`,
`appsettings.Development.json`, variables d'environnement, arguments, secrets
utilisateur) et les fusionne. Le double souligné `__` représente un niveau de
hiérarchie : la variable correspond à la clé `ConnectionStrings:todos`, comme si
elle était écrite dans `appsettings.json` :

```json
{
  "ConnectionStrings": {
    "todos": "Server=...;Database=todos;..."
  }
}
```

Le code de l'API lira cette valeur sans savoir qu'elle vient d'Aspire.

**À observer :** dans le dashboard, repérez les ressources, leurs endpoints et
leurs journaux. Ne copiez pas les chaînes de connexion contenant des mots de
passe dans votre dépôt ou votre compte rendu.

## 2. Comprendre ASP.NET Core avant d'ajouter la base

**ASP.NET Core** est le framework web de .NET. Il comprend un serveur HTTP
intégré (**Kestrel**), un système de routage, la sérialisation JSON, la
configuration, les logs et l'injection de dépendances. Les API et Blazor
reposent tous deux sur ce socle commun.

### 2.1 Le démarrage et le pipeline

Remplacez d'abord le point d'entrée de l'API par ce programme minimal :

```csharp
var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
builder.Services.AddProblemDetails();

var app = builder.Build();
app.UseExceptionHandler(new ExceptionHandlerOptions
{
    // Une requête mal formée reste une erreur client (400), pas une panne (500).
    StatusCodeSelector = exception =>
        exception is BadHttpRequestException badRequest ? badRequest.StatusCode : 500
});

app.Use(async (context, next) =>
{
    app.Logger.LogInformation("Début {Method} {Path}",
        context.Request.Method, context.Request.Path);
    await next(context);
    app.Logger.LogInformation("Fin {Status}", context.Response.StatusCode);
});

app.MapGet("/api/hello/{name}", (string name, int? repeat) =>
{
    if (repeat is < 1 or > 5)
        return Results.BadRequest(new { message = "repeat doit être entre 1 et 5." });

    return Results.Ok(Enumerable.Repeat($"Bonjour {name}", repeat ?? 1));
});

app.MapDefaultEndpoints();
app.Run();
```

**Où est la méthode `Main` ?** `Program.cs` utilise des **instructions de
niveau supérieur** (*top-level statements*) : le compilateur génère la classe
`Program` et sa méthode `Main` autour de ce code. `args` correspond aux arguments
de la ligne de commande.

Le programme se lit en deux phases, séparées par `builder.Build()` :

```text
Phase 1 : CONFIGURATION                     Phase 2 : EXÉCUTION
var builder = CreateBuilder(args)           var app = builder.Build()
builder.Services.Add...()                   app.Use...()      ← middlewares
  → enregistrer les services                app.Map...()      ← endpoints
                                            app.Run()         ← écoute HTTP
```

Après `Build()`, la liste des services est figée : on ne peut plus en ajouter.

`CreateBuilder` prépare la configuration, les logs et le conteneur DI.
`builder.Services` décrit comment construire les services ; `Build` construit
l'application. Les middlewares entourent le traitement HTTP : ils peuvent appeler
la suite avec `next`, puis reprendre la main, ou interrompre le traitement.
`MapGet` associe une route et une méthode HTTP à un handler. `Run` démarre l'hôte.

**Le pipeline de middlewares.** Chaque requête traverse les middlewares dans
l'ordre de leur déclaration, atteint l'endpoint, puis la réponse les retraverse
en sens inverse :

```text
Requête  ─► UseExceptionHandler ─► votre middleware de log ─► endpoint MapGet
Réponse  ◄─ UseExceptionHandler ◄─ votre middleware de log ◄─ Results.Ok(...)
```

Dans le middleware `app.Use(async (context, next) => ...)` :

- `context` est le `HttpContext` : il contient la requête (`context.Request`,
  méthode, chemin, headers, corps) et la réponse en construction
  (`context.Response`, statut, headers, corps) ;
- `await next(context)` appelle la suite du pipeline. Le code placé **avant**
  s'exécute à l'aller, celui placé **après** s'exécute au retour, quand le statut
  de la réponse est connu. Sans appel à `next`, la requête s'arrête là.

**Les endpoints.** `MapGet("/api/hello/{name}", handler)` signifie : « pour une
requête GET dont le chemin correspond à ce modèle, exécuter ce handler ».
`{name}` est un **paramètre de route**. Le handler est une **expression lambda**
(`(paramètres) => corps`) dont ASP.NET Core analyse les paramètres pour savoir
comment les remplir (voir 2.2).

**Les résultats.** La classe `Results` fabrique des réponses HTTP :
`Results.Ok(objet)` produit un `200` avec l'objet sérialisé en JSON,
`Results.BadRequest(...)` un `400`, `Results.NotFound()` un `404`, etc.
La sérialisation JSON est faite par `System.Text.Json` ; par défaut, les noms de
propriétés C# (`Title`) deviennent du camelCase en JSON (`title`).

**Quelques syntaxes C# utilisées ici :**

- `int? repeat` est un entier **nullable** : il vaut `null` si le paramètre
  `repeat` est absent de l'URL. `repeat ?? 1` signifie « `repeat`, ou `1` s'il est
  `null` ».
- `repeat is < 1 or > 5` est du **pattern matching** : vrai si la valeur est
  inférieure à 1 ou supérieure à 5 (et faux si elle est `null`).
- `$"Bonjour {name}"` est une **chaîne interpolée**.
- `new { message = "..." }` crée un **type anonyme**, sérialisé en
  `{"message": "..."}`.

**Les logs structurés.** `LogInformation("Début {Method} {Path}", ...)` utilise
un **modèle de message** et non une chaîne interpolée. Les valeurs sont
conservées comme des champs nommés (`Method`, `Path`) : le dashboard peut les
filtrer et les rechercher. N'écrivez pas `LogInformation($"Début {method}")`.

L'ordre compte : un middleware de gestion d'erreur doit entourer le code dont il
veut intercepter les exceptions. Plus tard, l'authentification sera placée avant
l'autorisation.

**Pourquoi ce `StatusCodeSelector` ?** `UseExceptionHandler` transforme toute
exception non interceptée en réponse `problem+json`, par défaut avec le statut
`500`. Or, en environnement `Development`, quand ASP.NET Core n'arrive pas à
remplir un paramètre (`repeat=abc` ne se convertit pas en `int`, corps JSON
mal formé…), il **lève** une `BadHttpRequestException` au lieu de répondre
directement `400`, pour que l'erreur soit visible dans les logs. Sans le
sélecteur, cette erreur du client deviendrait un `500`, c'est-à-dire une panne
du serveur. Le sélecteur reprend le statut porté par l'exception (`400`) et
garde `500` pour toutes les autres.

Lancez l'ensemble :

```powershell
dotnet run --project MyApp.AppHost
```

`dotnet run` compile puis lance le projet indiqué. Ici, on lance l'AppHost, qui
lance à son tour toutes les autres ressources. La console affiche l'URL du
dashboard Aspire : ouvrez-la.

Arrêtez toujours l'AppHost avec `Ctrl+C` dans son terminal : Aspire arrête alors
proprement le conteneur SQL Server. Si le processus est tué brutalement, le
conteneur peut rester actif ; au lancement suivant, le nouveau conteneur
s'arrête aussitôt avec le message `Another instance of the application is
already running`, car deux SQL Server ne peuvent pas utiliser le même volume.
Supprimez alors l'ancien conteneur (`docker ps -a` puis `docker rm -f <nom>`)
et relancez.

Depuis le dashboard, récupérez l'URL de l'API. Dans un second terminal :

```powershell
$api = "https://localhost:PORT_API"
curl.exe -i "$api/api/hello/Ada?repeat=2"
```

Remplacez `PORT_API` par le port réel, sans désactiver la vérification TLS.

`curl.exe -i` affiche la ligne de statut et les headers de la réponse avant son
corps : prenez l'habitude de les lire, pas seulement le JSON.

**Expériences :**

1. Comparez `repeat=2`, `repeat=0` et `repeat=abc`.
2. Appelez une route inexistante, puis utilisez POST sur la route GET.
3. Expliquez la différence entre le `400` du binding (`abc`) et celui décidé
   par le handler (`0`). Retrouvez les statuts et l'ordre des logs.

### 2.2 Binding, DI et durées de vie

**Le binding** (liaison de modèle) est le mécanisme qui remplit
automatiquement les paramètres d'un handler à partir de la requête.
ASP.NET Core examine le nom et le type de chaque paramètre. Un paramètre de
handler peut venir :

- de la route : `int id` pour `/api/todos/{id:int}` ;
- de la query string : `int? limit` ;
- du corps JSON : `CreateTodoRequest request` ;
- de la DI : `TodoDbContext db`, un logger ou un validateur enregistré ;
- du contexte HTTP : `HttpContext`, `ClaimsPrincipal` ou `CancellationToken`.

Pour `GET /api/hello/Ada?repeat=2`, `name` vient de la route (`{name}`) et
`repeat` de la query string. Si `repeat=abc`, la conversion en `int` échoue :
ASP.NET Core répond `400` **sans exécuter le handler**. Un type complexe dans
un POST, comme `CreateTodoRequest`, est lu comme du JSON dans le corps.
On peut forcer une source avec des attributs tels que `[FromRoute]`,
`[FromQuery]`, `[FromBody]` ou `[FromServices]`.

Le binding n'est pas une validation métier : désérialiser un objet ne garantit
pas que son titre est acceptable.

**L'injection de dépendances (DI).** Une classe ne crée pas elle-même les objets
dont elle a besoin : elle les **déclare** (paramètres du constructeur ou du
handler) et un **conteneur** les lui fournit. Cela se fait en deux temps :

1. **Enregistrement**, avant `Build()` : on indique au conteneur quel type
   construire pour quel besoin.

   ```csharp
   builder.Services.AddScoped<IValidator<CreateTodoRequest>, CreateTodoValidator>();
   // « Quand on demande IValidator<CreateTodoRequest>, fournis un CreateTodoValidator. »
   ```

2. **Résolution**, à l'exécution : quand un handler déclare un paramètre
   `IValidator<CreateTodoRequest> validator`, le conteneur crée l'objet (et ses
   propres dépendances) puis le transmet.

Pourquoi demander une interface plutôt qu'une classe concrète ? Le code qui
l'utilise ne dépend que du contrat ; on peut remplacer l'implémentation, par
exemple par un faux objet dans un test, sans modifier ce code. Les méthodes
`AddXxx` des bibliothèques (`AddDbContext`, `AddHttpClient`, `AddProblemDetails`)
sont simplement des raccourcis qui enregistrent plusieurs services d'un coup.

Reliez cela aux durées de vie DI :

- **Transient** : une instance par résolution ;
- **Scoped** : une instance par scope, généralement par requête HTTP ici ;
- **Singleton** : une instance partagée par toute l'application.

| Durée de vie | Méthode | Exemple adapté |
|---|---|---|
| Transient | `AddTransient<T>()` | Petit service sans état, peu coûteux à créer |
| Scoped | `AddScoped<T>()` | `DbContext`, service lié à l'utilisateur de la requête |
| Singleton | `AddSingleton<T>()` | Cache en mémoire, configuration immuable |

Règle importante : un service ne doit pas dépendre d'un service à durée de vie
**plus courte**. Un singleton qui recevrait un `DbContext` le garderait pour
toujours et le partagerait entre toutes les requêtes. En développement,
ASP.NET Core détecte ce cas et lève une exception au démarrage.

`DbContext` est scoped et ne supporte pas des opérations concurrentes sur une
même instance. Ne le stockez pas dans un singleton ; attendez chaque opération
asynchrone avant d'en commencer une autre sur ce contexte.

**`async`, `await` et `Task`.** Une méthode `async` qui renvoie `Task<T>`
s'exécute de manière asynchrone : pendant une attente d'entrée/sortie (requête
SQL, appel HTTP), le thread est libéré pour traiter d'autres requêtes au lieu
de rester bloqué. `await` attend le résultat sans bloquer. Par convention, ces
méthodes portent le suffixe `Async`. N'utilisez jamais `.Result` ou `.Wait()`
sur une `Task` dans une application web : cela bloque un thread et peut provoquer
des interblocages.

Le `CancellationToken` est un signal d'annulation : ASP.NET Core le déclenche si
le client abandonne la requête (onglet fermé, délai dépassé). En le transmettant
aux opérations asynchrones, on évite de poursuivre un travail devenu inutile.

## 3. Définir les contrats et la persistance

Nous allons créer deux familles de types qui se ressemblent mais n'ont pas le
même rôle :

- les **DTO** (*Data Transfer Objects*) de `MyApp.Contracts` décrivent ce qui
  circule en JSON entre le front et l'API : c'est le **contrat HTTP** ;
- les **entités** de `MyApp.Persistence` décrivent ce qui est stocké en base :
  c'est le **modèle de persistance**.

Les séparer permet de faire évoluer la base sans casser les clients de l'API,
et d'empêcher un client d'envoyer des champs qu'il ne doit pas contrôler.

Dans `MyApp.Contracts`, supprimez la classe vide du template et créez les types
suivants, avec le namespace indiqué :

```csharp
namespace MyApp.Contracts;

public sealed class CreateTodoRequest
{
    public string Title { get; set; } = "";
}

public sealed record TodoResponse(int Id, string Title, bool IsCompleted);
```

Quelques éléments de syntaxe C# :

- `namespace MyApp.Contracts;` (avec point-virgule) est un namespace de
  **portée fichier** : il s'applique à tout le fichier, sans accolades.
- `public string Title { get; set; } = "";` est une **propriété
  auto-implémentée** : le compilateur génère le champ privé et ses accesseurs.
  La valeur initiale `""` évite un `null` et satisfait les types nullables.
- `sealed` interdit l'héritage : ces types n'ont pas vocation à être étendus.
- `record TodoResponse(int Id, ...)` est un **record positionnel** : en une
  ligne, le compilateur génère un constructeur, des propriétés en lecture seule,
  l'égalité par valeur et un `ToString` lisible. C'est idéal pour une réponse
  immuable. `CreateTodoRequest` reste une classe modifiable, car le formulaire
  Blazor modifiera sa propriété `Title` pendant la saisie.

Un DTO de création ne contient pas d'`Id`. Une entité EF peut avoir des propriétés
internes qui ne doivent pas être modifiables par le client : ce sont deux
contrats distincts, même si leurs formes sont proches aujourd'hui.

### 3.1 Les concepts de base d'EF Core

> Documentation de référence :
> [vue d'ensemble d'EF Core](https://learn.microsoft.com/ef/core/) ·
> [tutoriel « première application »](https://learn.microsoft.com/ef/core/get-started/overview/first-app).
> Prenez le temps de lire au moins la vue d'ensemble : EF Core sera au cœur de
> votre projet de fin de trimestre.

#### Pourquoi un ORM ?

Une base relationnelle stocke des **lignes** dans des **tables** ; votre code
manipule des **objets**. Sans outil, il faudrait écrire chaque requête SQL à la
main, ouvrir une connexion, lire les colonnes une à une et les recopier dans des
objets, puis faire l'inverse pour chaque insertion ou mise à jour.

**Entity Framework Core** (EF Core) est l'**ORM** (*Object-Relational Mapper*)
officiel de .NET. Il automatise cette correspondance :

```text
  Code C#                         EF Core                        SQL Server
  ───────                         ───────                        ──────────
  classe TodoItem      ◄──── modèle (mapping) ────►      table Todos
  propriété Title      ◄────────────────────────►        colonne Title
  requête LINQ         ──── traduction ──────────►        SELECT ... WHERE ...
  objets TodoItem      ◄─── matérialisation ──────        lignes du résultat
  db.Add + SaveChanges ──── génération ──────────►        INSERT / UPDATE / DELETE
```

EF Core ne vous dispense pas de connaître SQL : il génère du SQL que vous devez
savoir lire, et de mauvaises requêtes LINQ produisent de mauvaises requêtes SQL.

#### 1. Le modèle : entités, clés et propriétés

Une **entité** est une classe C# ordinaire dont chaque instance correspond à une
ligne d'une table. Chaque propriété publique avec `get`/`set` devient une
colonne. EF Core construit au démarrage un **modèle** : la description de toutes
les entités, de leurs colonnes, clés et relations.

Ce modèle est obtenu en combinant trois sources, de la moins à la plus
prioritaire :

| Source | Exemple | Quand l'utiliser |
|---|---|---|
| **Conventions** | Une propriété `Id` devient la clé primaire | Par défaut, sans rien écrire |
| **Annotations** (attributs) | `[MaxLength(100)]` sur la propriété | Règles simples, visibles sur la classe |
| **API Fluent** | `.Property(t => t.Title).HasMaxLength(100)` dans `OnModelCreating` | Configuration complète, sans polluer l'entité |

Ce TP utilise les conventions et l'API Fluent : l'entité reste une classe simple
et toute la configuration de la base est regroupée dans le `DbContext`.

Toute entité a besoin d'une **clé primaire**. Une propriété nommée `Id` (ou
`TodoItemId`) est reconnue automatiquement ; si elle est de type `int`, SQL Server
génère sa valeur à l'insertion.

Documentation : [création du modèle](https://learn.microsoft.com/ef/core/modeling/) ·
[clés](https://learn.microsoft.com/ef/core/modeling/keys) ·
[propriétés et types de colonnes](https://learn.microsoft.com/ef/core/modeling/entity-properties).

#### 2. Le `DbContext` : la session de travail

Le **`DbContext`** est la classe centrale d'EF Core. Vous en créez une classe
dérivée (ici `TodoDbContext`) qui :

- **expose les tables** sous forme de propriétés `DbSet<T>` ;
- **définit le modèle** dans `OnModelCreating` ;
- **ouvre et ferme les connexions** à la base quand c'est nécessaire ;
- **suit les entités** qu'il a chargées ou qu'on lui a confiées
  (*change tracking*) ;
- **enregistre les modifications** avec `SaveChangesAsync`.

Un `DbContext` est conçu pour une **unité de travail courte** : on le crée, on
fait quelques lectures et écritures, on sauvegarde, puis on le libère. Dans une
application web, cela correspond naturellement à **une requête HTTP** : c'est
pourquoi `AddDbContext` l'enregistre avec la durée de vie *scoped* (voir 2.2).
Un `DbContext` n'est **pas thread-safe** : ne lancez jamais deux opérations en
parallèle sur la même instance.

Le `DbContext` ne connaît ni la base ni le moteur : ces informations lui sont
données par des **options** (`DbContextOptions`), que la DI construit à partir
de `UseSqlServer(chaîne de connexion)`.

Documentation : [durée de vie, configuration et initialisation du DbContext](https://learn.microsoft.com/ef/core/dbcontext-configuration/).

#### 3. Le `DbSet<T>` : le point d'entrée des requêtes

Un **`DbSet<TodoItem>`** représente la table `Todos`. On l'utilise de deux
façons :

- **pour lire**, comme point de départ d'une requête LINQ :
  `db.Todos.Where(...).OrderBy(...)` ;
- **pour écrire**, en lui confiant des entités : `db.Todos.Add(todo)`,
  `db.Todos.Remove(todo)`.

Un `DbSet` n'est **pas** une liste en mémoire contenant toute la table : c'est une
porte d'entrée vers la base.

#### 4. Interroger avec LINQ : exécution différée

Vous connaissez LINQ sur les collections en mémoire (`IEnumerable<T>`), où
`Where` et `Select` exécutent des lambdas C# élément par élément. Sur un
`DbSet`, ces mêmes méthodes travaillent sur un **`IQueryable<T>`** :

- elles **n'exécutent rien** : elles construisent une description de la requête
  (un **arbre d'expression**) ;
- la requête n'est envoyée à la base que lorsqu'un résultat est réellement
  demandé, par une méthode **d'exécution** : `ToListAsync`,
  `SingleOrDefaultAsync`, `FirstOrDefaultAsync`, `CountAsync`, `AnyAsync`, ou une
  boucle `foreach`.

```csharp
// À lire, pas à recopier : exemple d'exécution différée.
IQueryable<TodoItem> query = db.Todos.Where(t => !t.IsCompleted); // aucun SQL
query = query.OrderBy(t => t.Title);                                // toujours aucun SQL
List<TodoItem> result = await query.ToListAsync(ct);               // SELECT ... WHERE ... ORDER BY ...
```

Conséquences pratiques :

- Filtrez (`Where`) et projetez (`Select`) **avant** la méthode d'exécution, pour
  que le travail soit fait par SQL Server et que seules les données utiles
  transitent. Un `ToListAsync()` placé trop tôt charge toute la table en mémoire.
- Les lambdas sont **traduites en SQL**, pas exécutées. Si vous y appelez une de
  vos méthodes C#, EF Core ne saura pas la traduire et lèvera une exception.
- Utilisez les versions `...Async` dans une application web, avec le
  `CancellationToken` de la requête.

Documentation : [interroger des données](https://learn.microsoft.com/ef/core/querying/) ·
[comment fonctionnent les requêtes](https://learn.microsoft.com/ef/core/querying/how-query-works) ·
[évaluation client et serveur](https://learn.microsoft.com/ef/core/querying/client-eval) ·
[requêtes efficaces](https://learn.microsoft.com/ef/core/performance/efficient-querying).

#### 5. Le suivi des modifications et `SaveChanges`

Le `DbContext` garde la trace des entités qu'il connaît, avec un **état** :

| État | Signification | SQL généré par `SaveChangesAsync` |
|---|---|---|
| `Added` | Entité ajoutée avec `Add`, pas encore en base | `INSERT` |
| `Unchanged` | Entité chargée depuis la base, non modifiée | Aucun |
| `Modified` | Entité chargée puis dont une propriété a changé | `UPDATE` des colonnes modifiées |
| `Deleted` | Entité passée à `Remove` | `DELETE` |
| `Detached` | Entité inconnue du contexte | Aucun |

Modifier une entité suivie suffit donc à préparer un `UPDATE` : il n'existe pas
de méthode `Update` à appeler pour une entité chargée par ce même contexte.

```csharp
// À lire, pas à recopier : modification d'une tâche existante.
var todo = await db.Todos.SingleOrDefaultAsync(t => t.Id == id, ct); // Unchanged
if (todo is not null)
{
    todo.IsCompleted = true;            // devient Modified
    await db.SaveChangesAsync(ct);      // UPDATE [Todos] SET [IsCompleted] = 1 WHERE [Id] = ...
}
```

`SaveChangesAsync` envoie toutes les modifications en attente **dans une
transaction** : soit elles réussissent toutes, soit aucune n'est appliquée.
Après un `INSERT`, EF Core récupère la clé générée par la base et la place dans
la propriété `Id` de l'entité.

Le suivi a un coût. Pour une lecture seule, comme l'affichage d'une liste,
`AsNoTracking()` indique à EF Core de ne pas suivre les entités chargées. Une
**projection** avec `Select(... => new TodoResponse(...))` ne charge même pas
d'entités : seules les colonnes demandées sont lues.

Documentation : [suivi des modifications](https://learn.microsoft.com/ef/core/change-tracking/) ·
[enregistrer des données](https://learn.microsoft.com/ef/core/saving/) ·
[requêtes avec ou sans suivi](https://learn.microsoft.com/ef/core/querying/tracking).

#### 6. Le provider : le lien avec un moteur précis

EF Core lui-même ne sait parler à aucune base. Un **provider**, distribué sous
forme de package NuGet, traduit vers un moteur précis :
`Microsoft.EntityFrameworkCore.SqlServer` pour SQL Server, `Npgsql.EntityFrameworkCore.PostgreSQL`
pour PostgreSQL, `Microsoft.EntityFrameworkCore.Sqlite` pour SQLite, etc.
Le provider est choisi par `UseSqlServer(...)` lors de l'enregistrement du
contexte. Le code LINQ reste le même, mais certaines fonctionnalités ou
traductions diffèrent d'un moteur à l'autre.

Documentation : [provider SQL Server](https://learn.microsoft.com/ef/core/providers/sql-server/).

#### 7. Créer et faire évoluer le schéma

Le modèle C# doit correspondre au schéma réel de la base. Deux approches :

- **`EnsureCreated`** crée la base et les tables à partir du modèle si elles
  n'existent pas. C'est simple, mais il ne sait pas **modifier** un schéma
  existant. Nous l'utilisons dans ce TP pour démarrer rapidement (voir 3.2).
- **Les migrations** enregistrent chaque évolution du modèle sous forme de
  fichiers C# versionnés (`dotnet ef migrations add AjoutPriorite`), puis les
  appliquent dans l'ordre (`dotnet ef database update`). C'est l'approche
  attendue dès que des données doivent survivre aux évolutions du modèle, donc
  dans votre projet.

Documentation : [EnsureCreated](https://learn.microsoft.com/ef/core/managing-schemas/ensure-created) ·
[migrations](https://learn.microsoft.com/ef/core/managing-schemas/migrations/).

#### 8. Voir le SQL généré

Pour comprendre ce que fait EF Core, **lisez le SQL qu'il exécute**. Dans
`appsettings.Development.json` de l'API, ajoutez la catégorie de log des
commandes SQL :

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning",
      "Microsoft.EntityFrameworkCore.Database.Command": "Information"
    }
  }
}
```

Chaque requête apparaît alors dans les logs de l'API, visibles dans le dashboard
Aspire. Faites-le dès maintenant : vous en aurez besoin en 4.2.

Documentation : [journalisation et diagnostics](https://learn.microsoft.com/ef/core/logging-events-diagnostics/).

#### Pour aller plus loin

Ce TP n'utilise qu'une seule entité. Votre projet en aura plusieurs, reliées
entre elles (une tâche appartient à une liste, une liste à un utilisateur…).
Ces liens s'expriment par des **propriétés de navigation** et des **clés
étrangères** : lisez la page sur les
[relations](https://learn.microsoft.com/ef/core/modeling/relationships) avant
de concevoir votre modèle.

#### Appliquer ces notions au TP

Dans `MyApp.Persistence`, créez ces types :

```csharp
using Microsoft.EntityFrameworkCore;

namespace MyApp.Persistence;

public sealed class TodoItem
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public bool IsCompleted { get; set; }
}

public sealed class TodoDbContext(DbContextOptions<TodoDbContext> options)
    : DbContext(options)
{
    public DbSet<TodoItem> Todos => Set<TodoItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TodoItem>()
            .Property(todo => todo.Title)
            .HasMaxLength(100)
            .IsRequired();
    }
}
```

Ce que fait ce code :

- **Conventions** : EF Core déduit beaucoup de choses des noms. Une propriété
  `Id` devient la clé primaire ; un `int` comme clé est généré par la base
  (colonne `IDENTITY`). La table s'appelle `Todos`, comme le `DbSet`.
- `TodoDbContext(DbContextOptions<TodoDbContext> options) : DbContext(options)`
  utilise un **constructeur primaire** : les paramètres sont déclarés après le
  nom de la classe et transmis au constructeur de la classe parente. Les
  `options` (provider, chaîne de connexion) sont fournies par la DI.
- `public DbSet<TodoItem> Todos => Set<TodoItem>();` est une propriété en
  lecture seule écrite avec `=>` (*expression-bodied member*).
- `OnModelCreating` complète les conventions avec l'**API Fluent** :
  `todo => todo.Title` est une lambda qui désigne la propriété à configurer.
  Ici, la colonne `Title` devient `nvarchar(100) NOT NULL`.

Le schéma SQL obtenu ressemble à :

```sql
CREATE TABLE [Todos] (
    [Id] int NOT NULL IDENTITY,
    [Title] nvarchar(100) NOT NULL,
    [IsCompleted] bit NOT NULL,
    CONSTRAINT [PK_Todos] PRIMARY KEY ([Id])
);
```

### 3.2 Connecter EF Core

Dans l'API, avant `builder.Build()`, ajoutez :

```csharp
builder.Services.AddDbContext<TodoDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("todos")
        ?? throw new InvalidOperationException("Connexion 'todos' absente.")));
```

Ajoutez les imports `MyApp.Persistence` et `Microsoft.EntityFrameworkCore`.
La clé `todos` doit correspondre au nom de la base déclarée dans l'AppHost.
Ne recopiez pas une chaîne de connexion générée dans le code.

`AddDbContext` enregistre `TodoDbContext` dans la DI avec une durée de vie
**scoped** : chaque requête HTTP reçoit son propre contexte, libéré à la fin.
La lambda `options => options.UseSqlServer(...)` choisit le provider.
`GetConnectionString("todos")` lit la clé `ConnectionStrings:todos` décrite
en 1.3. L'opérateur `??` lève une exception explicite si elle est absente : il
vaut mieux échouer clairement au démarrage qu'à la première requête.

Pour ce premier atelier, après `Build` et **avant le démarrage du serveur** :

```csharp
if (app.Environment.IsDevelopment())
{
    await using var scope = app.Services.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<TodoDbContext>();
    await db.Database.EnsureCreatedAsync();
}
```

Il n'y a pas encore de requête HTTP à ce moment-là, donc pas de scope
automatique. `CreateAsyncScope()` en crée un pour pouvoir obtenir le
`DbContext` scoped. `await using` garantit sa libération à la fin du bloc,
même en cas d'exception. `EnsureCreatedAsync` crée la base et ses tables si
elles n'existent pas.

**Limite volontaire :** `EnsureCreatedAsync` initialise une base de TP sans
migrations. Il ne met pas à jour un schéma existant. Ne le mélangez pas avec
`MigrateAsync`. Une évolution du modèle réclamera soit une base de TP neuve
(dont on accepte de perdre les données), soit un passage explicite aux migrations.
En dehors du développement, le schéma doit être provisionné séparément.

Dans le prolongement EF Core, remplacez cette initialisation par des migrations
versionnées et une étape dédiée pour les appliquer. Le démarrage de plusieurs
instances d'API ne doit pas servir de stratégie de migration en production.

## 4. Valider explicitement avec FluentValidation

**Pourquoi une bibliothèque de validation ?** .NET propose nativement les
*Data Annotations* : des attributs comme `[Required]` ou `[MaxLength(100)]`
placés sur les propriétés. Ils conviennent aux règles simples, mais mélangent
règles et modèle, et se prêtent mal aux règles conditionnelles ou dépendant de
plusieurs propriétés.

[FluentValidation](https://docs.fluentvalidation.net/) décrit les règles dans
**une classe dédiée**, avec une syntaxe chaînée lisible. Le validateur est
une classe ordinaire : on peut l'injecter, le tester unitairement et le
partager entre l'API et le front.

### 4.1 Les règles et leur emplacement

Dans `MyApp.Contracts`, ajoutez :

```csharp
using FluentValidation;

namespace MyApp.Contracts;

public sealed class CreateTodoValidator : AbstractValidator<CreateTodoRequest>
{
    public CreateTodoValidator()
    {
        RuleFor(request => request.Title)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("Le titre est obligatoire.")
            .MaximumLength(100).WithMessage("Le titre est limité à 100 caractères.");
    }
}
```

- `AbstractValidator<CreateTodoRequest>` est une classe **générique** : le
  paramètre de type indique le modèle validé. Elle implémente l'interface
  `IValidator<CreateTodoRequest>`.
- Les règles sont déclarées dans le constructeur. `RuleFor(request =>
  request.Title)` sélectionne la propriété ; FluentValidation utilise son nom
  (`Title`) pour associer les erreurs au bon champ.
- Chaque règle peut avoir son message avec `WithMessage`.

`NotEmpty` refuse notamment une chaîne vide, `null` ou composée uniquement
d'espaces. `MaximumLength` porte ici sur la saisie brute ; le titre valide sera
ensuite nettoyé avec `Trim` avant stockage. `CascadeMode.Stop` évite de continuer
cette chaîne de règles après un premier échec.

Exécuter le validateur produit un `ValidationResult` : `IsValid` indique si
toutes les règles passent, `Errors` liste les échecs avec `PropertyName` et
`ErrorMessage`.

Dans l'API, ajoutez l'import `FluentValidation`, l'import `MyApp.Contracts`,
puis cet enregistrement avant `Build` :

```csharp
builder.Services.AddScoped<IValidator<CreateTodoRequest>, CreateTodoValidator>();
```

L'enregistrement DI **n'exécute pas la validation**. Nous l'appelons nous-mêmes,
ce qui fonctionne pour les Minimal APIs et permet des règles asynchrones.
N'ajoutez pas l'ancienne intégration automatique MVC de FluentValidation : elle
ne constitue pas une validation automatique des Minimal APIs.

### 4.2 Les endpoints complets

Remplacez la route de démonstration par les trois routes suivantes :

```csharp
app.MapGet("/api/todos", async (TodoDbContext db, CancellationToken ct) =>
    await db.Todos.AsNoTracking()
        .OrderBy(todo => todo.Id)
        .Select(todo => new TodoResponse(todo.Id, todo.Title, todo.IsCompleted))
        .ToListAsync(ct));

app.MapGet("/api/todos/{id:int}", async (int id, TodoDbContext db, CancellationToken ct) =>
{
    var todo = await db.Todos.AsNoTracking()
        .Where(todo => todo.Id == id)
        .Select(todo => new TodoResponse(todo.Id, todo.Title, todo.IsCompleted))
        .SingleOrDefaultAsync(ct);

    return todo is null ? Results.NotFound() : Results.Ok(todo);
});

app.MapPost("/api/todos", async (
    CreateTodoRequest request,
    IValidator<CreateTodoRequest> validator,
    TodoDbContext db,
    CancellationToken ct) =>
{
    var validation = await validator.ValidateAsync(request, ct);
    if (!validation.IsValid)
        return Results.ValidationProblem(validation.ToDictionary());

    var todo = new TodoItem { Title = request.Title.Trim() };
    db.Todos.Add(todo);
    await db.SaveChangesAsync(ct);

    return Results.Created($"/api/todos/{todo.Id}",
        new TodoResponse(todo.Id, todo.Title, todo.IsCompleted));
});
```

**Comment EF Core exécute la première route.** `db.Todos.AsNoTracking()
.OrderBy(...).Select(...)` ne fait **aucun accès à la base** : ces méthodes
construisent un `IQueryable`, c'est-à-dire une description de la requête.
C'est `ToListAsync` qui la traduit en SQL, l'exécute et matérialise le résultat
(voir l'exécution différée en 3.1). Si vous avez activé les logs des commandes
SQL, retrouvez cette requête dans les logs de l'API :

```sql
SELECT [t].[Id], [t].[Title], [t].[IsCompleted]
FROM [Todos] AS [t]
ORDER BY [t].[Id]
```

Les lambdas passées à `Where` ou `Select` ne sont donc pas exécutées en C# :
EF Core les analyse comme des **arbres d'expression** pour générer le SQL. Une
méthode C# qu'il ne sait pas traduire provoque une exception à l'exécution.
Les méthodes d'exécution courantes sont `ToListAsync`, `SingleOrDefaultAsync`,
`FirstOrDefaultAsync`, `CountAsync` et `AnyAsync`.

**Comment se déroule la création.** `db.Todos.Add(todo)` ne fait que marquer
l'entité comme « à insérer » dans le change tracker. `SaveChangesAsync` envoie
l'`INSERT` dans une transaction, récupère l'`Id` généré par SQL Server et le
renseigne dans `todo.Id`. C'est pour cela que l'URL de `Results.Created` peut
utiliser l'identifiant juste après la sauvegarde.

`SingleOrDefaultAsync` renvoie `null` si aucune ligne ne correspond, et lève une
exception s'il y en a plusieurs. L'opérateur conditionnel `?:` choisit ensuite
entre `404` et `200`.

Points à expliquer :

- Les opérations EF sont asynchrones et reçoivent l'annulation de la requête.
- La projection sélectionne le contrat de réponse ; `AsNoTracking` convient à
  la lecture, sans intention de modifier les entités chargées.
- `201 Created` fournit un corps et un header `Location` pointant vers une
  route qui existe réellement.
- La validation est exécutée **avant** l'ajout et la sauvegarde.
- Une panne SQL n'est pas une faute de saisie : ne la transformez pas en `400`
  ni en liste vide. Le gestionnaire d'exception et les logs servent au diagnostic.

### 4.3 Le contrat d'erreur

Pour un titre invalide, `Results.ValidationProblem` retourne un statut `400`
et un document `application/problem+json`. Ce format **Problem Details** est
standardisé (RFC 9457) : tout client HTTP peut l'interpréter, quel que soit son
langage. `validation.ToDictionary()` regroupe les erreurs par nom de propriété.
La partie utile au formulaire est :

```json
{
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "Title": ["Le titre est obligatoire."]
  }
}
```

D'autres propriétés, telles que `type` ou `traceId`, peuvent être présentes.
Le client ne doit pas dépendre du texte exact de `title`.

| Situation | Résultat attendu |
|---|---|
| Liste initialement vide | `200`, tableau JSON vide |
| Tâche existante | `200`, DTO |
| Identifiant inexistant | `404` |
| Création valide | `201`, DTO et `Location` |
| Titre vide ou blanc | `400`, `errors.Title`, aucune insertion |
| Titre de 100 caractères | `201` |
| Titre de 101 caractères | `400`, aucune insertion |
| JSON malformé | `400` au binding, avant le validateur |
| SQL indisponible | Erreur serveur, jamais un succès vide |

Les erreurs de binding n'ont pas nécessairement la même forme que les erreurs
FluentValidation : nous traitons explicitement ce cas dans le client.

### 4.4 Exercice : règles de saisie et règles métier

1. Avec Bruno, créez une tâche valide, puis soumettez les valeurs de la table.
2. Vérifiez le contenu de la liste après un rejet et après redémarrage.
3. Écrivez des tests du validateur : `null`, `""`, `"   "`, 100 et 101 caractères.
   Utilisez `FluentValidation.TestHelper` (fourni par FluentValidation), ou
   vérifiez directement `IsValid` et `Errors`.
4. Expliquez pourquoi une règle « titre unique » ne serait pas garantie par
   une simple requête asynchrone dans le validateur : deux requêtes peuvent
   passer en même temps. Une unicité exige aussi une contrainte en base et une
   gestion explicite du conflit, par exemple `409`.

Ne développez pas cette règle d'unicité dans le parcours principal.

## 5. Comprendre le rendu Blazor

**Blazor** est le framework d'interface web de .NET. Il permet d'écrire les
pages en **C# et HTML** plutôt qu'en JavaScript, et fait partie d'ASP.NET Core :
un projet Blazor est une application ASP.NET Core qui utilise le même
`Program.cs`, la même DI, la même configuration et les mêmes logs que l'API.

Il n'y a pas de cours magistral dédié à Blazor : **cette section est votre
introduction**. Elle présente les notions de base, avec pour chacune un lien
vers la documentation officielle. Pour votre projet, vous partirez de ces
notions et compléterez avec la documentation (voir
[Explorer la documentation Blazor](#explorer-la-documentation-blazor)).

> Documentation de référence :
> [vue d'ensemble de Blazor](https://learn.microsoft.com/aspnet/core/blazor/) ·
> [notions fondamentales](https://learn.microsoft.com/aspnet/core/blazor/fundamentals/) ·
> [tutoriel : créer une application Blazor](https://learn.microsoft.com/aspnet/core/blazor/tutorials/build-a-blazor-app).

### 5.1 Les concepts de base de Blazor

#### 1. Le composant, brique de base

Dans Blazor, **tout est composant** : une page, un menu, un bouton, une ligne de
tableau. Un composant est un fichier `.razor` qui contient :

- du **balisage** HTML, qui décrit ce qui est affiché ;
- du **code C#**, dans un bloc `@code { ... }`, qui contient l'état (champs,
  propriétés) et le comportement (méthodes) du composant.

```razor
@* Greeting.razor : à lire, pas à recopier *@
<p>Bonjour @Name, il est @DateTime.Now.ToShortTimeString().</p>

@code {
    [Parameter]
    public string Name { get; set; } = "";
}
```

Le compilateur transforme chaque fichier `.razor` en une **classe C#** du même
nom (`Greeting`), qui hérite de `ComponentBase`. Le nom de fichier doit donc
commencer par une majuscule. Le namespace de la classe suit les dossiers :
`Components/Pages/Todos.razor` donne `MyApp.Web.Components.Pages.Todos`.

Un composant s'utilise dans un autre **comme une balise HTML**, avec son nom de
classe : `<Greeting Name="Ada" />`. Une balise qui commence par une majuscule
désigne un composant ; une balise en minuscules (`<p>`, `<ul>`) est du HTML.

Documentation : [composants Razor](https://learn.microsoft.com/aspnet/core/blazor/components/).

#### 2. La syntaxe Razor

Dans un fichier `.razor`, le HTML est écrit tel quel et le caractère `@` fait
passer en C# :

| Syntaxe | Rôle |
|---|---|
| `@page "/todos"` | Rend le composant accessible à cette URL : il devient une **page** |
| `@using MyApp.Contracts` | Importe un namespace |
| `@inject TodoClient Client` | Demande un service à la DI et l'expose sous le nom `Client` |
| `@todo.Title` | Affiche une valeur |
| `@(todo.IsCompleted ? "oui" : "non")` | Affiche le résultat d'une expression plus complexe |
| `@if (...) { ... } else { ... }` | Affiche un bloc selon une condition |
| `@foreach (var x in liste) { ... }` | Répète un bloc HTML pour chaque élément |
| `@code { ... }` | Contient les champs, propriétés et méthodes du composant |
| `class="@maClasse"` | Calcule la valeur d'un attribut HTML |
| `@* ... *@` | Commentaire Razor, absent du HTML produit |

Les valeurs affichées avec `@` sont **encodées en HTML** : un titre contenant
`<script>` s'affiche comme du texte et ne s'exécute pas. Cette protection contre
l'injection de script (XSS) est automatique ; ne la contournez pas avec
`MarkupString` pour des données saisies par un utilisateur.

Le fichier `Components/_Imports.razor` contient des `@using` partagés par tous
les composants de son dossier et de ses sous-dossiers : ajoutez-y
`@using MyApp.Contracts` pour ne pas le répéter dans chaque page.

Documentation : [référence de la syntaxe Razor](https://learn.microsoft.com/aspnet/core/mvc/views/razor).

#### 3. Les paramètres : transmettre des données à un composant

Un composant reçoit des données de son parent par des **paramètres** : des
propriétés publiques marquées de l'attribut `[Parameter]`.

```razor
@* Parent *@
<Greeting Name="Ada" />
<Greeting Name="@user.FirstName" />
```

- `[EditorRequired]` en plus de `[Parameter]` fait signaler par l'éditeur un
  paramètre oublié.
- Un paramètre de type **`RenderFragment`** nommé `ChildContent` reçoit le
  contenu placé **entre** les balises du composant :
  `<Card><p>Contenu</p></Card>`. C'est ainsi que l'on écrit des composants
  « conteneurs » (carte, panneau, boîte de dialogue).
- Les données descendent du parent vers l'enfant par les paramètres. Pour
  remonter une information de l'enfant vers le parent (un clic, une sélection),
  on utilise un paramètre de type **`EventCallback`**, ce qui suppose un mode
  interactif (voir plus bas).
- Un composant ne doit pas modifier lui-même ses propres paramètres : c'est le
  parent qui en est propriétaire.

Documentation : [paramètres de composant](https://learn.microsoft.com/aspnet/core/blazor/components/#component-parameters) ·
[composants « templates »](https://learn.microsoft.com/aspnet/core/blazor/components/templated-components) ·
[valeurs et paramètres en cascade](https://learn.microsoft.com/aspnet/core/blazor/components/cascading-values-and-parameters).

#### 4. Le routage : associer une URL à une page

Une **page** est simplement un composant qui possède une directive `@page`.
Le composant `Routes.razor` contient le **routeur**, qui examine l'URL demandée
et choisit la page correspondante.

- **Paramètre de route** : `@page "/todos/{Id:int}"` capture la partie variable
  de l'URL dans une propriété `[Parameter] public int Id { get; set; }`. La
  **contrainte** `:int` fait que `/todos/abc` ne correspond pas à cette page.
  C'est la même syntaxe de route que pour les endpoints de l'API (section 2).
- **Liens** : un `<a href="/todos">` classique suffit. Le composant `<NavLink>`
  produit aussi un lien, mais ajoute la classe CSS `active` quand l'URL
  courante correspond : il sert aux menus.
- **Navigation depuis le code** : le service `NavigationManager`, injecté avec
  `@inject`, fournit `NavigateTo("/todos")` et l'URL courante (`Uri`).
- **Page introuvable** : en SSR statique, si aucune page ne correspond à
  l'URL, la requête n'atteint même pas Blazor et le serveur renvoie une
  réponse `404` vide. Pour afficher une vraie page d'erreur, on crée une page
  `NotFound.razor` et on la déclare au routeur (`<Router ... NotFoundPage="typeof(Pages.NotFound)">`),
  avec `app.UseStatusCodePagesWithReExecute("/not-found")` côté serveur.

Documentation : [routage](https://learn.microsoft.com/aspnet/core/blazor/fundamentals/routing) ·
[navigation](https://learn.microsoft.com/aspnet/core/blazor/fundamentals/navigation).

#### 5. Les layouts : le gabarit commun

Un **layout** est un composant qui entoure les pages : en-tête, menu latéral,
pied de page. Il hérite de `LayoutComponentBase` et place le contenu de la page
à l'endroit de `@Body`.

```razor
@* MainLayout.razor, simplifié *@
@inherits LayoutComponentBase

<div class="sidebar"><NavMenu /></div>
<main>@Body</main>
```

`Routes.razor` désigne le layout par défaut (`DefaultLayout`) ; une page peut en
choisir un autre avec `@layout`.

Documentation : [layouts](https://learn.microsoft.com/aspnet/core/blazor/components/layouts).

#### 6. La structure du projet web

| Élément | Rôle |
|---|---|
| `Program.cs` | Démarrage : services Blazor, DI, pipeline HTTP (comme l'API) |
| `Components/App.razor` | Document HTML racine (`<html>`, `<head>`, script `blazor.web.js`) |
| `Components/Routes.razor` | Routeur : choisit la page selon l'URL, applique le layout par défaut |
| `Components/_Imports.razor` | `@using` partagés par les composants du dossier |
| `Components/Layout/` | `MainLayout.razor` (gabarit) et `NavMenu.razor` (menu) |
| `Components/Pages/` | Les pages (composants avec `@page`) |
| `wwwroot/` | Fichiers statiques servis tels quels : CSS, images, bibliothèques |

Ouvrez chacun de ces fichiers dans le projet généré et repérez-y les notions
de cette section.

Documentation : [structure d'un projet Blazor](https://learn.microsoft.com/aspnet/core/blazor/project-structure).

#### 7. Le cycle de vie d'un composant

Blazor crée les composants et appelle des méthodes que vous pouvez redéfinir
avec `override` :

```text
création ─► SetParametersAsync ─► OnInitialized(Async) ─► OnParametersSet(Async) ─► rendu
                                     (une seule fois)        (à chaque changement
                                                               de paramètres)
```

| Méthode | Quand | Usage typique |
|---|---|---|
| `OnInitialized` / `OnInitializedAsync` | Une fois, à la création | Charger les données initiales |
| `OnParametersSet` / `OnParametersSetAsync` | Après chaque réception de paramètres | Recharger quand un paramètre change (ex. `Id` de la route) |
| `OnAfterRender` / `OnAfterRenderAsync` | Après chaque rendu, **en mode interactif uniquement** | Appeler du JavaScript |

Utilisez la version `Async` dès que vous appelez une méthode asynchrone (appel
HTTP, base de données) : Blazor attend la fin de la `Task` avant de produire le
rendu final. Ne faites pas d'appel réseau dans le constructeur du composant.

Documentation : [cycle de vie des composants](https://learn.microsoft.com/aspnet/core/blazor/components/lifecycle).

#### 8. Les modes de rendu

Un même composant peut être exécuté de plusieurs manières : c'est le **mode de
rendu**. C'est la notion la plus importante à comprendre avant de lire la
documentation Blazor, car beaucoup de fonctionnalités dépendent du mode choisi.

| Mode | Où s'exécute le composant ? | Interaction après l'affichage | Activation |
|---|---|---|---|
| **SSR statique** (retenu dans ce TP) | Serveur, le temps d'une requête HTTP | Liens et formulaires (POST) | Par défaut, sans `@rendermode` |
| **Interactive Server** | Serveur, dans un **circuit** maintenu ouvert | Événements transmis via une connexion SignalR (WebSocket) | `@rendermode InteractiveServer` |
| **Interactive WebAssembly** | Navigateur, grâce à un runtime .NET téléchargé | Événements traités localement, appels HTTP à l'API | `@rendermode InteractiveWebAssembly` |
| **Interactive Auto** | Serveur à la première visite, puis navigateur | Contraintes des deux modes précédents | `@rendermode InteractiveAuto` |

Les modes interactifs demandent d'enregistrer des services supplémentaires
dans `Program.cs` (par exemple `AddInteractiveServerComponents()` et
`AddInteractiveServerRenderMode()` pour Interactive Server). Le mode peut être
défini pour toute l'application, dans `App.razor`, ou page par page.

Lorsque vous lisez un exemple de la documentation, **vérifiez toujours le mode
de rendu qu'il suppose**.

Documentation : [modes de rendu](https://learn.microsoft.com/aspnet/core/blazor/components/render-modes).

#### 9. Événements et liaison de données (modes interactifs)

En mode interactif, un composant réagit aux actions de l'utilisateur **sans
recharger la page** :

```razor
@* Counter.razor : à lire, ne fonctionne qu'en mode interactif *@
@rendermode InteractiveServer

<p>Compteur : @count</p>
<button @onclick="Increment">+1</button>

<input @bind="name" @bind:event="oninput" />
<p>Bonjour @name</p>

@code {
    private int count;
    private string name = "";

    private void Increment() => count++;
}
```

- `@onclick="Increment"` associe une méthode C# à un événement DOM
  (`@onchange`, `@onsubmit`, `@onkeydown`, etc. existent aussi).
- `@bind="name"` relie un champ de saisie à une variable **dans les deux sens** ;
  `@bind:event="oninput"` met à jour la variable à chaque frappe plutôt qu'à la
  sortie du champ.
- Après un événement, Blazor **recalcule le rendu** et n'envoie au navigateur
  que les différences. On appelle `StateHasChanged()` seulement lorsque l'état
  change en dehors d'un événement Blazor (minuterie, notification externe).

**En SSR statique, ce code s'affiche mais le bouton ne fait rien** : aucun code
C# ne tourne dans le navigateur et aucune connexion ne le relie au serveur
après l'envoi du HTML. Les interactions passent alors par des liens et des
formulaires, comme dans ce TP.

Documentation : [gestion des événements](https://learn.microsoft.com/aspnet/core/blazor/components/event-handling) ·
[liaison de données](https://learn.microsoft.com/aspnet/core/blazor/components/data-binding) ·
[rendu des composants](https://learn.microsoft.com/aspnet/core/blazor/components/rendering).

#### 10. Styles : l'isolation CSS

Un fichier `TodoRow.razor.css` placé à côté de `TodoRow.razor` contient des
styles qui **ne s'appliquent qu'à ce composant**. Blazor ajoute un attribut
unique aux éléments du composant et réécrit les sélecteurs CSS en conséquence :
une classe `.done` définie pour un composant n'affecte pas les autres.
Les styles globaux restent dans `wwwroot/app.css`.

Documentation : [isolation CSS](https://learn.microsoft.com/aspnet/core/blazor/components/css-isolation).

### 5.2 Le choix SSR statique

Ce TP utilise le mode **SSR statique**, le plus proche du fonctionnement
classique du web et le plus simple à raisonner : chaque page est une réponse
HTTP, comme celles de votre API.

En **SSR statique** :

1. Le navigateur demande une page.
2. ASP.NET Core crée les composants, charge les données et génère du HTML.
3. Le navigateur reçoit ce HTML ; il n'exécute pas le C# des composants.
4. Un formulaire provoque une nouvelle requête POST et de nouvelles instances
   de composants. Leur état ne constitue pas une session durable.

La **navigation améliorée** (*enhanced navigation*), activée par le script
`blazor.web.js`, intercepte les clics sur les liens et les envois de formulaires :
elle récupère la nouvelle page par `fetch` et ne remplace que les parties du
document qui ont changé, sans rechargement complet. C'est plus fluide, mais cela
ne transforme pas les composants en composants interactifs : un `@onclick` ou un
`EventCallback` n'ajoute pas d'interaction serveur persistante à une page
statique.

```text
Navigateur                                Serveur MyApp.Web
    │  GET /todos                              │
    │ ───────────────────────────────────────► │ crée Todos, appelle OnInitializedAsync,
    │                                          │ appelle l'API, produit le HTML
    │ ◄─────────────────────────────────────── │ puis détruit le composant
    │  HTML complet                            │
```

Pourquoi ce choix pour démarrer ?

- **Moins de notions simultanées** : pas de circuit SignalR, pas de runtime
  WebAssembly, pas d'état conservé entre deux requêtes.
- **Le même raisonnement que pour l'API** : une requête, une réponse, des statuts
  HTTP, des logs et des traces visibles dans le dashboard.
- **Une sécurité plus simple en partie 2** : l'authentification repose sur des
  cookies et sur la requête HTTP courante.

Pour votre projet, vous pourrez ajouter de l'interactivité aux pages qui en ont
réellement besoin (voir les [prolongements](#prolongements)).

### 5.3 Configurer le front

Remplacez le point d'entrée de `MyApp.Web` par :

```csharp
using FluentValidation;
using MyApp.Contracts;
using MyApp.Web;
using MyApp.Web.Components;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
builder.Services.AddProblemDetails();
builder.Services.AddRazorComponents();
builder.Services.AddScoped<IValidator<CreateTodoRequest>, CreateTodoValidator>();
builder.Services.AddHttpClient<TodoClient>(client =>
    client.BaseAddress = new Uri("https+http://apiservice"));

var app = builder.Build();
app.UseExceptionHandler();
app.UseHttpsRedirection();
app.UseAntiforgery();
app.MapStaticAssets();
app.MapRazorComponents<App>();
app.MapDefaultEndpoints();
app.Run();
```

Dans `App.razor`, utilisez `<HeadOutlet />` et `<Routes />` **sans**
`@rendermode`. Retirez les directives `@rendermode` des pages conservées.
Ne gardez ni `AddInteractiveServerComponents` ni `AddInteractiveServerRenderMode`
pour ce parcours. Conservez le script Blazor du template.

Dans ce `Program.cs`, retrouvez les deux phases vues en 2.1 :

- `AddRazorComponents()` enregistre les services de Blazor ;
  `MapRazorComponents<App>()` crée les endpoints correspondant aux pages, à partir
  du composant racine `App` ;
- `UseAntiforgery()` active la protection **antiforgery** (anti-CSRF). Un
  formulaire Blazor inclut un jeton caché, vérifié à chaque POST : un site
  malveillant ne peut donc pas faire soumettre un formulaire à votre insu ;
- `MapStaticAssets()` sert les fichiers statiques de `wwwroot` (CSS, images) ;
- `AddHttpClient<TodoClient>` enregistre un **client HTTP typé** (voir 5.4).

L'adresse `https+http://apiservice` est résolue par la découverte configurée dans
ServiceDefaults : `apiservice` est le nom de la ressource déclarée dans l'AppHost,
et `https+http` signifie « HTTPS de préférence, sinon HTTP ». Ce n'est pas une
URL à ouvrir dans le navigateur.
L'appel part du serveur Blazor vers l'API : **CORS n'est pas nécessaire ici**.
CORS est une règle appliquée **par le navigateur** aux requêtes JavaScript vers
une autre origine ; ici, le navigateur ne parle qu'au serveur Blazor.

### 5.4 Un client HTTP qui ne masque pas les erreurs

En .NET, on n'écrit pas `new HttpClient()` à chaque appel : créer et détruire
des clients à répétition peut épuiser les connexions réseau. On passe par
**`IHttpClientFactory`**, qui gère la réutilisation des connexions.

Un **client typé** est une classe ordinaire qui reçoit un `HttpClient` déjà
configuré dans son constructeur. `AddHttpClient<TodoClient>(...)` l'enregistre
dans la DI avec son adresse de base ; les pages Blazor l'injectent ensuite avec
`@inject TodoClient Client`. Toute la connaissance des URL de l'API est ainsi
regroupée dans une seule classe.

Créez `TodoClient.cs` dans le projet web :

```csharp
using System.Net;
using System.Net.Http.Json;
using MyApp.Contracts;

namespace MyApp.Web;

public sealed record CreateTodoResult(
    TodoResponse? Todo,
    Dictionary<string, string[]>? Errors);

public sealed class TodoClient(HttpClient http)
{
    public async Task<List<TodoResponse>> GetTodosAsync(CancellationToken ct)
    {
        using var response = await http.GetAsync("/api/todos", ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<List<TodoResponse>>(ct)
            ?? throw new InvalidOperationException("Réponse de liste vide.");
    }

    public async Task<CreateTodoResult> CreateAsync(
        CreateTodoRequest model, CancellationToken ct)
    {
        using var response = await http.PostAsJsonAsync("/api/todos", model, ct);
        if (response.StatusCode == HttpStatusCode.BadRequest)
        {
            var problem = await response.Content.ReadFromJsonAsync<ValidationError>(ct);
            if (problem?.Errors is not { Count: > 0 } errors)
                throw new HttpRequestException("Erreur 400 sans erreurs de validation.");

            return new CreateTodoResult(null, errors);
        }

        response.EnsureSuccessStatusCode();
        var todo = await response.Content.ReadFromJsonAsync<TodoResponse>(ct)
            ?? throw new InvalidOperationException("Réponse de création vide.");
        return new CreateTodoResult(todo, null);
    }

    private sealed class ValidationError
    {
        public Dictionary<string, string[]>? Errors { get; set; }
    }
}
```

Lecture du code :

- `using var response = ...` libère la réponse HTTP (et sa connexion) à la fin
  de la méthode : `HttpResponseMessage` implémente `IDisposable`.
- `GetAsync`, `PostAsJsonAsync` et `ReadFromJsonAsync<T>` viennent de
  `System.Net.Http.Json` : ils sérialisent et désérialisent le JSON avec
  `System.Text.Json`. La correspondance des noms est insensible à la casse :
  `title` en JSON remplit `Title` en C#.
- `EnsureSuccessStatusCode()` lève une `HttpRequestException` si le statut
  n'est pas un succès (2xx). On traite `400` **avant** de l'appeler, parce
  que ce cas est attendu et porteur d'informations pour l'utilisateur.
- `problem?.Errors is not { Count: > 0 } errors` combine l'opérateur `?.`
  (accès si non `null`) et un **property pattern** : la condition est vraie si
  le dictionnaire est absent ou vide ; sinon, il est placé dans la variable
  `errors`.
- `CreateTodoResult` est un record qui contient soit la tâche créée, soit les
  erreurs de validation. La page sait ainsi lequel des deux cas traiter.

Le cas `400` attendu devient un résultat de validation. Les autres erreurs
restent des erreurs : la page doit les présenter et le serveur les journaliser.
Une liste vide valide (`[]`) est différente d'une absence de réponse ou d'une
panne réseau.

### 5.5 Afficher les tâches

Créez `Components/Pages/Todos.razor` :

```razor
@page "/todos"
@using MyApp.Contracts
@using MyApp.Web
@using Polly
@inject TodoClient Client
@inject ILogger<Todos> Logger

<PageTitle>Tâches</PageTitle>
<h1>Tâches</h1>
<a href="/todos/create">Nouvelle tâche</a>

@if (error is not null)
{
    <p role="alert">@error</p>
}
else if (todos is null)
{
    <p>Chargement…</p>
}
else if (todos.Count == 0)
{
    <p>Aucune tâche.</p>
}
else
{
    <ul>
        @foreach (var todo in todos)
        {
            <li @key="todo.Id">@todo.Title</li>
        }
    </ul>
}

@code {
    private List<TodoResponse>? todos;
    private string? error;

    protected override async Task OnInitializedAsync()
    {
        try
        {
            todos = await Client.GetTodosAsync(CancellationToken.None);
        }
        catch (Exception exception)
            when (exception is HttpRequestException or ExecutionRejectedException)
        {
            Logger.LogError(exception, "Lecture des tâches impossible.");
            error = "Le service des tâches est indisponible. Réessayez plus tard.";
        }
    }
}
```

Le `catch` est ciblé, journalise l'échec et le distingue d'une liste vide.
Il intercepte deux familles d'exceptions :

- `HttpRequestException` : l'appel HTTP a échoué (connexion refusée, ou
  statut d'erreur transformé en exception par `EnsureSuccessStatusCode()`).
- `ExecutionRejectedException` (bibliothèque **Polly**) : `AddServiceDefaults()`
  ajoute à chaque `HttpClient` un *standard resilience handler* qui réessaie
  les appels en échec, coupe ceux qui durent trop longtemps (timeout) et
  arrête temporairement d'appeler un service en panne (*circuit breaker*).
  Quand il abandonne, il lève une `TimeoutRejectedException` ou une
  `BrokenCircuitException`, qui héritent toutes deux de
  `ExecutionRejectedException` et **pas** de `HttpRequestException`.

Le filtre `when (...)` n'entre dans le `catch` que si la condition est vraie :
les autres exceptions (un bug dans notre code, par exemple) continuent de
remonter. Pour l'observer, arrêtez la ressource `apiservice` depuis le
dashboard puis rechargez `/todos` : la page affiche le message après une
trentaine de secondes (le délai total du resilience handler), et le dashboard
montre les tentatives successives dans la trace.

En SSR sans streaming, le navigateur peut recevoir directement le rendu final
après le chargement : la branche « Chargement » n'est pas une garantie d'affichage.

Autres éléments de cette page :

- `ILogger<Todos>` est le logger de .NET, injecté comme n'importe quel service.
  Le type `Todos` sert de **catégorie** : les logs de cette page sont regroupés
  sous ce nom dans le dashboard.
- `List<TodoResponse>? todos` vaut `null` tant que les données ne sont pas
  chargées : on distingue ainsi « pas encore chargé » de « liste vide ».
- `<PageTitle>` définit le titre de l'onglet du navigateur.
- `@key` aide Blazor à identifier chaque élément d'une liste lors des mises à
  jour du rendu.

Ajoutez un lien vers `/todos` dans le menu. Depuis le dashboard, ouvrez une trace
et distinguez la requête navigateur → web de l'appel web → API.
Le menu se trouve dans `Components/Layout/NavMenu.razor` ; inspirez-vous des
liens existants.

### 5.6 Exercice : composant réutilisable et paramètre de route

Cet exercice met en pratique les paramètres, le routage, le cycle de vie et
l'isolation CSS présentés en 5.1.

**1. Un composant enfant avec des paramètres.** Créez
`Components/TodoRow.razor` (hors du dossier `Pages`, car ce n'est pas une
page) :

```razor
@using MyApp.Contracts

<li class="@(Todo.IsCompleted ? "done" : null)">
    @Todo.Title
    @if (Todo.IsCompleted)
    {
        <span>(terminée)</span>
    }
    <span class="actions">@ChildContent</span>
</li>

@code {
    [Parameter, EditorRequired]
    public TodoResponse Todo { get; set; } = default!;

    [Parameter]
    public RenderFragment? ChildContent { get; set; }
}
```

Puis `Components/TodoRow.razor.css`, à côté du composant :

```css
.done {
    color: gray;
    text-decoration: line-through;
}

.actions,
.done span {
    margin-left: 0.5rem;
}
```

> Razor supprime les espaces en début et fin de ligne : sans ces marges, le
> titre, la mention « (terminée) » et le lien seraient collés
> (« Acheter du painDétail »). La règle cible le `<span class="actions">` et
> non le `<a>` : le lien est écrit dans `Todos.razor`, il ne reçoit donc pas
> l'attribut d'isolation de `TodoRow`.

Dans `Todos.razor`, remplacez la ligne `<li @key="todo.Id">@todo.Title</li>`
par :

```razor
<TodoRow @key="todo.Id" Todo="todo">
    <a href="@($"/todos/{todo.Id}")">Détail</a>
</TodoRow>
```

- `Todo="todo"` transmet l'objet au paramètre `Todo` du composant enfant.
- Le lien placé entre les balises est reçu dans `ChildContent` et affiché à
  l'endroit de `@ChildContent`.
- Le composant est dans le namespace `MyApp.Web.Components`, déjà importé par
  `_Imports.razor` dans le template ; sinon, ajoutez le `@using` correspondant.

**2. Une page avec un paramètre de route.** Ajoutez cette méthode à
`TodoClient` :

```csharp
public async Task<TodoResponse?> GetTodoAsync(int id, CancellationToken ct)
{
    using var response = await http.GetAsync($"/api/todos/{id}", ct);
    if (response.StatusCode == HttpStatusCode.NotFound)
        return null;

    response.EnsureSuccessStatusCode();
    return await response.Content.ReadFromJsonAsync<TodoResponse>(ct);
}
```

Puis créez `Components/Pages/TodoDetails.razor` :

```razor
@page "/todos/{Id:int}"
@using MyApp.Contracts
@using MyApp.Web
@inject TodoClient Client

<PageTitle>Détail de la tâche</PageTitle>

@if (notFound)
{
    <p>Cette tâche n'existe pas.</p>
}
else if (todo is not null)
{
    <h1>@todo.Title</h1>
    <p>Statut : @(todo.IsCompleted ? "terminée" : "à faire")</p>
}
<a href="/todos">Retour à la liste</a>

@code {
    [Parameter]
    public int Id { get; set; }

    private TodoResponse? todo;
    private bool notFound;

    protected override async Task OnParametersSetAsync()
    {
        todo = await Client.GetTodoAsync(Id, CancellationToken.None);
        notFound = todo is null;
    }
}
```

- Le segment `{Id:int}` de l'URL remplit la propriété `Id`, marquée
  `[Parameter]` : pour une page, les paramètres viennent de la route.
- Le chargement est fait dans `OnParametersSetAsync` et non dans
  `OnInitializedAsync` : si la page était réutilisée pour un autre `Id`, les
  données seraient rechargées.
- Une tâche inexistante (`404` de l'API) devient un cas prévu, distinct d'une
  panne.

**À vérifier et à compléter :**

1. Ouvrez `/todos/1`, `/todos/999` et `/todos/abc`. Expliquez la différence entre
   les deux derniers cas : qui répond, et pourquoi ?
2. Inspectez le HTML reçu (outils de développement du navigateur) : retrouvez
   l'attribut ajouté par l'isolation CSS sur les `<li>`.
3. La page de détail ne gère pas encore une panne de l'API : appliquez le même
   traitement que dans `Todos.razor` (`try`/`catch`, log, message).
4. Remplacez le lien du menu vers `/todos` par un `<NavLink>` si ce n'est pas
   déjà le cas, et observez la classe `active`.

## 6. Formulaire SSR et validation Blazor

### 6.1 Les objets du formulaire

En SSR statique, un formulaire suit le fonctionnement HTTP classique :

```text
1. GET  /todos/create  → le serveur rend un <form> HTML vide
2. L'utilisateur saisit puis clique sur « Créer »
3. POST /todos/create  → le navigateur envoie les champs (Title=..., jeton antiforgery)
4. Le serveur recrée le composant, remplit Model avec les champs reçus,
   puis appelle le gestionnaire de soumission
5a. Erreurs : le serveur rend à nouveau le formulaire, avec les messages
5b. Succès  : le serveur redirige vers GET /todos
```

Blazor fournit des composants pour écrire ce formulaire :

- `EditForm` gère un formulaire Blazor et inclut le jeton antiforgery.
- `FormName` identifie le formulaire lors du POST.
- `[SupplyParameterFromForm]` récupère les valeurs envoyées par le navigateur.
- `EditContext` suit le modèle, les champs et leur état de validation.
- `ValidationMessageStore` associe des messages à ces champs.
- `ValidationMessage` affiche les erreurs d'un champ ; `ValidationSummary`
  récapitule aussi les erreurs globales.
- `InputText` produit un `<input>` lié à une propriété du modèle avec
  `@bind-Value="Model!.Title"` : sa valeur est affichée dans le champ, et la
  saisie postée est replacée dans la propriété.

FluentValidation ne fournit pas de composant Blazor officiel intégré.
Nous faisons le pont explicitement, sans ajouter une bibliothèque tierce.
`DataAnnotationsValidator` ne lance pas un validateur FluentValidation.

Blazor fournit un composant de saisie par type de donnée, à utiliser dans un
`EditForm` avec `@bind-Value` :

| Composant | HTML produit | Type de la propriété liée |
|---|---|---|
| `InputText` | `<input type="text">` | `string` |
| `InputTextArea` | `<textarea>` | `string` |
| `InputNumber<T>` | `<input type="number">` | `int`, `decimal`, `double`… |
| `InputCheckbox` | `<input type="checkbox">` | `bool` |
| `InputDate<T>` | `<input type="date">` | `DateTime`, `DateOnly`… |
| `InputSelect<T>` | `<select>` | `string`, `enum`… |
| `InputRadioGroup<T>` | groupe de `<input type="radio">` | `string`, `enum`… |

Ces composants convertissent la valeur postée vers le type C# et signalent une
saisie impossible à convertir (par exemple du texte dans un `InputNumber`).

Documentation : [vue d'ensemble des formulaires](https://learn.microsoft.com/aspnet/core/blazor/forms/) ·
[validation des formulaires](https://learn.microsoft.com/aspnet/core/blazor/forms/validation).

### 6.2 Implémentation

Créez `Components/Pages/CreateTodo.razor` :

```razor
@page "/todos/create"
@using FluentValidation
@using Microsoft.AspNetCore.Components.Forms
@using MyApp.Contracts
@using MyApp.Web
@using Polly
@inject TodoClient Client
@inject IValidator<CreateTodoRequest> Validator
@inject NavigationManager Navigation
@inject ILogger<CreateTodo> Logger

<PageTitle>Nouvelle tâche</PageTitle>
<h1>Nouvelle tâche</h1>

<EditForm EditContext="editContext" OnSubmit="SubmitAsync" FormName="create-todo">
    <ValidationSummary />
    <label for="title">Titre</label>
    <InputText id="title" @bind-Value="Model!.Title" />
    <ValidationMessage For="() => Model!.Title" />
    <button type="submit">Créer</button>
</EditForm>
<a href="/todos">Retour à la liste</a>

@code {
    [SupplyParameterFromForm(FormName = "create-todo")]
    private CreateTodoRequest? Model { get; set; }

    private EditContext editContext = default!;
    private ValidationMessageStore messages = default!;

    protected override void OnInitialized()
    {
        Model ??= new CreateTodoRequest();
        editContext = new EditContext(Model);
        messages = new ValidationMessageStore(editContext);
    }

    private async Task SubmitAsync()
    {
        var model = Model
            ?? throw new InvalidOperationException("Modèle de formulaire absent.");
        messages.Clear();
        var validation = await Validator.ValidateAsync(model);
        if (!validation.IsValid)
        {
            foreach (var failure in validation.Errors)
                messages.Add(editContext.Field(failure.PropertyName), failure.ErrorMessage);

            editContext.NotifyValidationStateChanged();
            return;
        }

        CreateTodoResult result;
        try
        {
            result = await Client.CreateAsync(model, CancellationToken.None);
        }
        catch (Exception exception)
            when (exception is HttpRequestException or ExecutionRejectedException)
        {
            Logger.LogError(exception, "Création de tâche impossible.");
            messages.Add(new FieldIdentifier(model, ""),
                "La création a échoué. Vérifiez la disponibilité du service.");
            editContext.NotifyValidationStateChanged();
            return;
        }

        if (result.Errors is not null)
        {
            foreach (var (field, errors) in result.Errors)
            {
                var target = field == nameof(CreateTodoRequest.Title) ? field : "";
                messages.Add(editContext.Field(target), errors);
            }

            editContext.NotifyValidationStateChanged();
            return;
        }

        Navigation.NavigateTo("/todos", forceLoad: true);
    }
}
```

Au GET, aucune donnée de formulaire n'est fournie : l'initialisation crée alors
un modèle vide. Au POST, le modèle est récupéré avant l'initialisation du composant ; l'`EditContext`
est construit pour **cette instance** du modèle. Ne remplacez pas ensuite le
modèle sans reconstruire son contexte.

Points de syntaxe :

- `Model ??= new CreateTodoRequest();` affecte un nouvel objet seulement si
  `Model` vaut `null`.
- `Model!` (opérateur *null-forgiving*) indique au compilateur que la valeur
  ne sera pas `null` à cet endroit ; il ne fait aucune vérification à l'exécution.
- `default!` initialise un champ qui sera réellement renseigné dans
  `OnInitialized`, sans avertissement de nullabilité.
- `For="() => Model!.Title"` passe une lambda dont Blazor extrait le **nom** du
  champ concerné, pour afficher les messages qui lui sont associés.
- `foreach (var (field, errors) in result.Errors)` **déconstruit** chaque paire
  clé/valeur du dictionnaire en deux variables.
- `NotifyValidationStateChanged()` indique aux composants de validation qu'ils
  doivent se mettre à jour avec les nouveaux messages.

Nous utilisons `OnSubmit` et appelons `ValidateAsync` nous-mêmes. Avec
`OnValidSubmit`, il faudrait d'abord brancher un mécanisme de validation au
contexte : enregistrer le validateur dans la DI ne suffit toujours pas.
Évitez un gestionnaire `async void` sur `OnValidationRequested`.

En SSR statique, cette validation s'exécute **sur le serveur au POST**, pas à
chaque frappe dans le navigateur. Les attributs HTML `required`/`maxlength`
peuvent améliorer l'ergonomie, mais ne protègent pas l'API.

Après succès, la navigation lance un GET de la liste : c'est le principe
**Post/Redirect/Get**, qui évite de rejouer le POST avec un rafraîchissement.
On ne tente pas de notifier un ancien composant parent par `EventCallback`.

### 6.3 Pourquoi valider deux fois ?

Le front valide pour fournir un retour rapide et compréhensible. L'API valide
parce qu'elle peut être appelée par un autre client, ou sans aucune interface.
Le partage du validateur évite de dupliquer les règles de saisie, mais ne permet
pas de supprimer la validation dans l'API.

La correspondance `errors.Title` → champ `Title` est un contrat. Une erreur
globale ou portant sur un champ inconnu doit rester visible dans le résumé,
pas disparaître.

**À faire :**

1. Soumettre un titre blanc et un titre trop long depuis le formulaire.
2. Vérifier que la saisie est conservée et qu'aucune tâche n'est créée.
3. Soumettre les mêmes valeurs directement à l'API.
4. Pour vérifier le chemin des erreurs API, désactiver temporairement **uniquement**
   la validation du front, puis restaurer ce contrôle.
5. Créer une tâche valide : elle doit apparaître dans la liste sans rejouer le POST.
6. Vérifier qu'un POST sans jeton antiforgery vers le formulaire est refusé.
   L'API JSON est un autre endpoint : elle ne reçoit pas le formulaire Blazor.

### Explorer la documentation Blazor

Ce TP couvre les bases. Pour votre projet, vous aurez besoin d'autres
fonctionnalités : la documentation officielle est votre référence principale.
Voici où chercher selon votre besoin :

| Besoin dans votre projet | Page de documentation |
|---|---|
| Comprendre une notion de composant (paramètres, `ChildContent`, `@key`…) | [Composants Razor](https://learn.microsoft.com/aspnet/core/blazor/components/) |
| Ajouter de l'interactivité à une page (boutons, saisie en direct) | [Modes de rendu](https://learn.microsoft.com/aspnet/core/blazor/components/render-modes), [gestion des événements](https://learn.microsoft.com/aspnet/core/blazor/components/event-handling), [liaison de données](https://learn.microsoft.com/aspnet/core/blazor/components/data-binding) |
| Formulaires plus riches (listes déroulantes, dates, plusieurs formulaires) | [Formulaires](https://learn.microsoft.com/aspnet/core/blazor/forms/) |
| Afficher un tableau triable et paginé | [QuickGrid](https://learn.microsoft.com/aspnet/core/blazor/components/quickgrid) |
| Partager une donnée entre composants (utilisateur courant, thème) | [Valeurs en cascade](https://learn.microsoft.com/aspnet/core/blazor/components/cascading-values-and-parameters), [gestion de l'état](https://learn.microsoft.com/aspnet/core/blazor/state-management) |
| Appeler l'API depuis un composant | [Appeler une API web](https://learn.microsoft.com/aspnet/core/blazor/call-web-api) |
| Gérer et afficher les erreurs | [Gestion des erreurs](https://learn.microsoft.com/aspnet/core/blazor/fundamentals/handle-errors) |
| Utiliser une bibliothèque JavaScript | [Interopérabilité JavaScript](https://learn.microsoft.com/aspnet/core/blazor/javascript-interoperability/) |
| Sécuriser des pages (partie 2) | [Sécurité Blazor](https://learn.microsoft.com/aspnet/core/blazor/security/) |

Conseils de lecture :

- La documentation existe en anglais et en français ; la version anglaise est
  souvent plus à jour. Vérifiez que le sélecteur de version, en haut de la page,
  correspond à votre version de .NET.
- Repérez le **mode de rendu** supposé par chaque exemple : un exemple écrit
  pour Interactive Server peut ne pas fonctionner en SSR statique.
- Avant de chercher une bibliothèque tierce de composants, vérifiez si Blazor
  fournit déjà ce dont vous avez besoin.

## 7. Critères de réussite et tests

Avant de poursuivre :

- [ ] L'AppHost démarre SQL Server, l'API et le web sans serveur d'identité.
- [ ] Je sais distinguer middleware, handler, binding, DI et sérialisation.
- [ ] Les trois routes respectent le contrat HTTP annoncé.
- [ ] Les bornes 100/101 caractères sont testées, pas seulement une saisie vide.
- [ ] Un rejet n'insère rien en base ; une création survit à un redémarrage.
- [ ] Le front n'accède à la base que par l'API.
- [ ] Je sais expliquer ce que sont un composant, un paramètre, une page et un layout.
- [ ] Je sais dans quel ordre s'exécutent `OnInitializedAsync` et `OnParametersSetAsync`.
- [ ] Je peux expliquer pourquoi un `@onclick` ne fait rien en SSR statique.
- [ ] Le formulaire affiche les erreurs par champ et les erreurs globales.
- [ ] Une panne de l'API n'est pas affichée comme une liste vide ou un succès.
- [ ] Je peux expliquer pourquoi ce front n'a pas besoin de CORS.

Complétez les tests unitaires du validateur par des tests d'intégration API
avec `WebApplicationFactory` et une base SQL Server de test isolée : `400` sans
insertion, `201` avec `Location` consultable, puis `404`. Rendez le point d'entrée
accessible au projet de tests avec `public partial class Program { }` si nécessaire.
Ne partagez pas la base de développement entre tests et ne remplacez pas SQL Server
par EF InMemory pour prétendre vérifier les contraintes relationnelles.

Pour le front, vérifiez au minimum le parcours GET formulaire → POST invalide →
erreurs → POST valide → GET liste, manuellement ou avec Playwright.

### Prolongements

- Ajouter la modification et la suppression, avec leurs statuts et tests.
- Passer de `EnsureCreatedAsync` à des migrations.
- Comparer les Minimal APIs avec une action de controller équivalente.
- Après la partie 2, réaliser une variante Interactive Server : observer
  `@onclick`, `EventCallback`, le cycle de vie et le circuit. **Ne pas réutiliser
  sans adaptation le transfert de jeton fondé sur la requête HTTP du SSR.**

## Références

- [Minimal APIs](https://learn.microsoft.com/aspnet/core/fundamentals/minimal-apis)
- [Gestion des erreurs API](https://learn.microsoft.com/aspnet/core/fundamentals/error-handling-api)
- [Validation manuelle FluentValidation](https://docs.fluentvalidation.net/en/latest/aspnet.html)
- [Validation des formulaires Blazor](https://learn.microsoft.com/aspnet/core/blazor/forms/validation)
- [Tests d'intégration ASP.NET Core](https://learn.microsoft.com/aspnet/core/test/integration-tests)
- [Injection de dépendances dans ASP.NET Core](https://learn.microsoft.com/aspnet/core/fundamentals/dependency-injection)
- [Middlewares ASP.NET Core](https://learn.microsoft.com/aspnet/core/fundamentals/middleware/)
- [Configuration dans ASP.NET Core](https://learn.microsoft.com/aspnet/core/fundamentals/configuration/)
- [Introduction à EF Core](https://learn.microsoft.com/ef/core/)
- [EF Core : interroger des données](https://learn.microsoft.com/ef/core/querying/)
- [EF Core : enregistrer des données](https://learn.microsoft.com/ef/core/saving/)
- [EF Core : relations entre entités](https://learn.microsoft.com/ef/core/modeling/relationships)
- [EF Core : migrations](https://learn.microsoft.com/ef/core/managing-schemas/migrations/)
- [Syntaxe Razor](https://learn.microsoft.com/aspnet/core/mvc/views/razor)
- [Blazor : vue d'ensemble](https://learn.microsoft.com/aspnet/core/blazor/)
- [Blazor : composants](https://learn.microsoft.com/aspnet/core/blazor/components/)
- [Blazor : modes de rendu](https://learn.microsoft.com/aspnet/core/blazor/components/render-modes)
- [Blazor : cycle de vie](https://learn.microsoft.com/aspnet/core/blazor/components/lifecycle)
- [Blazor : routage](https://learn.microsoft.com/aspnet/core/blazor/fundamentals/routing)
- [Blazor : formulaires](https://learn.microsoft.com/aspnet/core/blazor/forms/)
- [Clients HTTP typés](https://learn.microsoft.com/aspnet/core/fundamentals/http-requests)

## Glossaire

| Terme | Définition |
|---|---|
| **AppHost** | Projet Aspire qui décrit et lance les ressources de l'application |
| **Assembly** | Résultat de la compilation d'un projet (`.dll`) |
| **Binding** | Remplissage automatique des paramètres d'un handler depuis la requête |
| **Change tracking** | Suivi par EF Core des entités chargées ou ajoutées, en vue de `SaveChangesAsync` |
| **Circuit** | Connexion maintenue entre navigateur et serveur en mode Interactive Server |
| **Composant** | Élément d'interface Blazor défini dans un fichier `.razor`, compilé en classe C# |
| **Conteneur DI** | Objet qui construit et fournit les services enregistrés |
| **DbContext** | Session de travail EF Core avec la base de données |
| **DTO** | Objet décrivant les données échangées par l'API |
| **Endpoint** | Association d'une méthode HTTP et d'une route à un handler |
| **Entité** | Classe dont les instances sont stockées en base par EF Core |
| **Handler** | Code exécuté pour répondre à une requête sur un endpoint |
| **IQueryable** | Requête LINQ décrite mais pas encore exécutée, traduisible en SQL |
| **Layout** | Composant gabarit qui entoure les pages (menu, en-tête) et affiche `@Body` |
| **Middleware** | Composant du pipeline qui traite la requête avant et après l'endpoint |
| **Migration** | Fichier versionné décrivant une évolution du schéma de la base, généré par EF Core |
| **Mode de rendu** | Manière d'exécuter un composant : SSR statique, Interactive Server, WebAssembly ou Auto |
| **NuGet** | Gestionnaire et dépôt de packages .NET |
| **ORM** | *Object-Relational Mapper* : outil qui fait correspondre objets et tables (EF Core) |
| **Page (Blazor)** | Composant possédant une directive `@page`, accessible par une URL |
| **Paramètre de composant** | Propriété `[Parameter]` qu'un parent (ou la route) renseigne |
| **Problem Details** | Format JSON standard des erreurs HTTP (RFC 9457) |
| **Provider EF Core** | Bibliothèque qui adapte EF Core à un moteur de base précis |
| **Ressource Aspire** | Élément orchestré par l'AppHost : projet, conteneur, base |
| **Scope** | Période de vie des services scoped, généralement une requête HTTP |
| **SSR** | *Server-Side Rendering* : HTML produit par le serveur à chaque requête |
| **Top-level statements** | Code de `Program.cs` écrit sans classe ni `Main` explicites |
