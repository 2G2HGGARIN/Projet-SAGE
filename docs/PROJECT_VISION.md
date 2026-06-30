# Vision du projet

> Ce document décrit **pourquoi** l'outil existe, **pour qui**, et **comment on
> mesure son succès**. Il ne décrit pas l'implémentation (voir `ARCHITECTURE.md`).

## Raison d'être (Purpose)

L'outil est une **application de bureau Windows** dont l'unique mission est
d'**importer des données métier dans une base Sage 100** de façon fiable, traçable
et reproductible.

Aujourd'hui, l'alimentation d'une base Sage 100 à partir de sources externes (fichiers
Excel transmis par un client, exports d'un ancien logiciel, base SQL d'un autre système)
se fait soit à la main (ressaisie, lente et source d'erreurs), soit par des scripts SQL
artisanaux qui **écrivent directement dans les tables SQL Server**. Cette seconde
approche est dangereuse : elle court-circuite toute la logique métier de Sage
(numérotation des pièces, calcul des soldes, mise à jour des stocks, contrôles de
cohérence, valeurs par défaut et héritées). Le résultat est une base techniquement
remplie mais **fonctionnellement incohérente**, que Sage peut ensuite refuser d'ouvrir
ou de traiter correctement.

**Le parti pris fondateur du projet** est donc d'écrire **exclusivement via les
Objets Métiers de Sage** (la bibliothèque ActiveX/COM `Objets100c.dll`). C'est le même
moteur que celui utilisé par l'interface Sage elle-même : il applique automatiquement
tous les contrôles, initialisations et automatismes. On échange un peu de performance
brute contre la **garantie d'intégrité** — un compromis volontaire et structurant
(détaillé dans `DECISION_LOG.md`).

## Utilisateurs (Users)

- **Intégrateurs / consultants Sage** (profil principal, ex. équipe 2g2h-techs) qui
  réalisent des reprises de données lors de la mise en place d'un dossier client, ou
  des imports récurrents.
- **Équipes de gestion / ADV / comptabilité** côté client final, qui doivent injecter
  périodiquement des lots (nouveaux articles, nouveaux clients, commandes, écritures)
  préparés dans Excel ou issus d'un autre système.

Ces utilisateurs **connaissent le métier Sage** (ils savent ce qu'est un article, un
tiers, un document de vente) mais **ne sont pas développeurs**. L'outil doit donc rendre
visible et paramétrable la **correspondance entre leurs colonnes source et les champs
Sage**, sans leur demander d'écrire du code.

## Objectifs métier (Business Goals)

1. **Supprimer la ressaisie** et les écritures SQL directes risquées.
2. **Couvrir les principaux domaines** d'import Sage 100 :
   articles, tiers/clients, documents (vente, achat, stock, interne) et écritures
   comptables.
3. **Accepter des sources hétérogènes** : Excel, fichiers texte (séparateur tabulation
   ou point-virgule), et **base SQL externe** avec mapping des champs.
4. **Rendre chaque import auditable** : un rapport ligne par ligne indiquant ce qui a
   été créé/mis à jour et, en cas d'échec, l'erreur Sage exacte.
5. **Préserver l'intégrité de la base** en toutes circonstances (cf. raison d'être).

## Indicateurs de succès (Success Metrics)

- **Fiabilité** : un import « réussi » produit dans Sage des données strictement
  équivalentes à une saisie manuelle (mêmes contrôles, mêmes valeurs par défaut).
- **Traçabilité** : 100 % des lignes traitées apparaissent dans le rapport avec un
  statut explicite (succès + identifiant créé, ou échec + motif).
- **Autonomie de l'utilisateur métier** : un import récurrent peut être rejoué sans
  intervention d'un développeur, en réutilisant un **profil de mapping** enregistré.
- **Réversibilité maîtrisée** : aucune écriture hors Objets Métiers, donc aucun
  contournement des sécurités Sage.

## Hors périmètre (Non-Goals)

- L'outil **n'est pas un ETL généraliste** ni un synchroniseur bidirectionnel : il
  **importe vers Sage**, il n'exporte pas et ne réécrit pas la source.
- Il ne **modifie pas le schéma** de la base Sage et ne remplace pas l'administration
  Sage (sauvegardes, droits, paramétrage du dossier).
- Il ne vise pas (dans un premier temps) le temps réel / les très gros volumes en
  streaming : le besoin est l'**import par lots** contrôlé.
