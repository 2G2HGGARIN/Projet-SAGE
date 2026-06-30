# Technical Debt

_Mis à jour le 2026-06-30 (après bascule tout-x86 in-process)._

- **ProgID & propriétés Sage non vérifiés** : valeurs par défaut (`sage.progids.json`)
  faute de poste Sage sur le poste de dev. À confirmer avant toute mise en production.
  (cf. KNOWN_PITFALLS)
- **Aucun test d'intégration COM réel** : seuls Core (lecteurs + mapping) sont couverts.
  L'accès Objets Métiers n'est testable de bout en bout que sur un poste avec `Objets100c.dll`.
- **Rendu UI non vérifié visuellement** : l'application compile en x86 mais n'a pas été
  observée à l'écran dans l'environnement de dev (pas de session graphique interactive).
- **Perte de l'isolation anti-crash** : conséquence assumée de l'hébergement COM en process
  (suppression du worker). Réintroduire un service séparé si la stabilité l'exige.
- **Gestion d'annulation** : `CancellationToken` propagé mais l'annulation fine d'un appel
  COM en cours n'est pas implémentée (l'import s'arrête entre deux lignes).
- **Pas encore de persistance des profils de mapping** (prévu P3).
- **Reprise sur erreur** : pas de transaction multi-lignes ; chaque ligne est autonome
  (`Write()` immédiat). Acceptable pour articles/tiers, à réévaluer pour les documents.
- **`SageSqlReader` : chaîne de connexion** : l'authentification SQL (Windows vs login SQL)
  pour lire la base Sage reste à câbler dans l'UI (distincte des identifiants Sage applicatifs).
