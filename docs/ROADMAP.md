# Roadmap

## Maintenant — P1 : Fondations ✅ (livré 2026-06-30)
- Solution + Contracts + Core (lecteurs Excel / texte délimité / SQL) + moteur de mapping.
- Worker x86 : hôte COM tardif, IPC JSON-RPC/Named Pipe, STA, handler Articles.
- Tests unitaires Core.

## P2 : UI WinUI 3 (assistant 4 étapes) ✅ (livré 2026-06-30)
- Coquille WinUI 3 (NavigationView) en 4 étapes (connexion / source / mapping / exécution).
- Écrans : connexion base, sélection de source, **mapping colonnes ↔ propriétés Sage**,
  aperçu, exécution, **rapport ligne par ligne**.

## Bascule architecture : tout-x86 in-process ✅ (2026-06-30)
- Abandon du worker + IPC ; application **unique x86**, COM hébergé en process sur thread STA.
- Nouvelle bibliothèque `Sage100.Integration.ObjetsMetiers` (x86) ; `SageImportService`.
- **`SageSqlReader`** : lecture SQL directe (écriture toujours via Objets Métiers).

## P3.0 : Fondation administration ✅ (livré 2026-06-30)
- Base applicative EF Core (Users, Journal) ; modes de déploiement **Local / Centralisé**.
- Assistant 1er lancement + **login** + rôles **SuperAdmin / Admin** ; hachage PBKDF2.
- **Main screen** : panneau gauche Import + Administration (Paramètres / Utilisateurs /
  Documentations) ; référentiel Sage réservé au SUPERADMIN.

## P3.1 (partiel) + Clients ✅ (livré 2026-06-30)
- **Registre des bases** : listing (`D_RaisonSoc`), ajout via modale (unicité), suppression
  (confirmation → journal). Reste : **Modifier** (journal par base) + **Historique**.
- **Clients** (consultation) : liste/cartes (`F_COMPTET`), fiche (coordonnées + SIRET/APE/TVA),
  carte Waze responsive + itinéraire.
- ProgID Sage confirmés (`Objets100c.Cpta/Cial.Stream.1`) ; connexion Objets Métiers validée.

## Ensuite — P3.1 (fin) à P3.4 : Module d'administration (cf. SPEC_ADMINISTRATION.md)
- **P3.1 fin** : **Modifier** une base (journal par base), **Historique** par base.
- **P3.2 Utilisateurs & droits** : CRUD comptes, droits par module (écriture/modif/suppr).
- **P3.3 Messagerie** : SMTP, destinataires, modèles par action, signature, global/par société.
- **P3.4 Documentations** : guide + référentiel Sage (SUPERADMIN).
- Transverse : handlers **Tiers/Clients**, source **SQL externe** éprouvée, profils de mapping (JSON).

## Plus tard — P4 : Documents & comptabilité
- Documents **Vente / Achat / Stock / Interne** : en-tête + lignes + processus
  (création de document, transformation), `DocumentType`.
- **Écritures comptables** (`FactoryEcriture`, `EC_*`) avec contrôle d'équilibre.

## Transverse
- Journalisation/observabilité, packaging/déploiement (MSIX ou unpackaged),
  confirmation des ProgID et des champs obligatoires sur poste Sage.
