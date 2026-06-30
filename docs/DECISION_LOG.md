# Decision Log

## 2026-06-30 — Stack & architecture d'intégration Sage 100

**Décision** : Application de bureau **C# / .NET 10 / WinUI 3** pour l'import de
données dans Sage 100, écriture via les **Objets Métiers** (COM `Objets100c.dll`,
namespace `Objets100cLib`) plutôt qu'en SQL direct.
**Raison** : les Objets Métiers garantissent les contrôles de cohérence, l'initialisation
par valeurs par défaut/héritées et l'intégrité (numérotation, soldes, stock) — non
reproductibles de façon fiable en écriture SQL brute.
**Conséquences** : dépendance à l'ActiveX Sage installé sur le poste d'exécution.

## 2026-06-30 — Isolation COM 32 bits : worker x86 + IPC  ⚠️ ANNULÉE (voir révision 2026-06-30 bis)

**Décision** : UI WinUI 3 en **x64**, **process worker séparé x86** hébergeant les
Objets Métiers ; communication **JSON-RPC** (StreamJsonRpc) sur **Named Pipe**.
**Raison** : `Objets100c.dll` est un ActiveX 32 bits ; isoler le COM dans un process
x86 évite de contraindre toute l'UI en x86 et découple les cycles de vie / crashes.
**Conséquences** : sérialisation des lignes via DTO (`Sage100.Integration.Contracts`) ;
le worker doit tourner en STA (cf. décision suivante).
**Statut** : **annulée** après précision de l'utilisateur (cf. révision ci-dessous).

## 2026-06-30 bis — Révision : application unique x86, COM en process (remplace le worker + IPC)

**Décision** : **une seule application WinUI 3 en x86**, hébergeant les Objets Métiers
**directement en mémoire** sur un thread STA dédié (`StaExecutor`). Suppression du
process worker, du Named Pipe et de JSON-RPC. Le COM est servi par
`Sage100.Integration.ObjetsMetiers` (bibliothèque x86) via `SageImportService`.
**Raison** : l'utilisateur a précisé que (a) Sage tourne en environnement 32 bits et que
l'outil doit respecter la même contrainte, et (b) Sage peut être installé sur Windows
**32 ou 64 bits**. Or un Windows 32 bits **ne peut pas exécuter** un processus 64 bits :
une UI x64 serait donc non installable sur ces postes. Une build **x86 unique** tourne sur
Windows 32 **et** 64 bits → portabilité maximale, et l'isolation par worker perd sa raison
d'être puisque l'UI elle-même est x86.
**Conséquences** : architecture nettement plus simple (1 process, appels en mémoire,
moins de code) ; on **perd l'isolation anti-crash** (un plantage COM ferme l'UI) —
réintroduisible plus tard via un service séparé si la stabilité l'exige. Le découpage en
bibliothèques (moteur d'import indépendant des écrans) est conservé : c'est lui le socle
d'évolutivité (imports planifiés, service serveur, etc.).

## 2026-06-30 — Base applicative : deux modes de déploiement au 1er lancement

**Décision** : l'outil propose au premier lancement **Local (autonome)** — base SQL locale
(LocalDB / SQL Express), **un journal par utilisateur** — **ou Centralisé** — base partagée
sur une **instance SQL** désignée, audit consolidé. **Un seul fournisseur SQL Server** et
**un seul jeu de migrations EF Core** pour les deux modes : seule la chaîne de connexion
(en config locale du poste) diffère. La base + le schéma sont créés par migrations au 1er
lancement. Le **registre des bases** reste indépendant du mode et référence N bases Sage sur
N instances. L'historique est donc consultable localement (mode Local) ou de façon
consolidée (mode Centralisé).
**Raison** : laisser le client choisir entre simplicité autonome et gouvernance centralisée,
sans dupliquer le code. SQLite sur partage réseau écarté (verrouillage non fiable →
corruption en écriture concurrente). SQL Server/Express est déjà présent (pré-requis Sage).
**Conséquences** : en mode Local, comptes/journaux/alertes sont propres au poste ;
changement de mode ultérieur possible mais sans migration automatique des données.

## 2026-06-30 — Lecture SQL directe, écriture via Objets Métiers

**Décision** : l'**écriture** dans Sage passe **exclusivement** par les Objets Métiers ;
la **lecture/consultation** (contrôles d'existence, listes de référence, aperçus) peut
emprunter une voie **SQL directe** (`SageSqlReader`).
**Raison** : règle métier confirmée par l'utilisateur ; le SQL direct en lecture est plus
rapide et n'altère pas l'intégrité puisqu'il n'écrit rien.
**Conséquences** : `SageSqlReader` n'autorise que des requêtes `SELECT` (garde-fou).

## 2026-06-30 — Liaison COM tardive (late binding)

**Décision** : activer et piloter les objets COM par **liaison tardive** (`ProgID` +
`Type.InvokeMember` / `dynamic`), sans assembly d'interop au build. ProgID dans
`worker.progids.json`.
**Raison** : `Objets100c.dll` n'est pas présent sur le poste de développement ; le late
binding permet de compiler partout et de n'exiger la DLL qu'à l'exécution. Reproduit
l'idiome `Option Strict Off` des exemples officiels.
**Conséquences** : pas de vérification de type au compile-time des propriétés Sage ;
les ProgID doivent être **confirmés** sur un poste Sage réel.

## 2026-06-30 — Affinité STA des appels Objets Métiers

**Décision** : toutes les méthodes RPC du worker s'exécutent sur **un unique thread STA**
via un `SynchronizationContext` dédié affecté à `JsonRpc.SynchronizationContext`.
**Raison** : les objets COM ActiveX ont une affinité d'appartement (STA) ; les appeler
depuis le pool de threads provoquerait des erreurs de marshalling.
**Conséquences** : traitement d'import séquentiel côté worker (acceptable ; l'intégrité
Sage prime sur le parallélisme).

## 2026-06-30 — Modèle de mapping configurable

**Décision** : pipeline `SourceReader → MappingEngine(MappingProfile) → ImportRequest →
worker`. Le mapping associe colonne source → propriété Objet Métier (`XX_*`), avec type
cible, obligation et valeur par défaut. Documents : regroupement des lignes par clé.
**Raison** : couvrir uniformément Excel / texte délimité / SQL externe, et répondre à
l'exigence de mapping pour la source SQL.
**Conséquences** : profils de mapping persistables (JSON) — prévu en P2/P3.
