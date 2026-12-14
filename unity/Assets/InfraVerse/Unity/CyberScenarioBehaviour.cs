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

        [Tooltip("Réponse au bouton « Conseil » : la prochaine bonne action, en texte.")]
        public StringUnityEvent onHint = new StringUnityEvent();

        private CyberScenario? scenario;
        private float timer;
        private bool running;
        private bool paused;

        // Lecture pour l'affichage de M4.
        public CyberSnapshot? Snapshot => scenario?.GetSnapshot();
        public CyberResult? Result => scenario?.Result;
        public int ErrorCount => scenario != null ? scenario.ErrorCount : 0;
        public int HintsUsed => scenario != null ? scenario.HintsUsed : 0;
        public int Score => scenario != null ? scenario.Score : 0;
        public bool IsRunning => running;
        public bool IsPaused => paused;
        public float TickSeconds => tickSeconds;
        public float SecondsToNextTick => running && !paused ? Mathf.Max(0f, tickSeconds - timer) : 0f;
        public CyberHint? LastHint { get; private set; }
        public string LastReportPath { get; private set; } = "";

        // Accès direct au moteur (lecture des événements, du rapport…) ; null avant Demarrer().
        public CyberScenario? Scenario => scenario;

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
            if (!running || paused || scenario == null || tickSeconds <= 0f)
            {
                return;
            }

            timer += Time.deltaTime;

            // Au plus un tick par image : une image très lente ne fait pas sauter plusieurs étapes d'un coup.
            if (timer < tickSeconds)
            {
                return;
            }

            timer = Mathf.Min(timer - tickSeconds, tickSeconds);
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
            paused = false;
            LastHint = null;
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

        // Bouton « Conseil » : la prochaine bonne action (coûte 5 points dans la note).
        public void Conseil()
        {
            if (scenario == null || !running)
            {
                return;
            }

            LastHint = scenario.RequestHint();
            onHint.Invoke(LastHint.Message);
            AfterChange();
        }

        // Pause / reprise du temps de l'attaque (explications du formateur, présentation).
        public void Pause() => paused = true;

        public void Reprendre() => paused = false;

        public void BasculerPause() => paused = !paused;

        // Avance d'un tick tout de suite (démonstration, tests manuels).
        public void TickSuivant()
        {
            if (scenario == null || !running)
            {
                return;
            }

            timer = 0f;
            scenario.Tick();
            AfterChange();
        }

        // Change la durée d'un tick en cours de partie (ex. 2 s pour une démo rapide).
        public void SetTickSeconds(float seconds) => tickSeconds = Mathf.Max(0.1f, seconds);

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
        // En cas d'échec d'écriture (disque plein, droits), la mission se termine quand même : on journalise.
        private string WriteReport(CyberReport report)
        {
            string path = Path.Combine(Application.persistentDataPath, reportFileName);
            try
            {
                File.WriteAllText(path, JsonUtility.ToJson(report, true));
                Debug.Log($"[Cyber] Rapport écrit : {path}");
                return path;
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                Debug.LogError($"[Cyber] Rapport non écrit ({path}) : {exception.Message}");
                return "";
            }
        }
    }
}
