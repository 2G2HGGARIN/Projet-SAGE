# Architecture

> Ce document explique **comment** l'outil est construit et **pourquoi** ces choix.
> Les décisions sont résumées dans `DECISION_LOG.md` ; ici on les remet dans leur
> contexte pour qu'un lecteur comprenne la logique d'ensemble.

## Schéma de contexte (Context Diagram)

```
┌──────────────────────────────────────────────────────────────────────┐
│  Poste Windows (32 ou 64 bits) — Application UNIQUE en x86             │
│  Sage100.Integration.App  (WinUI 3, x86)                              │
│                                                                        │
│   Écrans : connexion · source · mapping · exécution / rapport          │
│        │                                  │                            │
│        ▼                                  ▼                            │
│   ┌──────────────────┐         ┌──────────────────────────────────┐    │
│   │ Core             │         │ ObjetsMetiers (x86)              │    │
│   │ lecteurs +       │         │  SageImportService               │    │
│   │ mapping          │         │  → thread STA dédié (StaExecutor)│    │
│   └──────────────────┘         │  → Objets Métiers (COM tardif)   │    │
│                                │  → SageSqlReader (lecture SQL)   │    │
│                                └───────┬───────────────┬──────────┘    │
│                                écriture│         lecture│              │
│                                  ┌─────▼─────┐         │              │
│                                  │Objets100c │         │              │
│                                  │(ActiveX   │         │              │
│                                  │ 32 bits)  │         │              │
│                                  └─────┬─────┘         │              │
└────────────────────────────────────────┼───────────────┼──────────────┘
   Sources externes                       │               │
   (Excel / TXT / SQL ext.) ─► Core        ▼               ▼
                              ┌─────────────────────────────────────────┐
                              │  Base Sage 100 (SQL Server / Express)   │
                              │  comptable (.mae) + commerciale (.gcm)  │
                              └─────────────────────────────────────────┘
   Écriture = Objets Métiers (obligatoire) · Lecture = SQL direct possible
```

## Décisions structurantes et leur justification

### 1. Écrire via les Objets Métiers, jamais en SQL direct
**Choix.** Toute écriture passe par `Objets100c.dll` (namespace `Objets100cLib`).
**Pourquoi.** C'est le moteur métier officiel de Sage : il applique les contrôles de
cohérence, l'initialisation par valeurs par défaut/héritées, la numérotation, les soldes
et le stock. Reproduire cela en SQL brut est à la fois énorme et fragile, et casserait
l'intégrité du dossier. On accepte le coût (dépendance à l'ActiveX, écriture séquentielle)
en échange de la **garantie d'intégrité**. C'est le principe directeur du projet.

### 2. Application unique en x86, COM hébergé en process
**Choix.** **Une seule application** WinUI 3 compilée en **x86**, hébergeant les Objets
Métiers **directement en mémoire** (pas de processus worker, pas d'IPC).
**Pourquoi.** `Objets100c.dll` est un ActiveX **32 bits** : seul un process 32 bits peut le
charger. Comme Sage s'installe aussi bien sur Windows **32 que 64 bits**, et qu'un Windows
32 bits **ne peut pas exécuter** un process 64 bits, l'application doit être **x86** pour
être installable partout où Sage l'est. Une build x86 unique couvre les deux Windows.
Dès lors, l'UI étant elle-même x86, séparer un worker x86 n'apporte plus rien d'essentiel :
on héberge le COM en process, ce qui supprime toute la plomberie inter-process.
**Conséquences.** Beaucoup moins de code et de points de défaillance ; on **perd
l'isolation anti-crash** (un plantage COM ferme l'UI), réintroduisible plus tard via un
service séparé. (Révision actée dans `DECISION_LOG.md` ; remplace l'ancien worker + IPC.)

### 3. Lecture SQL directe, écriture via Objets Métiers
**Choix.** L'**écriture** passe **exclusivement** par les Objets Métiers (intégrité) ; la
**lecture/consultation** peut emprunter une voie **SQL directe** via `SageSqlReader`.
**Pourquoi.** Règle métier : on ne peut écrire de façon cohérente que par les Objets
Métiers, mais interroger la base en SQL (existence d'un article/tiers, listes de référence,
aperçus) est **plus rapide** et sans risque puisqu'aucune écriture n'a lieu. `SageSqlReader`
n'autorise donc que des requêtes `SELECT`.

### 4. Liaison COM tardive (late binding) plutôt qu'assembly d'interop
**Choix.** Les objets COM sont activés par **ProgID** puis pilotés par **liaison tardive**
(`Type.InvokeMember` / `dynamic`), sans référencer d'assembly d'interop à la compilation.
**Pourquoi.** Deux raisons concrètes :
- `Objets100c.dll` **n'est pas présent sur le poste de développement** (et ne doit pas
  être redistribué) ; le late binding permet de **compiler le worker partout** et de
  n'exiger la DLL **qu'à l'exécution**, sur le poste où Sage est installé.
