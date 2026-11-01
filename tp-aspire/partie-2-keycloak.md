# Partie 2 — Ajouter Keycloak, l'identité et les autorisations

[Présentation](./README.md) · [Partie 1](./partie-1-api-blazor.md)

Cette partie prolonge l'application fonctionnelle de la partie 1. Elle fournit
le socle d'authentification et d'autorisation à adapter à votre
[projet de fin de trimestre](../consignes-projet.md). La simple présence d'un
bouton de connexion n'est pas une protection de l'API.

## 1. Comprendre les échanges avant de les configurer

### 1.1 Trois questions différentes

- **Authentification** : qui est l'utilisateur ?
- **Autorisation** : a-t-il le droit de réaliser cette opération ?
- **Validation** : les données envoyées sont-elles acceptables ?

FluentValidation ne remplace ni l'authentification ni l'autorisation.

OAuth 2.0 permet de déléguer des accès ; OpenID Connect ajoute une couche
d'identité. Keycloak est ici le fournisseur d'identité et serveur d'autorisation.
Un **realm** isole une configuration, des utilisateurs et des clients.

| Élément | Rôle dans le TP |
|---|---|
| Client OIDC `todo-web` | Application serveur Blazor, confidentielle |
| Authorization Code + PKCE | Parcours de connexion via le navigateur |
| ID token | Identité vérifiée par le client web |
| Access token | Droit d'appeler l'API ; transmis en Bearer |
| Cookie applicatif | Session entre navigateur et serveur Blazor |
| Audience `todo-api` | API à laquelle le jeton d'accès est destiné |
| Rôles `user` et `admin` | Autorisations applicatives |

Un ID token n'est pas un jeton d'accès à envoyer à l'API. Un cookie du site
Blazor n'authentifie pas automatiquement une requête vers l'API.

### 1.2 Le parcours

```text
1. Navigateur -> Blazor : ouvrir une page protégée
2. Blazor -> navigateur -> Keycloak : redirection de connexion + PKCE
3. Keycloak -> navigateur -> Blazor : code d'autorisation
4. Blazor -> Keycloak : échange du code, côté serveur
5. Blazor -> navigateur : cookie applicatif protégé
6. Navigateur -> Blazor : nouvelle requête avec le cookie
7. Blazor -> API : Authorization: Bearer <access_token>
8. API : vérifier signature, issuer, audience, expiration, puis autorisation
```

Le secret du client reste côté serveur. PKCE ne transforme pas ce client
confidentiel en client public et ne dispense pas de protéger ce secret.
Les jetons ne seront pas stockés dans `localStorage` ni passés dans des URLs.

## 2. Importer une configuration Keycloak préparée

### 2.1 Ce qui est fourni

Le [realm importable](./keycloak/todo-course-realm.json) contient :

- le realm `todo-course` ;
- le client confidentiel `todo-web`, avec Authorization Code et PKCE S256 ;
- des URI de retour locales précises, sans wildcard ;
- un scope `todo-api` ajoutant l'audience et un claim plat `role` ;
- deux rôles de realm, `user` et `admin` ;
- `alice` (`user`) et `bob` (`user` et `admin`), **sans mot de passe fourni**.

Le mapper de rôles les expose dans l'access token et l'ID token, sous forme de
tableau `role`. L'API et le front utiliseront donc `RoleClaimType = "role"`.
Le mapper d'audience ajoute `todo-api` à l'access token, pas à l'ID token.

Le scope est un ensemble de données et de permissions demandées, l'audience
désigne le destinataire du jeton, et le rôle caractérise ici l'utilisateur :
ces notions ne sont pas interchangeables. L'audience seule ne prouve pas qu'un
utilisateur est administrateur.

### 2.2 Préparer les adresses locales

Pour l'import fourni, les adresses de référence sont :

