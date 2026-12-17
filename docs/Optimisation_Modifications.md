# My Little RPG : étape d'optimisation

Branche remise : `optimisation`

Ce document liste toutes les modifications, fichier par fichier et fonction par fonction. Chaque ligne indique l'enjeu visé : **Refactorisation**, **Performance**, **Robustesse** ou **Sécurité**.

## Résumé

| Enjeu | Principaux changements |
|---|---|
| Sécurité | `PokemonController` supprimé (n'importe qui pouvait créer, modifier ou supprimer des Pokémon sans connexion), limite de tentatives de connexion, jetons qui expirent, CORS restreint, réponses sans données superflues |
| Robustesse | Validation dans les DTO, codes HTTP corrigés (201, 403, 409, 413, 429, 500), conflits entre requêtes simultanées détectés, erreurs toujours en texte lisible |
| Performance | Une seule lecture de tuiles par déplacement, villes gardées en mémoire, tirage des tuiles libres fait par la BD, refus évidents traités sans appel à l'API |
| Refactorisation | 3 fichiers supprimés, fonctions longues découpées, nombres magiques nommés, nomenclature uniformisée |

### Mesures avant / après

Nombre d'instructions SQL exécutées par requête HTTP, mesuré avec les compteurs `Com_*` d'une base MariaDB locale.

| Requête | Avant | Après |
|---|---|---|
| Inscription | 6 | 4 |
| Déplacement sur une tuile libre | 7 | 6 |
| Déplacement avec victoire | 10 | 9 |
| Déplacement avec victoire et repeuplement | 14 | 12 |
| Déplacement avec combat indécis | 5 | 4 |
| Déplacement avec défaite | 5 | 5 |
| Connexion, `moi`, une tuile | 1, 2, 2 | 1, 2, 2 |

La réponse de connexion passe d'environ 422 à 76 octets.

## API : contrôleurs

### `Controllers/PokemonController.cs` (supprimé)

| Fonction | Changement | Enjeu | Justification |
|---|---|---|---|
| `Create`, `Update`, `Delete` | Supprimées | Sécurité | Accessibles sans connexion : un joueur pouvait affaiblir ou effacer les monstres. Le site ne les utilise pas. |
| `Import` | Remplacée par `Monde.ImporterPokemons`, exécutée au démarrage | Sécurité, Robustesse | Aussi accessible sans connexion. L'étape manuelle pouvait être oubliée, et la carte restait alors sans monstre. |
| `GetAll`, `GetById` | Supprimées | Sécurité, Performance | Inutilisées par le site. `GetAll` renvoyait 170 Ko à n'importe qui. |

### `Controllers/AuthController.cs`

| Fonction | Changement | Enjeu | Justification |
|---|---|---|---|
| `Register` | Validation déplacée dans `InscriptionDto` | Refactorisation, Robustesse | Remplace une longue condition au message unique par un message précis pour chaque champ. |
| `Register` | Vérification préalable du courriel remplacée par l'interception de l'erreur d'index unique | Performance, Robustesse | Une requête de moins. Avant, deux inscriptions simultanées pouvaient passer la vérification et la seconde donnait une erreur 500. Elle donne maintenant un 409. |
| `Register` | Point de départ pris dans la liste des villes en mémoire | Performance | Évite de relire toutes les villes à chaque inscription. |
| `Register` | Retourne 201 au lieu de 200 | Robustesse | Code HTTP correct pour une création. |
| `Login` | Ne charge plus le personnage, lecture avec `AsNoTracking` | Performance | Le site demande ensuite `/personnage/moi`. Ces données étaient lues deux fois. |
| `Register`, `Login` | Retournent seulement le jeton | Sécurité | L'identifiant, le courriel et la date d'inscription étaient transmis sans être utilisés. |
| `Register`, `Login` | Limite commune de 10 tentatives par minute et par adresse IP (429) | Sécurité | Ralentit les essais de mots de passe en rafale et la création massive de comptes. |
| `NormaliserEmail` | Ajoutée | Refactorisation | Le même traitement était écrit à deux endroits. |

### `Controllers/PersonnageController.cs`

| Fonction | Changement | Enjeu | Justification |
|---|---|---|---|
| `MonPersonnage` | Déplacée vers `Sessions.Personnage` | Refactorisation | `TuileController` refaisait la même recherche. |
| `Moi` | Lecture avec `AsNoTracking`, `SaveChanges` retiré | Performance | Un GET ne doit rien écrire. La carte existe au complet depuis le démarrage. |
| `Deplacer` | Une seule lecture du 5x5, au lieu d'une pour la destination et une pour les voisines | Performance | Le 5x5 actuel contient déjà la destination et ses huit voisines. On relit seulement après une défaite, car le joueur est téléporté. |
| `Deplacer` | Vérification des limites du monde déplacée dans `DeplacementDto` | Performance, Robustesse | La requête invalide est refusée avant tout accès à la BD. |
| `Deplacer` | Vérification « personnage K.O. » retirée | Refactorisation | Cas impossible : une défaite restaure les PV et une victoire laisse au moins 1 PV. |
| `Deplacer` | Message du 409 généralisé | Robustesse | Le conflit peut maintenant venir d'un autre joueur ou d'un autre onglet du même joueur. |
| `Entrer`, `RetournerAuDomicile` | Ajoutées, extraites de `Deplacer` | Refactorisation | `Deplacer` était trop longue. Chaque issue du combat a maintenant un nom. |

### `Controllers/TuileController.cs`

| Fonction | Changement | Enjeu | Justification |
|---|---|---|---|
| `GetOrGenerate` | Renommée `Explorer`, ne fait plus que lire | Refactorisation, Performance | La génération se fait au démarrage. Le GET n'écrit plus dans la BD. |
| `Explorer` | Coordonnées validées par `[Range]` | Robustesse, Performance | Refus avant tout accès à la BD. |
| `Explorer` | Retourne 403 hors du rayon de vision, au lieu de 400 | Robustesse | La requête est bien formée, mais le joueur n'a pas le droit de voir cette tuile. |
| `Explorer` | Retourne 404 si la tuile n'existe pas | Robustesse | Cas explicite au lieu d'une exception. |
| `Refus` | Supprimée, intégrée à `Explorer` | Refactorisation | Il ne reste qu'un seul appelant. |
| `GetZone` | Supprimée | Sécurité | Endpoint inutilisé par le site. |
| `GetMostPopular` | Supprimée | Sécurité | Inutilisée, et révélait des tuiles et leurs monstres sans connexion. |

## API : services

### `Services/Monde.cs`

| Fonction | Changement | Enjeu | Justification |
|---|---|---|---|
| `DansLeMonde` | Supprimée | Refactorisation | Remplacée par la validation `[Range]`. |
| `TuilesDuMonde` | Ajoutée | Refactorisation | Le filtre 0 à 49 était recopié dans trois fonctions. |
| `Zone` | Retourne une requête et ne génère plus de tuiles | Refactorisation, Performance | Une fonction, un rôle. L'appelant peut ajouter `AsNoTracking` quand il ne fait que lire. |
| `ImporterPokemons` | Ajoutée | Sécurité, Robustesse | Remplace l'endpoint public d'importation. |
| `GenererCarte` | Ajoutée, extraite de `Zone` | Performance | Lit seulement la position et le type, et cherche dans un dictionnaire au lieu de reparcourir la liste pour chaque case (2500 x 2500 comparaisons). |
| `TypeAleatoire` | Ajoutée, remplace `MapGenerator` | Refactorisation | Les probabilités se lisent d'un coup d'œil. |
| `Repeupler` | Tirage des tuiles libres fait par la BD | Performance | L'API recevait toutes les tuiles libres pour n'en garder qu'une dizaine. |
| `Repeupler` | Constante `MonstresVaincusAvantRepeuplement`, variables renommées | Refactorisation | Remplace le nombre magique 10 et les variables nommées `t`. |
| `Villes` | Supprimée, remplacée par une liste en mémoire | Performance | Les villes ne changent plus après le démarrage. |
| `VilleProche`, `PointDeDepart` | N'accèdent plus à la BD | Performance | Utilisent la liste en mémoire. |

### `Services/Sessions.cs`

| Fonction | Changement | Enjeu | Justification |
|---|---|---|---|
| `Creer` | Les jetons expirent après 4 heures | Sécurité | Un jeton volé restait valide jusqu'au redémarrage de l'API. |
| Stockage des jetons | `MemoryCache` au lieu d'un dictionnaire | Performance | Les jetons expirés sont retirés automatiquement. Avant, la mémoire augmentait à chaque connexion. |
| `Personnage` | Ajoutée | Refactorisation, Sécurité | Un seul endroit relie le jeton au personnage. Un jeton invalide est refusé sans accès à la BD. |
| `Jeton`, `UtilisateurId`, `Supprimer` | Variables renommées | Refactorisation | `h`, `j` et `req` remplacés par des noms clairs. |

### `Services/Combat.cs`

| Fonction | Changement | Enjeu | Justification |
|---|---|---|---|
| `FacteurAleatoire` | Constantes `FacteurMin` et `FacteurMax` | Refactorisation | Remplace les nombres magiques 0,8 et 0,45. |

### `Services/MapGenerator.cs` (supprimé)

| Fonction | Changement | Enjeu | Justification |
|---|---|---|---|
| `TuileGenerator` | Remplacée par `Monde.TypeAleatoire` | Refactorisation | Une classe entière pour une seule fonction. |

## API : DTO, modèles et données

| Fichier | Élément | Changement | Enjeu | Justification |
|---|---|---|---|---|
| `Dtos/AuthDtos.cs` | `InscriptionDto` | Règles de validation et messages ajoutés, mot de passe limité à 128 caractères | Robustesse, Sécurité | Les valeurs invalides sont refusées avant le contrôleur. |
| | `SessionDto` | Réduit au jeton, fonction `De` supprimée | Sécurité | Aucune information personnelle superflue. |
| | `UtilisateurDto` | Supprimé | Refactorisation | Plus utilisé. |
| `Dtos/JeuDtos.cs` | `DeplacementDto` | Coordonnées limitées de 0 à 49 | Robustesse | Validation avant tout accès à la BD. |
| | `PersonnageDto` | `PersonnageId` retiré | Sécurité | Identifiant interne inutile au site. |
| `Models/Pokemon.cs` | Les trois constructeurs | Supprimés | Refactorisation | Inutilisés : les statistiques sont déjà calculées dans `pokemons.json`. Corrige aussi trois avertissements du compilateur. |
| `Models/Tuile.cs` | Constructeur vide | Supprimé | Refactorisation | EF utilise maintenant l'autre constructeur, dont les paramètres portent le nom des propriétés. Corrige un avertissement. |
| `Models/Personnage.cs` | `PointsVie`, `PositionX`, `PositionY` | `[ConcurrencyCheck]` ajouté | Robustesse, Sécurité | Deux requêtes simultanées du même joueur pouvaient s'écraser. La seconde reçoit maintenant un 409. |
| `Models/Personnage.cs`, `Models/Utilisateur.cs` | `[JsonIgnore]` | Retirés | Refactorisation | Les modèles ne sont plus jamais envoyés au client, seulement les DTO. |
| `Models/TypeTuile.cs` | Fichier | Format compact | Refactorisation | Même style que les autres fichiers. |
| `Data/ApplicationDbContext.cs` | Constructeur | Constructeur principal, `namespace` sans accolades | Refactorisation | Même style que les autres fichiers. |
| `Migrations/ApplicationDbContextModelSnapshot.cs` | `Personnage` | Jetons de concurrence ajoutés | Robustesse | Suit le modèle. **Aucune migration à appliquer** : les tables ne changent pas. |

## API : configuration

| Fichier | Changement | Enjeu | Justification |
|---|---|---|---|
| `Program.cs` | CORS limité aux sites locaux, aux méthodes GET, POST et PUT et à deux en-têtes | Sécurité | Avant, n'importe quel site pouvait appeler l'API depuis un navigateur. |
| | Limite de tentatives (429) | Sécurité | Voir `AuthController`. |
| | Corps des requêtes limité à 10 Ko (413) | Sécurité | Toutes nos requêtes sont petites. |
| | Gestionnaire d'exceptions global | Robustesse, Sécurité | Le détail de l'erreur reste dans les journaux et n'est jamais envoyé au client. |
| | Erreurs de validation en texte simple | Robustesse | Le site affichait le JSON brut à l'utilisateur. |
| | Champs JSON obligatoires | Robustesse | Un déplacement sans `x` était traité comme `x = 0`. |
| | Message clair si la chaîne de connexion est absente | Robustesse | Explique quoi faire au lieu d'une erreur obscure. |
| | `AddOpenApi`, `MapOpenApi` et `AddEndpointsApiExplorer` retirés | Refactorisation | Faisaient double emploi avec Swagger. |
| `MyLittleRPG.Api.csproj` | Paquet `Microsoft.AspNetCore.OpenApi` retiré | Refactorisation | Plus utilisé. |
| | `MySqlConnector` 2.6.1 ajouté explicitement | Sécurité | La version 2.3.5 apportée par Pomelo a une faille connue (GHSA-473q-m89c-ghf8) qui peut divulguer le mot de passe de la BD. |
| `MyLittleRPG.Api.http` | Supprimé | Refactorisation | Fichier généré, vide de requête utile et pointant vers le mauvais port. |

## Site web

### `Web/script.js`

| Fonction | Changement | Enjeu | Justification |
|---|---|---|---|
| Constantes | `COORDONNEE_MAX`, `FACTEUR_MIN`, `FACTEUR_MAX` | Refactorisation | Remplacent 49, 0.8, 0.45 et 1.25. |
| `api` | Panne de réseau traitée | Robustesse | Affiche « Serveur injoignable » au lieu de « Failed to fetch ». |
| `api` | Code HTTP joint à l'erreur, message par défaut si la réponse est vide | Robustesse | L'appelant peut réagir selon le code. |
| `api` | Message affiché quand la session expire (401) | Robustesse | Le joueur était ramené à la connexion sans explication. |
| `api` | En-tête `Authorization` envoyé seulement s'il y a un jeton | Refactorisation | Envoyait `Bearer null`. |
| `dansLeMonde`, `estVisible` | Ajoutées | Refactorisation | Nomment des conditions longues. |
| `creerMonstre` | Ajoutée, extraite de `creerCase` | Refactorisation | `creerCase` était trop longue. |
| `chargerTuile` | Adresse `/tuile` en minuscules | Refactorisation | Même nomenclature que les autres routes. |
| `erreurAuth` | Ajoutée | Refactorisation | Même ligne répétée à plusieurs endroits. |
| `deplacer` | Bord du monde et tuiles non traversables connues refusés sans appel | Performance | Évite une requête dont le refus est certain. L'API vérifie toujours de son côté. |
| `deplacer` | Recharge la carte après un 409 | Robustesse | Les données affichées sont alors périmées. |
| `rafraichir` | Ajoutée | Refactorisation | Utilisée au démarrage et après un conflit. |
| `afficherEcran` | Ajoutée | Refactorisation | `demarrerJeu` et `deconnecter` répétaient les trois mêmes lignes. |
| `demarrerJeu` | Affiche l'erreur au lieu de l'ignorer | Robustesse | Si l'API était arrêtée, rien n'était affiché. |
| `simuler` | `N` renommé `echantillons`, constantes utilisées | Refactorisation | Plus lisible. |
| `formaterChance`, `formaterPlage`, `formaterCoups` | Ajoutées, extraites de `afficherSimulation` | Refactorisation | Remplacent des conditions ternaires imbriquées. |

### `Web/index.html`

| Élément | Changement | Enjeu | Justification |
|---|---|---|---|
| Mot de passe (inscription) | `maxlength="128"` | Robustesse | Même limite que l'API. |
| Message d'erreur de connexion | `role="alert"` | Robustesse | Annoncé par les lecteurs d'écran, comme l'erreur du jeu. |

## Tests

| Fichier | Changement | Enjeu | Justification |
|---|---|---|---|
| `Api.Tests/SessionsTests.cs` | Ajouté | Robustesse, Sécurité | Vérifie qu'un jeton identifie le bon joueur, cesse de fonctionner après la déconnexion et qu'un jeton invalide est refusé. |

## Codes de réponse de l'API

| Endpoint | Codes |
|---|---|
| `POST /api/auth/register` | 201, 400, 409, 413, 429, 500 |
| `POST /api/auth/login` | 200, 400, 401, 413, 429, 500 |
| `POST /api/auth/logout` | 204 |
| `GET /api/personnage/moi` | 200, 401, 500 |
| `PUT /api/personnage/deplacer` | 200, 400, 401, 404, 409, 413, 500 |
| `GET /api/tuile/{x}/{y}` | 200, 400, 401, 403, 404, 500 |

## Limites connues

- Les jetons restent en mémoire : un redémarrage de l'API déconnecte tout le monde. Le passage à JWT avec jeton d'actualisation est prévu pour une étape future.
- Le site doit être servi localement (par exemple avec Live Server). Ouvrir `index.html` directement par double-clic ne fonctionne plus à cause de la restriction CORS.
- Le repeuplement et la liste des villes supposent une seule instance de l'API.
