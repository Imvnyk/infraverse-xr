# Intégrer le scénario cyber dans Unity (guide pour M4)

Le moteur cyber est du **C# pur** : il ne connaît pas Unity.
Un seul script, `CyberScenarioBehaviour`, fait le pont : il fait avancer le temps, reçoit les clics des boutons et écrit le JSON de fin.

```
Boutons (M4) ──► CyberScenarioBehaviour ──► CyberScenario (moteur)
Supervision (M4) ◄── onCyberEvent / onMessage ◄──┘
Scène RA (M4) ◄── cyber-result.json (à la fin)
```

## 1. Copier les fichiers dans le projet Unity

| Copier | Vers (exemple) |
|---|---|
| `InfrastructureSimulation/` **sans** `Program.cs`, `bin/`, `obj/`, `*.csproj` | `Assets/InfraVerse/Engine/` |
| `UnityAdapter/CyberScenarioBehaviour.cs` | `Assets/InfraVerse/Unity/` |

`Program.cs` est la démo console de M1 (instructions de haut niveau) : il ne compile pas dans Unity.

Ajouter aussi un fichier `Assets/csc.rsp` contenant la ligne `-nullable:enable`. Sans lui, Unity affiche des avertissements `CS8632` sur les `?` du moteur (le code marche quand même).

Vérifié : le moteur compile en .NET Standard 2.1 / C# 9 (`InfrastructureSimulation.UnityCheck`), adaptateur compris, avec Unity 6000.6.

## 2. Mettre en place la scène

1. Créer un GameObject vide `CyberScenario`, puis lui ajouter `CyberScenarioBehaviour`.
2. Dans l'Inspector :
   - **Tick Seconds** = durée d'un tick (5 s par défaut) ;
   - **Start On Play** = démarre la mission au lancement (sinon, appeler `Demarrer()`) ;
   - **Report File Name** = nom du JSON (`cyber-result.json`).

## 3. Brancher les boutons

Dans le `OnClick` d'un bouton : glisser le GameObject `CyberScenario`, choisir la méthode et taper l'id du serveur (`WEB`, `API`, `DB`, `BACKUP`).

| Méthode | Paramètre | Rôle |
|---|---|---|
| `Signaler(string)` | id | signaler un serveur compromis (serveur sain = erreur) |
| `Isoler(string)` | id | couper les câbles |
| `Reconnecter(string)` | id | rebrancher (serveur infecté = erreur) |
| `Restaurer(string)` | id | restaurer depuis la sauvegarde (serveur isolé + sauvegarde saine) |
| `ProtegerSauvegarde()` | — | mettre BACKUP hors ligne |
| `Verifier()` | — | terminer la mission : le moteur donne le résultat |
| `Demarrer()` | — | (re)commencer une mission |

Le bon parcours (rappel, vers le tick 6) : signaler WEB et API → isoler WEB et API → protéger la sauvegarde → restaurer WEB et API → reconnecter API puis WEB → vérifier = **Succès**.

## 4. Afficher (supervision)

| Événement | Quand | Usage conseillé |
|---|---|---|
| `onMessage (string)` | chaque événement | texte prêt : `"[t6] WEB signalé comme compromis."` → journal / alerte |
| `onCyberEvent (CyberEvent)` | chaque événement | `Type` (Alert, Compromised, Encrypted, Error, End…) → icône, couleur, son |
| `onStateChanged ()` | après chaque tick et chaque action | relire `Snapshot` et rafraîchir les serveurs |
| `onFinished (CyberResult)` | fin de mission | `Outcome` + `Message` → écran de fin ; le JSON est déjà écrit |

Lecture depuis un script de M4 :

```csharp
CyberSnapshot snap = cyber.Snapshot;            // Tick, Servers, Backup
foreach (ServerSnapshot s in snap.Servers)
{
    // s.Id, s.State (Running/Degraded/Offline), s.Security (Healthy/Compromised/Encrypted/Restored), s.IsConnected
}
int erreurs = cyber.ErrorCount;
```

## 5. Le JSON pour la scène RA

- Écrit automatiquement à la fin (bouton Vérifier **ou** fin automatique : sauvegarde chiffrée, temps limite).
- Emplacement : `Application.persistentDataPath/cyber-result.json` ; le chemin exact est dans `LastReportPath` et dans la Console.
- Lecture : `JsonUtility.FromJson<CyberReport>(File.ReadAllText(path))`.
- Champs : voir `docs/scenario-cyber.md` (section « Rapport JSON ») et l'exemple `docs/cyber-result.example.json`.

## 6. À confirmer ensemble

- Où la scène RA lit le JSON (même dossier `persistentDataPath` ?).
- Version Unity commune (testé avec 6000.6).
- Durée du tick en démo (5 s ou plus court pour la présentation).