| Service | Adresse |
|---|---|
| Front Blazor | `https://localhost:7240` |
| Keycloak | `http://localhost:8090` |
| Authority | `http://localhost:8090/realms/todo-course` |
| Callback OIDC | `https://localhost:7240/signin-oidc` |
| Callback de déconnexion | `https://localhost:7240/signout-callback-oidc` |

Dans le profil `https` des paramètres de lancement du projet web, fixez
`applicationUrl` à `https://localhost:7240`. Dans l'AppHost, utilisez ce profil
pour `webfrontend` en ajoutant `launchProfileName: "https"` à son `AddProject`.
Vérifiez que l'URL externe affichée par Aspire est bien celle-ci.

Si ce port est occupé, changez **ensemble** l'URL du front et les URI du client
Keycloak, puis vérifiez les URLs externes dans le dashboard.
Une adresse de découverte interne n'est pas une URI de retour du navigateur.
L'API et le front tournent ici comme processus sur l'hôte ; dans des conteneurs,
`localhost` ne désignerait plus le même service.

### 2.3 Déclarer Keycloak dans l'AppHost

```powershell
dotnet add MyApp.AppHost package Aspire.Hosting.Keycloak --prerelease
```

L'intégration Keycloak peut être en préversion selon la version Aspire retenue.
L'enseignant fixe sa version avant l'atelier ; ne mélangez pas des générations
incompatibles d'intégrations Aspire.

Copiez le JSON fourni dans `MyApp.AppHost\Keycloak\todo-course-realm.json`.
Dans l'AppHost, avant les projets consommateurs :

```csharp
var keycloak = builder.AddKeycloak("keycloak", 8090)
    .WithDataVolume()
    .WithRealmImport(Path.Combine(builder.AppHostDirectory, "Keycloak"));
```

Ajoutez `.WaitFor(keycloak)` aux ressources API et web existantes, en conservant
leurs références et attentes de la partie 1. Nous configurerons explicitement
l'authority publique : une simple référence à Keycloak ne suffit pas à configurer
les schémas JWT/OIDC ci-dessous.

Au premier démarrage :

1. Ouvrez la console d'administration avec les identifiants locaux de la
   ressource Keycloak affichés par Aspire.
2. Vérifiez le realm, le client, les mappers et les rôles.
3. Définissez un mot de passe local pour `alice` et `bob`, dans leurs credentials.
   Désactivez le caractère temporaire et retirez l'action requise
   `UPDATE_PASSWORD` après cette préparation.
4. Dans les credentials de `todo-web`, relevez ou régénérez le secret du client.
   Ne le copiez pas dans un fichier versionné.
5. Ouvrez le document de découverte :
   `http://localhost:8090/realms/todo-course/.well-known/openid-configuration`.
   Comparez son `issuer` à l'authority choisie.

**Attention au volume :** l'import au démarrage ne remplace pas un realm déjà
présent. Modifier le JSON ne met donc pas à jour la configuration existante.
Pour ce TP, modifiez explicitement le realm dans la console, ou réimportez-le
dans une instance de développement neuve. Ne supprimez pas un volume partagé
ou contenant des données à conserver.

Le realm est une configuration **locale de cours**, pas une configuration de
production : `sslRequired: "none"` autorise le HTTP de développement de Keycloak.
En production, imposez HTTPS au serveur et au realm. Ne publiez ni export
contenant des credentials, ni jetons, ni
captures d'écran avec des secrets.

## 3. Protéger l'API avec JWT Bearer

Installez un package `10.x`, cohérent avec le framework ciblé :

```powershell
dotnet add MyApp.ApiService package Microsoft.AspNetCore.Authentication.JwtBearer
```

Dans la configuration de développement de l'API :

```json
{
  "Authentication": {
    "Authority": "http://localhost:8090/realms/todo-course",
    "Audience": "todo-api"
  }
}
```

Dans son point d'entrée, ajoutez les imports :

```csharp
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
```

Avant `Build` :