- C'est l'idiome officiel des exemples Sage (VB.Net `Option Strict Off`), donc le plus
  proche de la documentation de référence.

Contrepartie assumée : pas de vérification de type au compile-time des propriétés
`XX_*` ; les noms (et les ProgID) doivent être **confirmés sur un poste Sage réel**
(`worker.progids.json`, cf. `KNOWN_PITFALLS.md`).

### 5. Affinité de thread STA dans le worker
**Choix.** Toutes les méthodes RPC du worker s'exécutent sur **un unique thread STA**
(via un `SynchronizationContext` dédié affecté à `JsonRpc.SynchronizationContext`).
**Pourquoi.** Les objets COM ActiveX vivent dans un **appartement à thread cloisonné
(STA)** : ils doivent être créés ET appelés depuis le **même thread**. StreamJsonRpc, par
défaut, répartit les appels sur le pool de threads — ce qui provoquerait des erreurs de
marshalling COM. On force donc l'exécution sur un thread STA unique. Conséquence acceptée :
le traitement d'un lot est **séquentiel** côté worker — cohérent avec le principe « intégrité
avant parallélisme ».

### 6. Un pipeline de mapping configurable et unifié
**Choix.** `Source → MappingEngine(MappingProfile) → ImportRequest → SageImportService`.
**Pourquoi.** Les trois familles de sources (Excel, texte délimité, SQL externe) ont des
formats différents mais un **besoin commun** : associer une colonne source à une propriété
Objet Métier, avec type cible, caractère obligatoire et valeur par défaut. En normalisant
d'abord toute source en une `SourceTable`, puis en appliquant un **profil de mapping**, on
écrit la logique de correspondance **une seule fois** pour toutes les sources, et on répond
directement à l'exigence de mapping pour la base SQL externe. Les profils seront
**enregistrables** (JSON) pour rejouer un import sans reparamétrage.

## Couches (Layers)

| Couche | Projet | Responsabilité | Bitness |
|---|---|---|---|
| Présentation | `Sage100.Integration.App` (WinUI 3) | Écrans, interaction, rapport | **x86** |
| Modèles partagés | `Sage100.Integration.Contracts` | DTO + interface `ISageImportService` | AnyCPU |
| Traitement | `Sage100.Integration.Core` | Lecteurs de source + moteur de mapping + conversion | AnyCPU |
| Intégration Sage | `Sage100.Integration.ObjetsMetiers` | Hôte COM en process, session, handlers, thread STA, `SageSqlReader` | **x86** |

> Toute la solution se compile et s'exécute en **x86**. `Contracts` et `Core` sont AnyCPU
> mais sont consommés par une application x86.

## Frontières (Boundaries)

- **`Contracts`** ne contient que des **modèles** (DTO) et l'**interface de service**
  `ISageImportService`. Il découple les écrans du moteur d'intégration : c'est la
  frontière logique qui permettra demain d'exposer le moteur autrement (ligne de commande,
  service) sans toucher aux écrans.
- **`Core` ne connaît pas le COM** : il produit des `ImportRequest` neutres. Tout ce qui
  touche aux Objets Métiers est confiné dans `ObjetsMetiers`. On peut donc tester `Core`
  intégralement **sans Sage installé** (8 tests unitaires verts).
- **Affinité STA** : `ObjetsMetiers` confine tous les appels COM au thread de
  `StaExecutor` ; l'UI ne touche jamais le COM directement.

## Flux principaux (Major Flows)

**Flux d'import (nominal) :**
1. L'utilisateur se connecte → `SageImportService.OpenAsync(connexion)` ouvre la base
   comptable (et la commerciale si fournie — elle exige sa comptable liée et ouverte au
   préalable), sur le thread STA.
2. L'utilisateur sélectionne une source → `Core` la lit en `SourceTable`.
3. L'utilisateur règle le **mapping** (colonnes ↔ propriétés Sage) → `MappingEngine`
   produit un `ImportRequest` (+ la liste des lignes rejetées avant écriture).
4. `ImportAsync(request)` → pour chaque ligne (sur le thread STA) : factory → `Create()`
   (ou relecture si mise à jour) → affectation des propriétés → `Write()`.
5. `ImportResult` ligne par ligne → l'UI affiche le **rapport**.
6. `CloseAsync()` ferme proprement les bases.

**Flux d'erreur :** toute exception COM est capturée par ligne (jamais propagée brute),
convertie en message lisible (HRESULT + texte Sage / `IFailInfoCol`) et rattachée à la
ligne concernée dans le rapport. Une option « arrêter à la première erreur » existe ; par
défaut on **poursuit** ligne par ligne pour traiter le lot complet.
