# Scénario 2 — Ransomware simulé (M3)

> **Incident fictif.** Aucun vrai malware, aucun vrai serveur touché : tout est simulé par le moteur C#.

**Objectif pédagogique :** isoler → protéger la sauvegarde → restaurer → reconnecter → vérifier.

## Infrastructure

- 4 serveurs : `WEB`, `API`, `DB`, `BACKUP` (mêmes classes que le scénario 1 : `ServerNode`, `ServerState`, `SecurityState`).
- Dépendances : `WEB` → `API` → `DB` (« WEB a besoin d'API », etc.). `BACKUP` sert à la restauration.

## Déroulement de l'attaque

| Règle | Valeur |
|---|---|
| Patient zéro | `WEB` |
| Propagation | `WEB` → `API` → `DB` → `BACKUP`, 1 saut tous les **5 ticks**, seulement entre serveurs connectés |
| Chiffrement | un serveur compromis devient chiffré après **4 ticks** : son service tombe |
| Limite de temps | **70 ticks** |

Sans action : `BACKUP` est compromis au tick 15 et chiffré au tick 19 → **Échec**.

## États

| État | Valeurs dans le code | Affichage (M4) |
|---|---|---|
| Sécurité | `Healthy` · `Compromised` · `Encrypted` · `Restored` | vert · orange · rouge · vert |
| Réseau | `IsConnected = true` · `IsIsolated = true` | câble normal · câble coupé |
| Sauvegarde | `Exposed` · `Protected` · `Encrypted` | orange · bleu · rouge |

## Actions du technicien

| Action | Règle | Code |
|---|---|---|
| Signaler | Signaler un serveur sain = erreur (faux positif) | moteur M3 |
| Isoler | Bloque la propagation ; les serveurs qui dépendent de lui tombent | `RecoveryManager.IsolateServer` |
| Protéger la sauvegarde | `BACKUP` passe hors ligne, l'infection ne l'atteint plus | moteur M3 |
| Restaurer | Seulement si le serveur est isolé et la sauvegarde saine | `RecoveryManager.RestoreIsolatedServer` |
| Reconnecter | Seulement si le serveur est sain (`Healthy` / `Restored`) et en marche ; sinon erreur | `RecoveryManager.ReconnectServer` |
| Vérifier | Le moteur calcule le résultat | moteur M3 |

## Résultat

| Résultat | Condition |
|---|---|
| Succès | tout est sain et reconnecté, sauvegarde saine, 0 erreur |
| Succès partiel | même état final, au moins 1 erreur |
| Échec | sauvegarde chiffrée, ou limite de temps dépassée avec un serveur encore infecté |

## Temps

- Les règles de l'attaque avancent en **ticks de simulation** (Unity appelle `Tick()` toutes les ~5 s ; les tests l'appellent directement).
- Les temps du rapport JSON viennent de `MissionMetrics` (M1), en **secondes**.