```csharp
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.Authority = builder.Configuration["Authentication:Authority"]
            ?? throw new InvalidOperationException("Authority absente.");
        options.Audience = builder.Configuration["Authentication:Audience"]
            ?? throw new InvalidOperationException("Audience absente.");
        options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            NameClaimType = "preferred_username",
            RoleClaimType = "role"
        };
    });

builder.Services.AddAuthorizationBuilder()
    .AddPolicy("TodoUser", policy => policy.RequireAuthenticatedUser().RequireRole("user"))
    .AddPolicy("TodoAdmin", policy => policy.RequireAuthenticatedUser().RequireRole("admin"));
```

Après le gestionnaire d'exception et avant l'exécution des endpoints :

```csharp
app.UseAuthentication();
app.UseAuthorization();
```

Conservez GET liste et GET par identifiant publics dans ce TP. Ajoutez
`.RequireAuthorization("TodoUser")` à la déclaration du POST existant.
Pour travailler l'autorisation administrateur, ajoutez :

```csharp
app.MapDelete("/api/todos/{id:int}", async (
    int id, TodoDbContext db, CancellationToken ct) =>
{
    var todo = await db.Todos.FindAsync([id], ct);
    if (todo is null)
        return Results.NotFound();

    db.Todos.Remove(todo);
    await db.SaveChangesAsync(ct);
    return Results.NoContent();
}).RequireAuthorization("TodoAdmin");
```

L'API valide la signature à partir des clés publiées par Keycloak, l'émetteur,
l'audience et la durée de validité. Ne désactivez pas ces contrôles pour faire
disparaître un `401`. Le HTTP de Keycloak et `RequireHttpsMetadata = false`
sont une concession **au développement local uniquement** ; un déploiement
réel doit utiliser HTTPS.

- Sans jeton valide : `401 Unauthorized`, pas une redirection HTML vers Keycloak.
- Avec jeton valide mais rôle insuffisant : `403 Forbidden`.
- Avec les droits requis mais une saisie invalide : le `400` de la partie 1.

## 4. Authentifier le front Blazor

### 4.1 Configuration et secret

```powershell
dotnet add MyApp.Web package Microsoft.AspNetCore.Authentication.OpenIdConnect
dotnet user-secrets init --project MyApp.Web
dotnet user-secrets set "Authentication:ClientSecret" "REMPLACER_PAR_LE_SECRET_LOCAL" --project MyApp.Web
```

Utilisez un package OIDC `10.x`. Remplacez la valeur du secret localement ;
ne partagez pas cette commande avec un vrai secret dans un compte rendu.
Les user-secrets sont destinés au développement et ne sont pas un coffre-fort
de production.

Dans la configuration de développement du web :

```json
{
  "Authentication": {
    "Authority": "http://localhost:8090/realms/todo-course",
    "ClientId": "todo-web"
  }
}
```

Dans son point d'entrée, ajoutez :

```csharp
using System.Globalization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.IdentityModel.Tokens;
```

Puis, avant `Build` :

```csharp
builder.Services.AddHttpContextAccessor();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddAuthorizationBuilder()
    .AddPolicy("TodoUser", policy => policy.RequireAuthenticatedUser().RequireRole("user"))
    .AddPolicy("TodoAdmin", policy => policy.RequireAuthenticatedUser().RequireRole("admin"));

builder.Services.AddAuthentication(options =>
{
    options.DefaultScheme = CookieAuthenticationDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = "oidc";
})
.AddCookie(options =>
{
    options.SlidingExpiration = false;
    options.AccessDeniedPath = "/access-denied";
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
})
.AddOpenIdConnect("oidc", options =>
{
    options.Authority = builder.Configuration["Authentication:Authority"]
        ?? throw new InvalidOperationException("Authority absente.");
    options.ClientId = builder.Configuration["Authentication:ClientId"]
        ?? throw new InvalidOperationException("ClientId absent.");
    options.ClientSecret = builder.Configuration["Authentication:ClientSecret"]
        ?? throw new InvalidOperationException("ClientSecret absent.");
    options.RequireHttpsMetadata = !builder.Environment.IsDevelopment();
    options.ResponseType = "code";
    options.UsePkce = true;
    options.SaveTokens = true;
    options.MapInboundClaims = false;
    options.CallbackPath = "/signin-oidc";
    options.SignedOutCallbackPath = "/signout-callback-oidc";
    options.Scope.Clear();
    options.Scope.Add("openid");
    options.Scope.Add("todo-api");
    options.TokenValidationParameters = new TokenValidationParameters
    {
        NameClaimType = "preferred_username",
        RoleClaimType = "role"
    };
    options.Events.OnTicketReceived = context =>
    {
        var properties = context.Properties
            ?? throw new InvalidOperationException("Ticket d'authentification absent.");
        var expiration = properties.GetTokenValue("expires_at");
        if (!DateTimeOffset.TryParse(expiration, CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind, out var expiresAt))
            throw new InvalidOperationException("Expiration du jeton absente ou invalide.");

        properties.ExpiresUtc = expiresAt;
        properties.AllowRefresh = false;
        return Task.CompletedTask;
    };
});
```

