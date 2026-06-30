# Current State — Point de reprise

_Mis à jour le 2026-06-30 (P3.1 registre des bases + fonctionnalité Clients + correctifs)._

> **Pour reprendre dans une nouvelle session** : lire ce fichier, puis `ROADMAP.md`,
> `DECISION_LOG.md`, `SPEC_ADMINISTRATION.md`. Le code est dans `src/` ; build/exécution
> en bas de ce document.

## Architecture (rappel)
**Une seule application x86**, Objets Métiers hébergés **en process** (pas de worker/IPC).
**Écriture** Sage = Objets Métiers (intégrité) ; **lecture** = SQL direct possible.
Base **applicative** (EF Core) distincte des bases Sage, en mode **Local** ou **Centralisé**.

## Projets (6)
- `Contracts` — modèles partagés (`SageConnectionInfo`, `ImportRequest/Result`, `SageClient`…)
  + interface `ISageImportService`.
- `Core` — lecteurs de source (texte tab/`;`, Excel, SQL externe) + moteur de mapping.
- `ObjetsMetiers` (**x86**) — `SageComActivator` (COM tardif), `SageSession`, `ComLateBinding`,
  `StaExecutor` (thread STA), `SageImportService`, `SageSqlReader`, `SageClientReader`.
- `Data` (EF Core 10) — base applicative : `AppDbContext` (Users, Journal, **SageBases**),
  `IdentityService` (init/migrate, auth, **EnsureDatabaseAsync** = migration à chaque login),
  `BaseRegistryService` (registre), `PasswordHasher` (PBKDF2), `DeploymentConfig`/`LocalConfigStore`.
  Migrations : `InitialCreate`, `AddSageBases`.
- `App` (WinUI 3, **x86**) — voir ci-dessous.
- `tests/…Core.Tests` — lecteurs/mapping + `PasswordHasherTests`.

## Livré et VALIDÉ sur la VM de test (poste Sage réel)
- ✅ Assistant 1er lancement (Local/Centralisé) → **base applicative créée** (mode Centralisé
  sur `WIN-NVBNU0GSDT6\SQL_STD_2022`).
- ✅ **Login SuperAdmin** fonctionnel ; comptes SuperAdmin + Admin par défaut.
- ✅ **Main screen** : panneau gauche **Administration** (en 1er) → Paramètres / Utilisateurs /
  Documentations (sous-rubriques **Guide**, **Référentiel Sage**, **Déploiement**, **Migration**,
  ces 3 dernières **réservées SUPERADMIN**) ; puis **Données Sage › Clients** ; puis **Import**.
- ✅ **Connexion Objets Métiers Sage CONFIRMÉE** : ProgID réels =
  **`Objets100c.Cpta.Stream.1`** et **`Objets100c.Cial.Stream.1`** (dans `sage.progids.json`).
  Diagnostic : « Process x86 ✓ · session ouverte · ProgID trouvés ✓ ».
- ✅ **Registre des bases** (P3.1) : écran Connexion = **liste des bases** + **« + Ajouter une
  base »** (modale `AddBaseDialog`, lit la raison sociale `P_DOSSIER.D_RaisonSoc` en SQL) +
  Supprimer (confirmation + journal) + unicité sur base comptable.
- ✅ **Clients** (consultation) : `ClientsListPage` (sélecteur de base, vue **Liste/Cartes**,
  lecture SQL `F_COMPTET` WHERE `CT_Type=0`) → `ClientFichePage` (coordonnées `CT_*` : adresse,
  complément, CP, ville, pays, SIRET, code APE, identifiant TVA) + **carte Waze** (WebView2,
  iframe responsive, géocodage OpenStreetMap) + bouton **Itinéraire** (deeplink Waze).

## Correctifs notables
- Trimming **désactivé** (`PublishTrimmed=false`) : EF Core cassait à l'exécution (réflexion).
- **Migrations appliquées à chaque connexion** (`EnsureDatabaseAsync`) : évite « Nom d'objet
  'SageBases' non valide » quand le schéma évolue, sans réinstaller.
- Écran Clients en try/catch + **handler global `UnhandledException`** (plus de fermeture brutale).

## En cours / à finir
- **P3.1 reste** : bouton **Modifier** une base (→ journal par base) et **Historique** par base.
  Décider si le registre déménage aussi dans **Paramètres › Connexion aux bases** (cf. spec) en
  plus de l'écran Import › Connexion.
- **P3.2** : CRUD comptes + **droits par module** (écriture/modif/suppression).
- **P3.3** : messagerie (SMTP, destinataires, modèles par action, signature, global/par société).
- Enrichir **Clients** : recherche/filtre ; éventuellement plein écran carte.
- **Import articles bout-en-bout** réel (écriture via Objets Métiers) : à éprouver (confirmer
  champs `AR_*` obligatoires).

## Points d'attention / environnement
- **Dev en local**, **tests sur VM** (BlackMesa, Windows Server 2025, Sage + SQL installés).
- Déploiement vers la VM = copier le dossier **`publish\`** (self-contained), PAS les sources.
- Le **runner de tests** est parfois bloqué dans le sandbox de build (Smart App Control,
  `FileLoadException 0x800711C7` sur DLL recompilée) — environnemental, pas une régression.
- Carte Clients : nécessite **WebView2 Runtime** + **internet** (géocodage + embed Waze).

## Build / Exécution / Déploiement
```powershell
# Build + run en développement (poste avec SDK)
dotnet build -c Debug -p:Platform=x86
& ".\src\Sage100.Integration.App\bin\x86\Debug\net10.0-windows10.0.26100.0\win-x86\Sage100.Integration.App.exe"

# Paquet autonome à copier sur la VM de test (dossier publish\ ensuite)
dotnet publish "src\Sage100.Integration.App" -c Release -p:Platform=x86 -r win-x86 --self-contained true -p:WindowsAppSDKSelfContained=true
# → src\Sage100.Integration.App\bin\Release\net10.0-windows10.0.26100.0\win-x86\publish\

# Régénérer une migration EF Core après modif des entités
dotnet ef migrations add <Nom> --project src\Sage100.Integration.Data --output-dir Migrations
```
