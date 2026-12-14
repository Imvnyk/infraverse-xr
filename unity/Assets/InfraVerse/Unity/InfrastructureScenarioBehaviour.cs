using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using InfraVerseXR.Missions;
using InfraVerseXR.Analytics;
using InfraVerseXR.Core;

namespace InfraVerseXR.Unity
{
    public class InfrastructureScenarioBehaviour
        : MonoBehaviour
    {
        [SerializeField]
        private bool startOnPlay = true;

        [Tooltip("Serveur en panne au démarrage : WEB, API, DB ou BACKUP.")]
        [SerializeField]
        private string failedServerId = "DB";

        public UnityEvent<string> onMessage =
            new UnityEvent<string>();

        public UnityEvent onStateChanged =
            new UnityEvent();

        public UnityEvent<string> onFinished =
            new UnityEvent<string>();

        [Tooltip("Réponse au bouton « Conseil ».")]
        public UnityEvent<string> onHint =
            new UnityEvent<string>();

        private InfrastructureScenario? scenario;

        public string LastReportPath
        {
            get;
            private set;
        } = "";

        public MissionState State =>
            scenario == null
                ? MissionState.Ready
                : scenario.State;

        public int ErrorCount =>
            scenario == null
                ? 0
                : scenario.ErrorCount;

        public int HintsUsed =>
            scenario == null
                ? 0
                : scenario.HintsUsed;

        public int Score =>
            scenario == null
                ? 0
                : scenario.Score;

        public bool IsFinished =>
            scenario != null && scenario.IsFinished;

        // Accès direct au moteur ; null avant Demarrer().
        public InfrastructureScenario? Scenario => scenario;

        private void Start()
        {
            if (startOnPlay)
                Demarrer();
        }

        public void Demarrer()
        {
            Unsubscribe();

            scenario = new InfrastructureScenario(failedServerId);

            LastReportPath = "";

            scenario.OnMessage += HandleMessage;
            scenario.OnStateChanged += HandleStateChanged;
            scenario.OnFinished += HandleFinished;

            scenario.Start();
        }

        public void Diagnostiquer(string serverId)
        {
            if (scenario == null)
                return;

            scenario.Diagnose(serverId);
        }

        public void Restaurer()
        {
            if (scenario == null)
                return;

            scenario.Recover();
        }

        public void Conseil()
        {
            if (scenario == null)
                return;

            InfrastructureHint hint = scenario.RequestHint();

            onHint.Invoke(hint.Message);
        }

        public IReadOnlyList<ServerNode> GetServers()
        {
            if (scenario == null)
                return Array.Empty<ServerNode>();

            return scenario.GetServers();
        }

        private void HandleMessage(string message)
        {
            Debug.Log(message);

            onMessage.Invoke(message);
        }

        private void HandleStateChanged()
        {
            onStateChanged.Invoke();
        }

        private void HandleFinished(
            InfrastructureReport report)
        {
            string json =
                JsonUtility.ToJson(report, true);

            string path = Path.Combine(
                Application.persistentDataPath,
                $"infra-result-{report.sessionId}.json"
            );

            try
            {
                File.WriteAllText(path, json);

                LastReportPath = path;

                Debug.Log(
                    $"Report exported: {path}"
                );
            }
            catch (IOException exception)
            {
                Debug.LogError(exception.Message);
            }
            catch (UnauthorizedAccessException exception)
            {
                Debug.LogError(exception.Message);
            }

            onFinished.Invoke(report.result);
        }

        private void Unsubscribe()
        {
            if (scenario == null)
                return;

            scenario.OnMessage -= HandleMessage;
            scenario.OnStateChanged -= HandleStateChanged;
            scenario.OnFinished -= HandleFinished;
        }

        private void OnDestroy()
        {
            Unsubscribe();
        }
    }
}