Dans le pipeline web, respectez cet ordre :

```csharp
app.UseExceptionHandler();
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();
app.MapStaticAssets();
app.MapRazorComponents<App>();
app.MapDefaultEndpoints();
```

**Limite explicite de l'atelier :** nous ne développons pas de renouvellement
automatique. La session applicative expire avec le jeton d'accès (cinq minutes
dans le realm fourni). Une nouvelle connexion peut réutiliser la session SSO
Keycloak sans redemander les credentials. Si le jeton expire pendant une
opération, l'erreur doit rester visible et l'utilisateur doit se reconnecter.
Une application de production nécessite une stratégie de session/renouvellement
adaptée, pas un allongement arbitraire de la durée des jetons.

`SaveTokens` conserve ici les jetons dans le ticket d'authentification protégé.
Pour une application plus importante, étudiez un stockage de ticket côté serveur
afin d'éviter notamment des cookies trop volumineux.

### 4.2 Connexion, pages protégées et déconnexion

Ajoutez un endpoint web de connexion, avec une destination fixe pour éviter
les redirections ouvertes :

```csharp
app.MapGet("/login", () => Results.Challenge(
    new AuthenticationProperties { RedirectUri = "/todos/create" },
    ["oidc"])).AllowAnonymous();
```

Dans `Components/Pages/CreateTodo.razor`, ajoutez :

```razor
@using Microsoft.AspNetCore.Authorization
@attribute [Authorize(Policy = "TodoUser")]
```

Dans `Components/Routes.razor`, remplacez le `RouteView` du template par un
`AuthorizeRouteView` en conservant le routeur et son layout :

```razor
<AuthorizeRouteView RouteData="routeData" DefaultLayout="typeof(Layout.MainLayout)">
    <NotAuthorized>
        <p>Cette page nécessite des droits supplémentaires.</p>
        <a href="/login">Se connecter</a>
    </NotAuthorized>
</AuthorizeRouteView>
```

Ajoutez l'import `Microsoft.AspNetCore.Components.Authorization` aux imports
Razor. En SSR statique, le middleware peut déclencher le challenge avant le
rendu de `NotAuthorized` : ne dépendez pas de ce fragment pour protéger la page.
La protection de la route et celle de l'API restent deux contrôles distincts.

Pour se déconnecter, créez `Components/Pages/Logout.razor` :

```razor
@page "/logout"
@using Microsoft.AspNetCore.Authorization
@using Microsoft.AspNetCore.Authentication
@using Microsoft.AspNetCore.Authentication.Cookies
@attribute [Authorize]

<h1>Déconnexion</h1>
<EditForm Model="form" OnSubmit="LogoutAsync" FormName="logout">
    <button type="submit">Confirmer la déconnexion</button>
</EditForm>

@code {
    [CascadingParameter]
    private HttpContext HttpContext { get; set; } = default!;

    private readonly object form = new();

    private async Task LogoutAsync()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignOutAsync("oidc",
            new AuthenticationProperties { RedirectUri = "/todos" });
    }
}
```

