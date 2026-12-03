using System;
using System.IO;
using InfraVerseXR.Cyber;
using UnityEngine;
using UnityEngine.Events;

namespace InfraVerseXR.Unity
{
    // Événements Unity typés : M4 les branche dans l'Inspector, sans toucher au moteur.
    [Serializable] public class CyberEventUnityEvent : UnityEvent<CyberEvent> { }
    [Serializable] public class StringUnityEvent : UnityEvent<string> { }
    [Serializable] public class CyberResultUnityEvent : UnityEvent<CyberResult> { }

    // LE PONT entre Unity et le moteur cyber (C# pur).
    // - crée le moteur et fait avancer le temps : un Tick() toutes les tickSeconds ;
    // - donne aux boutons de M4 des méthodes simples (un seul paramètre string) ;
    // - transmet les événements du moteur en UnityEvent ;
    // - à la fin, écrit le rapport JSON que la scène RA lit.
    public class CyberScenarioBehaviour : MonoBehaviour
    {
        [Header("Temps")]
        [Tooltip("Durée réelle d'un tick, en secondes.")]
        [SerializeField] private float tickSeconds = 5f;

        [Tooltip("Démarrer la mission dès le lancement de la scène.")]
        [SerializeField] private bool startOnPlay = true;

        [Header("Rapport JSON")]
        [Tooltip("Fichier écrit à la fin, dans Application.persistentDataPath.")]
        [SerializeField] private string reportFileName = "cyber-result.json";

        [Header("Événements pour M4")]
        [Tooltip("Chaque événement du moteur (alerte, compromission, action, erreur, fin).")]
        public CyberEventUnityEvent onCyberEvent = new CyberEventUnityEvent();

        [Tooltip("Le même événement, en texte prêt à afficher : \"[t6] message\".")]
        public StringUnityEvent onMessage = new StringUnityEvent();

        [Tooltip("Après chaque tick et chaque action : relire Snapshot pour rafraîchir l'affichage.")]
        public UnityEvent onStateChanged = new UnityEvent();

        [Tooltip("Fin de la mission (Succès, Succès partiel ou Échec). Le JSON est déjà écrit.")]
        public CyberResultUnityEvent onFinished = new CyberResultUnityEvent();

        private CyberScenario? scenario;
        private float timer;
        private bool running;

        // Lecture pour l'affichage de M4.
        public CyberSnapshot? Snapshot => scenario?.GetSnapshot();
        public CyberResult? Result => scenario?.Result;
        public int ErrorCount => scenario != null ? scenario.ErrorCount : 0;
        public bool IsRunning => running;
        public string LastReportPath { get; private set; } = "";

        private void Start()
        {
            if (startOnPlay)
            {
                Demarrer();
            }
        }

        // Le temps de Unity fait avancer le moteur : un tick toutes les tickSeconds.
        private void Update()
        {
            if (!running || scenario == null)
            {
                return;
            }

            timer += Time.deltaTime;
            if (timer < tickSeconds)
            {
                return;
            }

            timer -= tickSeconds;
            scenario.Tick();
            AfterChange();
        }

        private void OnDestroy()
        {
            if (scenario != null)
            {
                scenario.EventRaised -= ForwardEvent;
            }
        }

        // ---------- Méthodes pour les boutons de M4 ----------

        public void Demarrer()
        {
            if (scenario != null)
            {
                scenario.EventRaised -= ForwardEvent;
            }

            scenario = CyberScenario.CreateDefault();
            scenario.EventRaised += ForwardEvent;

            timer = 0f;
            running = true;
            LastReportPath = "";

            scenario.Start();
            AfterChange();
        }

        public void Signaler(string serverId) => Do(s => s.FlagCompromised(serverId));

        public void Isoler(string serverId) => Do(s => s.Isolate(serverId));

        public void Reconnecter(string serverId) => Do(s => s.Reconnect(serverId));

        public void Restaurer(string serverId) => Do(s => s.Restore(serverId));

        public void ProtegerSauvegarde() => Do(s => s.ProtectBackup());

        // Bouton « Vérifier » : le moteur décide du résultat, puis le JSON est écrit.
        public void Verifier()
        {
            if (scenario == null || !running)
            {
                return;
            }

            scenario.Verify();
            AfterChange();
        }

        // ---------- Interne ----------

        // Le résultat d'une action arrive aussi en événement (Isolate, Refused, Error…) :
        // M4 n'a donc qu'un seul endroit à écouter, onCyberEvent / onMessage.
        private void Do(Func<CyberScenario, ActionResult> action)
        {
            if (scenario == null || !running)
            {
                return;
            }

            action(scenario);
            AfterChange();
        }

        private void ForwardEvent(CyberEvent e)
        {
            onCyberEvent.Invoke(e);
            onMessage.Invoke(e.ToString());
        }

        // Après chaque tick ou action : prévenir M4, et finir proprement si la mission est terminée.
        private void AfterChange()
        {
            onStateChanged.Invoke();

            if (scenario == null || !scenario.IsFinished || !running)
            {
                return;
            }

            running = false;
            LastReportPath = WriteReport(scenario.BuildReport());
            onFinished.Invoke(scenario.Result!);
        }

        // JsonUtility : champs publics + [Serializable], c'est pourquoi CyberReport est écrit ainsi.
        private string WriteReport(CyberReport report)
        {
            string path = Path.Combine(Application.persistentDataPath, reportFileName);
            File.WriteAllText(path, JsonUtility.ToJson(report, true));
            Debug.Log($"[Cyber] Rapport écrit : {path}");
            return path;
        }
    }
}
