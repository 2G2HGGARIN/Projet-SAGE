# Modèle du domaine

> Ce document définit le **vocabulaire métier** manipulé par l'outil et les **relations**
> entre les concepts. Il fait le pont entre trois mondes : les **tables SQL Sage**, les
> **Objets Métiers** qui les exposent, et les **types internes** de l'application.

## Concepts fondamentaux (Core Concepts)

### Côté Sage 100 (rappel)
- **Base comptable** (fichier `.mae`) : tiers, comptes généraux, journaux, écritures.
  Point d'entrée Objet Métier : `BSCPTAApplication100c`.
- **Base commerciale** (fichier `.gcm`) : articles, clients commerciaux, dépôts,
  documents (devis, commandes, factures…). Point d'entrée : `BSCIALApplication100c`.
  **Elle est toujours rattachée à une base comptable** : on doit ouvrir la comptable
  puis lier `CptaApplication` avant d'ouvrir la commerciale.
- **Objet métier** (`IBOxxx`) : représentation manipulable d'un enregistrement (un
  article, un tiers, un document). On l'obtient par une **factory** (`IBOxxxFactory`),
  on renseigne ses **propriétés** (`XX_*`), puis on l'enregistre avec `Write()`.
- **Convention de préfixe** : chaque table/objet porte un préfixe de champ. Comprendre le
  préfixe, c'est savoir à quel objet on a affaire :

  | Préfixe | Domaine | Objet Métier | Base |
  |---|---|---|---|
  | `AR_` | Article | `IBOArticle3` (`FactoryArticle`) | commerciale |
  | `CT_` | Tiers / client / fournisseur | `IBOTiers3` / `IBOClient3` | comptable / commerciale |
  | `DO_` | Document (en-tête) | `IBODocumentVente3` / `…Achat` / `…Stock` / `…Interne` | commerciale |
  | `DL_` | Ligne de document | `IBODocumentLigne3` | commerciale |
  | `EC_` | Écriture comptable | `IBOEcriture3` (`FactoryEcriture`) | comptable |
  | `CG_` | Compte général | `IBOCompteG3` | comptable |

### Côté application (nos types)
Ces types vivent dans `Sage100.Integration.Contracts` et `…Core`. Ils sont **neutres**
(aucune dépendance COM) pour rester testables et transportables par l'IPC.

- **`SageDomain`** — énumération des domaines fonctionnels importables : `Article`,
  `Tiers`, `DocumentVente`, `DocumentAchat`, `DocumentStock`, `DocumentInterne`,
  `EcritureComptable`. C'est la clé qui aiguille vers le **handler** d'import adéquat
  dans le worker.
- **`SourceTable` / `SourceRow`** — représentation tabulaire **indépendante du format**
  d'une source (Excel, texte, SQL). Les colonnes gardent leur nom d'origine. C'est le
  dénominateur commun produit par tous les lecteurs.
- **`FieldMapping`** — une correspondance élémentaire : *colonne source* → *propriété
  Objet Métier* (ex. `"Référence"` → `AR_Ref`), avec un **type cible** (`SageValueType`),
  un caractère **obligatoire**, et une **valeur par défaut** éventuelle. C'est l'unité de
  base du paramétrage utilisateur.
- **`MappingProfile`** — l'ensemble des correspondances pour **un domaine** : les
  `HeaderMappings` (objet principal) et, pour les documents, les `LineMappings` (lignes)
  plus une `DocumentKeyColumn` (clé de regroupement). Un profil est **réutilisable** et
  destiné à être enregistré.
- **`ImportRow`** — une ligne **déjà mappée**, prête pour le worker : un dictionnaire
  `propriété Sage → valeur`, et une liste `Lines` pour les sous-lignes (documents). Le
  worker n'a plus qu'à affecter ces clés/valeurs sur l'objet métier et appeler `Write()`.
- **`ImportRequest` / `ImportResult`** — le lot envoyé et le compte rendu renvoyé
  (statut + identifiant ou erreurs, ligne par ligne).

## Vocabulaire métier (Business Vocabulary)

- **Import** : création (ou mise à jour) d'objets Sage à partir d'une source, **via les
  Objets Métiers**. À distinguer d'une simple copie SQL.
- **Mapping** : association explicite entre les colonnes de la source et les propriétés
  Sage. C'est le cœur du paramétrage ; pour la source SQL externe, c'est la réponse à
  l'exigence « faire le mapping entre les champs de la base SAGE et ceux de la base SQL ».
- **Profil de mapping** : un mapping nommé et enregistré, rejouable pour un import
  récurrent.
- **Domaine** : une famille d'objets (articles, tiers, documents…) ; chaque domaine a son
  handler, sa factory, sa clé d'identité et ses champs obligatoires.
- **Handler** : composant du worker responsable d'un domaine (ex. `ArticleImportHandler`).
- **Clé d'identité** : la propriété qui identifie un objet pour tester son existence
  (ex. `AR_Ref` pour un article) — sert à décider entre **création** et **mise à jour**.
- **Rapport** : restitution ligne par ligne du résultat d'un import (succès + identifiant,
  ou échec + motif Sage).
- **Dry-run** (contrôle à blanc) : exécuter le mapping et la validation **sans `Write()`**,
  pour vérifier un lot avant de l'écrire réellement.

## Relations (Relationships)

```
SourceTable (n lignes, format-agnostique)
      │   appliquée à un
      ▼
MappingProfile ── HeaderMappings ─┐
      │           LineMappings    │  (documents uniquement)
      │           DocumentKeyColumn
      ▼
MappingEngine ──► ImportRequest { Domain, Rows[], Options }
                                     │
                                     ▼
                              ImportRow (en-tête)
                                     └── Lines[] (lignes de détail)
```

- **Domaine « plat » (article, tiers, écriture)** : 1 ligne source → 1 objet métier. Pas
  de sous-lignes. Le `MappingEngine` produit un `ImportRow` par ligne valide.
- **Domaine « document » (vente, achat, stock, interne)** : **plusieurs lignes source**
  partageant la même `DocumentKeyColumn` (ex. n° de pièce) forment **un seul document**.
  La première ligne du groupe alimente l'**en-tête** (`DO_*`), toutes alimentent les
  **lignes** (`DL_*`). C'est la relation **1 en-tête → N lignes**, fidèle au modèle Sage
  où un document `F_DOCENTETE` possède N `F_DOCLIGNE`.
- **Relation comptable ↔ commerciale** : un import commercial (articles, documents)
  nécessite la base comptable **liée et ouverte**. Un import purement comptable
  (écritures) n'ouvre que la base comptable. Cette dépendance est gérée par `SageSession`.
- **Relations Sage référentielles** (non créées par l'outil, mais à respecter dans les
  données) : un document de vente référence un **tiers** (`DO_Tiers`) et ses lignes
  référencent des **articles** (`AR_Ref`) ; une écriture référence un **compte** (`CG_Num`)
  et un **journal**. L'outil **n'invente pas** ces dépendances : si un article ou un tiers
  référencé n'existe pas, l'Objet Métier lèvera une erreur, restituée dans le rapport.
  L'ordre d'import recommandé en découle : **articles & tiers d'abord**, **documents
  ensuite** (cf. `ROADMAP.md`, phases P3 puis P4).
