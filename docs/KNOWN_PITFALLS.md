# Known Pitfalls

## Objets Métiers / COM
- **Bitness** : `Objets100c.dll` est un ActiveX **32 bits**. **Toute l'application** DOIT
  être en **x86** (`PlatformTarget=x86`). Un process 64 bits ne peut pas charger la DLL ;
  et un Windows 32 bits ne peut pas exécuter un process 64 bits → x86 partout.
- **Appartement STA** : les objets COM doivent être créés et appelés sur le **même thread
  STA**. Ne jamais appeler les Objets Métiers depuis le thread d'UI ni le pool de threads
  (déjà géré par `StaExecutor`, qui exécute tout le COM sur un thread STA dédié).
- **Plantage COM = fermeture de l'appli** : le COM étant hébergé en process (plus de
  worker isolé), une erreur fatale COM peut fermer l'UI. À surveiller ; réintroduire une
  isolation par service séparé si la stabilité l'exige.
- **Base commerciale** : exige sa base **comptable liée et ouverte** (`CptaApplication`)
  AVANT `Open()`. Un import d'articles/documents échoue si seule la cpta est ouverte.
- **ProgID** : les ProgID par défaut de `sage.progids.json` sont des hypothèses ; les
  **confirmer** sur un poste Sage (regedit `HKCR`, ou OLE/COM Object Viewer).

## Données / mapping
- **Séparateur décimal** : « 1,50 » (fr) vs « 1.50 » (invariant). `ValueConverter`
  prend le séparateur le plus à droite comme décimal — vérifier les sources ambiguës
  (ex. « 1.234 » sans décimale peut être lu comme 1234).
- **Encodage des fichiers texte** : exports Sage souvent en **Windows-1252**. Défaut du
  `DelimitedTextSourceReader` = 1252 ; passer un encodage explicite pour de l'UTF-8.
- **Champs obligatoires** : créer un objet métier sans ses champs requis lève une erreur
  COM peu explicite ; cadrer les champs requis par domaine dans les profils de mapping.