Le formulaire fait un POST protégé par antiforgery. Ne déclenchez pas la
déconnexion par un simple GET. Le cookie local est supprimé et le handler OIDC
demande également la fin de session Keycloak.
Conservez le rendu SSR non-streamé pour ce composant : connexion et déconnexion
modifient les headers de la réponse HTTP.

Ajoutez les liens `/login` et `/logout` dans le menu, en utilisant `AuthorizeView`
pour adapter l'affichage. Masquer un lien n'est pas une autorisation.

Créez aussi `Components/Pages/AccessDenied.razor`, destination du refus de droits :

```razor
@page "/access-denied"
@using Microsoft.AspNetCore.Authorization
@attribute [AllowAnonymous]

<h1>Accès refusé</h1>
<p>Votre compte ne possède pas les droits nécessaires.</p>
<a href="/todos">Retour à la liste</a>

@code {
    [CascadingParameter]
    private HttpContext HttpContext { get; set; } = default!;

    protected override void OnInitialized()
    {
        HttpContext.Response.StatusCode = StatusCodes.Status403Forbidden;
    }
}
```

Cette page SSR doit elle aussi rester non-streamée pour définir le statut avant
l'envoi du corps. Le refus API, lui, reste directement un `403`, sans redirection.

## 5. Transmettre le jeton à l'API

Le client de la partie 1 envoyait des appels anonymes. Le cookie est destiné au
web, pas à l'API : il faut utiliser l'access token de la requête web courante.

Dans `TodoClient.cs`, ajoutez les imports :

```csharp
using System.Net.Http.Headers;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
```

Ajoutez `IHttpContextAccessor contexts` aux paramètres du constructeur primaire
du client. Dans `CreateAsync`, remplacez l'appel `PostAsJsonAsync` par :

```csharp
var context = contexts.HttpContext
    ?? throw new InvalidOperationException("Requête HTTP SSR absente.");
var token = await context.GetTokenAsync(
    CookieAuthenticationDefaults.AuthenticationScheme, "access_token");
if (string.IsNullOrWhiteSpace(token))
    throw new InvalidOperationException("Jeton absent sur une requête protégée.");

using var request = new HttpRequestMessage(HttpMethod.Post, "/api/todos")
{
    Content = JsonContent.Create(model)
};
request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
using var response = await http.SendAsync(request, ct);
```

Conservez le traitement des réponses et erreurs de la partie 1. L'en-tête
appartient à **cette requête** : ne placez pas un jeton utilisateur dans des
headers statiques ou dans un singleton partagé.
Le GET de la liste reste public et n'a pas besoin de jeton.

Cette méthode s'appuie volontairement sur le SSR : un `HttpContext` représente
la requête courante. Elle ne s'applique pas telle quelle à un circuit Interactive
Server ou au code exécuté dans le navigateur.

Complétez le traitement d'erreur du formulaire :

- pour `401`, journaliser l'échec, conserver la saisie et proposer un lien vers
  `/login` avec un message de reconnexion ;
- pour `403`, conserver la saisie et afficher « Droits insuffisants » ;
- pour `400`, conserver les messages de validation par champ ;
- pour une panne, garder le message d'indisponibilité.

`HttpRequestException.StatusCode` permet de distinguer `401` et `403` après
`EnsureSuccessStatusCode`. N'affichez pas les jetons ou les détails internes.

## 6. Exercices d'autorisation

1. Rendez le lien de création visible uniquement pour les utilisateurs
   satisfaisant `TodoUser`, avec `AuthorizeView Policy="TodoUser"`.
2. Ajoutez une page `/admin` réservée à `TodoAdmin`, expliquant que la
   suppression des tâches est une opération d'administration.
3. Ajoutez un formulaire SSR de suppression, un appel DELETE dans le client,
   et transmettez le jeton comme pour POST. Utilisez antiforgery, le traitement
   des erreurs et Post/Redirect/Get. Un lien GET ne doit pas supprimer une tâche.
