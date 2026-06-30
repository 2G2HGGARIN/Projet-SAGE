# Spécification — Main screen & module d'administration

_Rédigé le 2026-06-30 à partir des besoins exprimés par l'utilisateur. Document de
travail : à valider / ajuster avant développement._

## Vue d'ensemble

L'application gagne un **écran principal (main screen)** avec un **panneau gauche**
(NavigationView) donnant accès à : **Paramètres**, **Utilisateurs**, **Documentations**,
et l'**assistant d'import** existant (connexion → source → mapping → exécution).

Cela introduit un **module d'administration** qui nécessite une **base de données
applicative** (distincte de Sage) pour persister : comptes & droits, registre des bases
Sage connectées, journaux (par base + général), et configuration de messagerie.
Thème visuel : **moderne, clair**. Boutons récurrents : **Ajouter / Modifier / Supprimer**.

## 0. Déploiement — choix au premier lancement

Au tout premier lancement, l'outil **propose deux modes** d'installation de la base
applicative ; le choix est mémorisé localement (et modifiable ensuite dans Paramètres) :

1. **Local (autonome)** — une base SQL **locale au poste** (SQL Server **LocalDB**, ou SQL
   Express local). **Chaque utilisateur a sa propre base et son propre journal** (LocalDB
   étant par utilisateur Windows). Aucune dépendance à un serveur central.
2. **Centralisé** — une base **partagée** sur une **instance SQL** désignée
   (`SERVEUR\INSTANCE`). Comptes, registre des bases et **journaux communs** à tous les
   postes (audit consolidé).

**Principe technique** : les deux modes utilisent **le même fournisseur SQL Server** et
**les mêmes migrations EF Core** ; seule **la chaîne de connexion** diffère (écrite dans la
config locale du poste). La base et son schéma sont **créés automatiquement par migrations**
au 1er lancement, à l'emplacement choisi. Puis définition du mot de passe **SUPERADMIN**.

**Conséquences** :
- Mode Local → journal/comptes/alertes **propres au poste/utilisateur** (inhérent au mode).
- Mode Centralisé → audit et comptes **consolidés**.
- Pré-requis Mode Local : LocalDB ou SQL Express présent sur le poste.
- Changement de mode ultérieur possible, mais **les données ne migrent pas automatiquement**.

> Le **registre des bases** (§1.1) reste indépendant du mode : il référence **N bases Sage**
> sur **N instances**. Le mode ne concerne que l'emplacement de la **base applicative**.

## 1. Menu « Paramètres »

### 1.1 Connexion aux bases de données (registre des bases)
- **Écran de listing** des bases une fois connectées.
- **Unicité** : impossible d'ajouter deux fois la même base.
- **Affichage** : chaque base est présentée avec sa **raison sociale**, lue dans
  `P_DOSSIER.D_RaisonSoc` (35 car.) de la base — via SQL (lecture) ou `IBPDossier2`.
- **Boutons par base** : Modifier, Supprimer, **Historique**.
- **Modifier** → alimente un **journal de transaction propre à la base** (d'où le bouton
  « Historique » par base).
- **Supprimer** → **message de confirmation** (OK / Annuler). Sur validation → alimente un
  **journal de transaction général** (qui a supprimé la base, date & heure).

### 1.2 Chemins & SQL
- Chaîne de connexion SQL de **lecture**, dossiers d'import par défaut, ProgID Objets Métiers.

### 1.3 Connexion Sage par défaut
- Mémoriser base comptable/commerciale, serveur, utilisateur (pré-remplissage de l'assistant).

### 1.4 Profils de mapping
- Gérer (enregistrer / charger / supprimer) les profils de mapping réutilisables.

### 1.5 Apparence
- Thème **moderne, clair**.

### 1.6 Messagerie (alertes e-mail) — NON obligatoire, NON bloquant
- Alerte l'administrateur par mail lors d'un **ajout / modification / suppression** de base.
- **Configuration SMTP** : serveur, port, sécurité, identifiants.
- **Destinataires** : une ou plusieurs adresses.
- **Modèles de message par type d'action** (ajout / modification / suppression).
- Message en **texte**, pouvant respecter des **contraintes HTML** (pour une signature mise
  en forme).
- **Bouton Signature** : permet d'ajouter une signature aux messages.
- **Bouton Aide** : explique comment rédiger un message texte respectant le HTML et comment
  faire en sorte que la **signature soit ajoutée automatiquement** — en particulier pour les
  utilisateurs **Gmail** et **Outlook**.
- **Portée de la configuration (messages + signature)** :
  - **Globale** (toutes sociétés) **ou** **société par société**.
  - **Règle de priorité** : si une société n'a **aucun** paramétrage → le **général**
    s'applique. Si une société a un paramétrage **individuel** → l'**individuel** s'applique
    pour elle ; les autres restent sur le **général**.

## 2. Menu « Utilisateurs »

- **Comptes propres à l'outil** (authentification applicative).
- **Gestion des droits par module** (chaque module correspond à une mise à jour / table SQL).
- **Restriction des droits par module** : **écriture / modification / suppression**.

### Rôles (déduits)
- **SUPERADMIN** : tout, **y compris** la consultation du **référentiel Sage** (réservé).
- **Admin** (présent par défaut) : administre l'outil **mais ne peut pas** consulter le
  référentiel Sage.
- **Utilisateurs** : droits attribués **par module** (lecture / écriture / modification /
  suppression).

## 3. Menu « Documentations »

- **Guide d'utilisation** : accessible à tous.
- **Référentiel Sage** (champs/préfixes `AR_`, `CT_`, `DO_`, `EC_`, correspondances Objets
  Métiers) : **accessible uniquement au compte SUPERADMIN**.

## Implications techniques (à valider)

- **Base de données applicative** (hors Sage) requise pour : comptes & rôles, droits par
  module, registre des bases, journaux (par base + général), config messagerie (globale +
  par société), signatures.
- **Authentification** : écran de connexion + mots de passe **hachés** ; rôles +
  permissions par module.
- **Service de notification SMTP** : asynchrone, tolérant aux pannes (non bloquant).
- **Audit/journaux** : tables dédiées (horodatage, utilisateur, action, base concernée).
- **Lecture `D_RaisonSoc`** : via `SageSqlReader` (SQL) ou `IBPDossier2` (Objets Métiers).
