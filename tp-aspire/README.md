# TP — Une application web .NET, puis son authentification

Dans ce TP, vous allez construire une application de gestion de tâches
**Todo** : une API ASP.NET Core, un front Blazor, SQL Server et une orchestration
locale Aspire. Vous progresserez en deux parties :

1. [Construire et comprendre l'application](./partie-1-api-blazor.md) :
   HTTP, pipeline ASP.NET Core, injection de dépendances, EF Core, rendu Blazor,
   formulaires et validation avec FluentValidation.
2. [Ajouter l'authentification et les autorisations](./partie-2-keycloak.md) :
   Keycloak préconfiguré, OpenID Connect, cookies, jetons et rôles.

**La partie 1 fonctionne entièrement sans Keycloak.** Ne commencez la partie 2
qu'une fois ses critères de réussite vérifiés.

## Le socle de votre projet de fin de trimestre

**Ce TP sert de base au projet à rendre en fin de trimestre.** Il ne s'agit pas
d'une application de démonstration à abandonner après l'atelier : vous pouvez
reprendre cette solution, conserver son infrastructure et adapter son domaine
au sujet de votre projet.

La première partie fournit le socle API, interface, persistance et validation ;
la seconde apporte l'authentification et les autorisations. Réutilisez aussi la
démarche : définir un contrat HTTP, vérifier les erreurs et tester les accès.

**Terminer le TP ne suffit pas à terminer le projet.** Le fil rouge Todo reste
volontairement petit. Votre application devra répondre à un besoin propre et
être enrichie pour satisfaire les [consignes du projet](../consignes-projet.md),
notamment les pages, les tables liées, les rôles et l'intégration continue.
Ces consignes font référence pour le périmètre et les modalités de remise.

Ce support est un énoncé guidé, avec des exemples à intégrer et des exercices.
Le dossier [`demo`](./demo/README.md) contient une solution complète de la
partie 1 : réalisez d'abord le TP vous-même, puis servez-vous-en pour comparer
ou vous débloquer.

## Architecture

```text
Partie 1
Navigateur -- HTTP/HTML --> Blazor SSR -- HTTP/JSON --> API -- EF Core --> SQL Server

Partie 2
Navigateur <-- redirections OIDC --> Keycloak
Navigateur -- cookie --> Blazor SSR -- access token --> API --> SQL Server
```

Aspire démarre les processus et les conteneurs, transmet leur configuration et
facilite l'observation des échanges. Ce n'est ni un framework HTTP remplaçant
ASP.NET Core, ni un serveur d'authentification, ni une solution complète
d'exploitation en production.

## Les technologies que vous allez utiliser

- **Minimal APIs** pour rendre visibles le binding, la DI et les réponses HTTP.
  Les controllers sont une autre façon d'exposer une API ASP.NET Core.
- **Blazor Web App en SSR statique** : le serveur produit du HTML à chaque
  requête. Pas de WebAssembly, de circuit SignalR ou de mode Interactive Auto
  dans le parcours principal.
- **FluentValidation appelé explicitement** dans l'API et dans le formulaire :
  vous verrez quand et pourquoi la validation est exécutée.
- **Contrats séparés des entités EF Core** : le front ne référence pas la
  persistance et le client ne choisit pas l'identifiant d'une nouvelle tâche.
- **Realm Keycloak importable** : vous disposerez d'une
  [configuration de départ](./keycloak/todo-course-realm.json) pour vous concentrer
  sur l'intégration de l'authentification et la vérification des autorisations.

Vous commencerez par le SSR statique pour comprendre les échanges HTTP et le
traitement des formulaires. Une extension Interactive Server vous permettra
ensuite de comparer ce fonctionnement avec celui des composants interactifs.

## Prérequis

- Savoir utiliser la CLI .NET, les projets et références, `async`/`await`,
  l'injection de dépendances et les bases de LINQ.
- Un SDK **.NET 10** et un éditeur au choix. Les commandes ciblent `net10.0`.
- La [CLI Aspire](https://aspire.dev/get-started/install-cli/).
- Un moteur de conteneurs compatible avec Aspire et l'image SQL Server.
  Vérifiez notamment la compatibilité des machines ARM avant la séance ;
  si l'image ne fonctionne pas sur votre machine, signalez-le à l'enseignant
  pour utiliser une instance SQL Server accessible.
- Un client HTTP : Bruno, `curl` ou celui de votre IDE.
- Un certificat HTTPS de développement approuvé :

  ```powershell
  dotnet dev-certs https --trust
  ```

Les commandes sont données pour PowerShell, depuis le dossier de la solution
créée pendant le TP, sauf indication contraire. Dans un autre shell, adaptez les
séparateurs de chemins.

Selon la version des templates Aspire, certains noms de fichiers peuvent varier
(`AppHost.cs` ou `Program.cs`). Repérez le rôle du fichier indiqué et adaptez son
nom si nécessaire, sans changer les responsabilités des projets.

## Progression et travail attendu

| Étape | Production observable |
|---|---|
| 1A — HTTP et ASP.NET Core | Expliquer puis appeler une route ; identifier binding, DI et pipeline |
| 1B — Persistance | Créer et retrouver une tâche dans SQL Server |
| 1C — Validation API | Obtenir un `400` structuré sans écriture en base |
| 1D — Blazor SSR | Afficher les tâches, soumettre un formulaire et afficher les erreurs |
| 2A — Identité | Expliquer les échanges OIDC avec un realm déjà importé |
| 2B — Protection | Distinguer une session web et un appel API authentifié |
| 2C — Autorisations | Vérifier les accès public, utilisateur et administrateur |

Avancez étape par étape et vérifiez les critères de réussite à la fin de chaque
partie. Pour chaque fonctionnalité, assurez-vous de pouvoir expliquer son
fonctionnement et vérifier ses erreurs, pas seulement reproduire les exemples.

## Références

- [Fondamentaux ASP.NET Core](https://learn.microsoft.com/aspnet/core/fundamentals/)
- [Modes de rendu Blazor](https://learn.microsoft.com/aspnet/core/blazor/components/render-modes)
- [Formulaires Blazor](https://learn.microsoft.com/aspnet/core/blazor/forms/)
- [FluentValidation et ASP.NET Core](https://docs.fluentvalidation.net/en/latest/aspnet.html)
- [Première application Aspire](https://aspire.dev/get-started/first-app/)