4. Vérifiez le refus API en appelant directement DELETE avec le jeton d'Alice,
   même si aucun bouton de suppression n'est affiché pour elle.

Les tâches sont communes à tous les utilisateurs dans ce petit exemple.
Si votre projet gère des données personnelles, ajoutez une autorisation sur
la ressource (propriétaire, organisation, etc.) : le rôle `user` ne suffit pas
à empêcher l'accès aux données d'un autre utilisateur.

## 7. Vérifications obligatoires

Pour les appels directs, utilisez Authorization Code + PKCE dans un client HTTP
compatible. Pour Bruno ou un autre outil, créez si nécessaire un **client de test
public distinct**, avec sa seule URI de callback documentée, PKCE S256, le scope
et l'audience `todo-api`. Ne réutilisez pas les redirections du client web et
n'activez pas le password grant pour contourner le parcours utilisateur.

N'envoyez pas vos jetons à un site externe de décodage. Inspectez-les localement,
sans les enregistrer dans des captures ou journaux partagés.

| Requête API | Anonyme | Alice (`user`) | Bob (`user`, `admin`) |
|---|---|---|---|
| GET `/api/todos` | `200` | `200` | `200` |
| GET tâche existante | `200` | `200` | `200` |
| POST valide | `401` | `201` | `201` |
| POST invalide | `401` | `400`, sans insertion | `400`, sans insertion |
| DELETE tâche existante | `401` | `403` | `204` |
| DELETE tâche inexistante | `401` | `403` | `404` |

Recréez une tâche si nécessaire : les tests de suppression doivent être
indépendants. Les colonnes Alice/Bob supposent des **access tokens valides**.

Vérifiez également :

- [ ] Accès anonyme à `/todos`, sans redirection obligatoire.
- [ ] Accès anonyme à `/todos/create` : challenge OIDC.
- [ ] Connexion Alice, création et retour à la liste.
- [ ] Refus de la page `/admin` pour Alice, autorisation pour Bob.
- [ ] Refus d'un jeton expiré, altéré, issu d'un autre realm ou destiné à une
  autre audience : `401`. Pour l'expiration, tenir compte de la tolérance
  d'horloge du validateur.
- [ ] POST de formulaire sans jeton antiforgery : refus, sans mutation.
- [ ] Déconnexion locale et Keycloak, puis accès protégé nécessitant une connexion.
- [ ] Session expirée : message explicite ou nouveau challenge, jamais un succès fictif.
- [ ] Aucun secret ou jeton dans le dépôt, les logs ou les captures.

Pour les tests automatisés d'autorisation, un schéma d'authentification de test
peut vérifier les politiques et les statuts. Cela **ne prouve pas** que Keycloak,
la validation cryptographique ou les redirections fonctionnent : gardez un
parcours réel de vérification avec l'IdP.

## 8. Réinvestir dans le projet

Reprenez les briques du TP, pas seulement ses noms de classes :

- adaptez les contrats, pages, relations et règles de validation à votre besoin ;
- définissez vos rôles et les accès publics, authentifiés et administrateurs ;
- documentez le lancement, l'import du realm et la configuration des secrets ;
- vérifiez les [exigences du projet](../consignes-projet.md) : le Todo à une table
  ne couvre pas à lui seul les fonctionnalités attendues.

## Références

- [Intégration Keycloak Aspire](https://aspire.dev/integrations/security/keycloak/)
- [Administration Keycloak](https://www.keycloak.org/docs/latest/server_admin/)
- [Authentification JWT Bearer](https://learn.microsoft.com/aspnet/core/security/authentication/configure-jwt-bearer-authentication)
- [Blazor et OIDC](https://learn.microsoft.com/aspnet/core/blazor/security/blazor-web-app-with-oidc)
- [Autorisation fondée sur les rôles](https://learn.microsoft.com/aspnet/core/security/authorization/roles)
