# InfraVerse XR — Guide d'intégration du scénario Infrastructure (M2)

## 1. Objectif

Intégrer le moteur C# de maintenance des infrastructures informatiques dans l'environnement immersif Unity.

Le scénario simule une panne du serveur de base de données, la dégradation des services dépendants, le diagnostic du technicien et la restauration de l'infrastructure.

## 2. Importation des scripts

Copier les dossiers suivants depuis InfrastructureSimulation vers Assets/InfraVerse/Engine/ :

- Analytics
- Core
- Infrastructure
- Missions

Copier les scripts suivants depuis UnityAdapter vers Assets/InfraVerse/Unity/ :

- InfrastructureScenarioBehaviour.cs
- InfrastructureServerVisual.cs

Ne pas importer Program.cs, les dossiers bin et obj, ni les fichiers .csproj.

Si les classes communes sont déjà présentes dans Unity, ne pas les dupliquer.

Créer également un fichier Assets/csc.rsp contenant :

-nullable:enable

## 3. Configuration de la scène Unity

Créer un GameObject vide nommé InfrastructureScenario et lui ajouter le composant InfrastructureScenarioBehaviour.

Ajouter le composant InfrastructureServerVisual à chaque serveur.

Dans l'Inspector, renseigner :

- L'identifiant du serveur : WEB, API, DB ou BACKUP.
- La référence vers InfrastructureScenarioBehaviour.
- Le Renderer utilisé pour afficher l'état du serveur.

## 4. Méthodes disponibles

| Méthode | Fonction |
|---|---|
| Demarrer() | Démarrer ou recommencer la mission |
| Diagnostiquer(string serverId) | Diagnostiquer un serveur |
| Restaurer() | Restaurer l'infrastructure |
| GetServers() | Consulter les états des serveurs |

## 5. États visuels des serveurs

| État | Couleur |
|---|---|
| Running | Vert |
| Degraded | Jaune |
| Offline | Rouge |
| Recovering | Bleu |

La restauration étant actuellement synchrone, l'état Recovering peut ne pas être visible à l'écran.

## 6. Événements Unity

| Événement | Utilisation |
|---|---|
| onMessage | Afficher les messages et les alertes |
| onStateChanged | Actualiser les états des serveurs |
| onFinished | Afficher le résultat final |

## 7. Rapport JSON

Un rapport JSON est généré automatiquement à la fin de la mission dans Application.persistentDataPath.

Le chemin du fichier est disponible via LastReportPath après un export réussi.

Le rapport contient :

- Les métriques de performance.
- Le temps de diagnostic et de résolution.
- Le nombre d'erreurs.
- Les services affectés.
- Les états finaux des serveurs.
- L'historique des événements.

Le format est harmonisé avec les principaux champs du scénario de cybersécurité.

Résultats possibles :

- Success : intervention réussie sans erreur.
- PartialSuccess : intervention réussie avec des erreurs.
- Failure : restauration échouée.

## 8. Procédure de validation

1. Démarrer la mission.
2. Vérifier que DB devient indisponible.
3. Vérifier que WEB et API deviennent dégradés.
4. Vérifier que BACKUP reste opérationnel.
5. Diagnostiquer DB.
6. Restaurer l'infrastructure.
7. Vérifier que tous les serveurs redeviennent opérationnels.
8. Vérifier le résultat final et la génération du rapport JSON.

## 9. Répartition des responsabilités

**M1 — Logique infrastructure :** moteur C#, simulation, diagnostic, restauration, métriques, rapports et scripts d'intégration.

**M2 — Environnement Unity :** modèles 3D, interactions, interface utilisateur et intégration des scripts.

**M1 et M2 :** validation du scénario complet dans Unity.

## 10. Validation technique

Le moteur C# et les scripts d'intégration ont passé la vérification de compatibilité .NET Standard 2.1 / C# 9.

La validation finale dans la scène Unity reste à effectuer conjointement par M1 et M2.