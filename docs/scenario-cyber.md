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
| Sauvegarde | `Exposed` · `Protected` · `Infected` (compromise ou chiffrée) | orange · bleu · rouge |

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
| Échec | sauvegarde chiffrée, ou limite de temps dépassée avec un serveur encore infecté, ou « Vérifier » appuyé alors que l'intervention est incomplète |

### Fin de la mission

- **Automatique** (après un `Tick()`) : `BACKUP` chiffré → Échec ; tick 70 atteint → le moteur vérifie tout.
- **Manuelle** : bouton « Vérifier » (`Verify()`) → le moteur vérifie tout et termine la mission.
- Après la fin, toute action est refusée.

## Erreurs du technicien

Chaque erreur est comptée et fait passer un Succès en Succès partiel. Une action simplement **refusée** (serveur inconnu, déjà isolé, déjà signalé…) n'est **pas** une erreur.

| Code (`ActionResult.ErrorCode`) | Quand |
|---|---|
| `FALSE_POSITIVE` | signaler un serveur sain |
| `RESTORE_NOT_ISOLATED` | restaurer un serveur encore connecté |
| `RESTORE_NO_BACKUP` | restaurer alors que la sauvegarde est infectée |
| `RECONNECT_INFECTED` | reconnecter un serveur encore infecté (la reconnexion est refusée) |

**À savoir :** reconnecter dans l'ordre des dépendances (`DB` → `API` → `WEB`). Un serveur dont la dépendance est encore isolée est `Degraded`, et le code de M1 refuse de le reconnecter.

## Temps

- Les règles de l'attaque avancent en **ticks de simulation** (Unity appelle `Tick()` toutes les ~5 s ; les tests l'appellent directement).
- Les temps du rapport JSON viennent de `MissionMetrics` (M1), en **secondes**.

## Rapport JSON (pour la RA)

Exemple généré **par le moteur** (pas à la main) : [`cyber-result.example.json`](cyber-result.example.json), avec `dotnet run --project CyberDemo` (bon parcours, 1 tick = 1 s).
Dans Unity : `JsonUtility.ToJson(scenario.BuildReport(), true)`. Classes : `InfrastructureSimulation/Cyber/CyberReport.cs`.

| Champ | Sens |
|---|---|
| `result` / `resultMessage` | `Success` · `PartialSuccess` · `Failure`, et la phrase à afficher |
| `durationTicks` / `durationSeconds` | durée de la mission (ticks) et temps réel (chrono de M1, `MissionMetrics`) |
| `servers[]` | par serveur : `securityWorst` (pire état = **avant**), `securityFinal` (**après**), `stateFinal`, `network` (`Connected` / `Isolated`) |
| `backup.state` | `Exposed` · `Protected` · `Infected` |
| `metrics.detection*` | premier signalement correct |
| `metrics.containment*` | premier moment où plus aucun serveur infecté n'est connecté |
| `metrics.recovery*` | fin de mission réussie (Succès ou Succès partiel) |
| `metrics.errors` | erreurs du technicien |
| `metrics.serversCompromised` / `serversEncrypted` | serveurs touchés / chiffrés au moins une fois |
| `metrics.servicesAffected` | pire nombre de services arrêtés ou dégradés (WEB, API, DB) |
| `events[]` | journal : `tick`, `t` (secondes), `type`, `serverId`, `message` |

Conventions : états et types **en texte** ; `-1` = jamais atteint ; `""` = aucun serveur. **Format proposé par M3, à valider avec M1 et M4** (contrat commun aux deux scénarios).
