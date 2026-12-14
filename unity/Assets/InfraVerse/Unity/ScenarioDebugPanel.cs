using System.Collections.Generic;
using System.Text;
using InfraVerseXR.Core;
using InfraVerseXR.Cyber;
using InfraVerseXR.Missions;
using UnityEngine;

namespace InfraVerseXR.Unity
{
    // Panneau de test (IMGUI) : jouer les deux scénarios sans avoir encore construit l'interface.
    // Glisser ce script sur n'importe quel GameObject : il trouve tout seul les Behaviours présents.
    // F1 affiche / masque le panneau. À retirer (ou désactiver) dans la version finale.
    public class ScenarioDebugPanel : MonoBehaviour
    {
        [SerializeField] private CyberScenarioBehaviour? cyber = null;
        [SerializeField] private InfrastructureScenarioBehaviour? infrastructure = null;
        [SerializeField] private bool visible = true;
        [SerializeField] private KeyCode toggleKey = KeyCode.F1;
        [SerializeField] private int maxLogLines = 12;

        // Identifiant fixe de la fenêtre IMGUI (GetInstanceID est obsolète dans Unity 6.6).
        private const int WindowId = 0x1F5A;

        private static readonly string[] CyberIds = { "WEB", "API", "DB", "BACKUP" };

        private readonly List<string> log = new List<string>();
        private Rect window = new Rect(12, 12, 470, 560);
        private Vector2 scroll;

        private void Awake()
        {
            if (cyber == null) cyber = FindAnyObjectByType<CyberScenarioBehaviour>();
            if (infrastructure == null) infrastructure = FindAnyObjectByType<InfrastructureScenarioBehaviour>();
        }

        private void OnEnable()
        {
            if (cyber != null)
            {
                cyber.onMessage.AddListener(AddLine);
                cyber.onHint.AddListener(AddHint);
            }
            if (infrastructure != null)
            {
                infrastructure.onMessage.AddListener(AddLine);
            }
        }

        private void OnDisable()
        {
            if (cyber != null)
            {
                cyber.onMessage.RemoveListener(AddLine);
                cyber.onHint.RemoveListener(AddHint);
            }
            if (infrastructure != null)
            {
                infrastructure.onMessage.RemoveListener(AddLine);
            }
        }

        // Touche lue par les événements IMGUI : marche avec l'ancien et le nouvel Input System.
        private void OnGUI()
        {
            Event e = Event.current;
            if (e != null && e.type == EventType.KeyDown && e.keyCode == toggleKey)
            {
                visible = !visible;
                e.Use();
            }

            if (visible)
            {
                window = GUILayout.Window(WindowId, window, DrawWindow, "InfraVerse XR — test des scénarios (F1)");
            }
        }

        private void DrawWindow(int id)
        {
            if (cyber != null) DrawCyber(cyber);
            if (infrastructure != null) DrawInfrastructure(infrastructure);
            if (cyber == null && infrastructure == null)
            {
                GUILayout.Label("Aucun CyberScenarioBehaviour ni InfrastructureScenarioBehaviour dans la scène.");
            }

            GUILayout.Space(6);
            GUILayout.Label("<b>Journal</b>", RichLabel());
            scroll = GUILayout.BeginScrollView(scroll, GUILayout.Height(150));
            foreach (string line in log) GUILayout.Label(line, RichLabel());
            GUILayout.EndScrollView();

            GUI.DragWindow();
        }

        private void DrawCyber(CyberScenarioBehaviour c)
        {
            GUILayout.Label("<b>Scénario 2 — ransomware simulé</b>", RichLabel());
            CyberSnapshot? snap = c.Snapshot;
            if (snap != null)
            {
                var sb = new StringBuilder();
                sb.Append($"Tick {snap.Tick} · prochain dans {c.SecondsToNextTick:F0} s · erreurs {c.ErrorCount} · conseils {c.HintsUsed}");
                sb.Append(c.IsPaused ? " · <color=yellow>PAUSE</color>" : "");
                GUILayout.Label(sb.ToString(), RichLabel());

                foreach (ServerSnapshot s in snap.Servers)
                {
                    GUILayout.BeginHorizontal();
                    GUILayout.Label($"<color={Hex(s.Security)}>■</color> {s.Id,-6} {s.Security}/{s.State}{(s.IsConnected ? "" : " (isolé)")}",
                        RichLabel(), GUILayout.Width(230));
                    if (GUILayout.Button("Signaler")) c.Signaler(s.Id);
                    if (GUILayout.Button("Isoler")) c.Isoler(s.Id);
                    if (GUILayout.Button("Restaurer")) c.Restaurer(s.Id);
                    if (GUILayout.Button("Reco.")) c.Reconnecter(s.Id);
                    GUILayout.EndHorizontal();
                }
                GUILayout.Label($"Sauvegarde : {snap.Backup}");
            }

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Protéger sauvegarde")) c.ProtegerSauvegarde();
            if (GUILayout.Button("Conseil")) c.Conseil();
            if (GUILayout.Button("Vérifier")) c.Verifier();
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(c.IsPaused ? "Reprendre" : "Pause")) c.BasculerPause();
            if (GUILayout.Button("Tick suivant")) c.TickSuivant();
            if (GUILayout.Button("Rejouer")) c.Demarrer();
            GUILayout.EndHorizontal();

            if (c.Result != null)
            {
                GUILayout.Label($"<b>{c.Result.Outcome}</b> — note {c.Score}/100\n{c.Result.Message}", RichLabel());
                if (!string.IsNullOrEmpty(c.LastReportPath)) GUILayout.Label("JSON : " + c.LastReportPath);
            }
            GUILayout.Space(8);
        }

        private void DrawInfrastructure(InfrastructureScenarioBehaviour infra)
        {
            GUILayout.Label("<b>Scénario 1 — panne d'infrastructure</b>", RichLabel());
            GUILayout.Label($"État : {infra.State} · erreurs {infra.ErrorCount} · conseils {infra.HintsUsed}");

            foreach (ServerNode s in infra.GetServers())
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label($"{s.Id,-6} {s.State}", GUILayout.Width(230));
                if (GUILayout.Button("Diagnostiquer")) infra.Diagnostiquer(s.Id);
                GUILayout.EndHorizontal();
            }

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Restaurer")) infra.Restaurer();
            if (GUILayout.Button("Conseil")) infra.Conseil();
            if (GUILayout.Button("Rejouer")) infra.Demarrer();
            GUILayout.EndHorizontal();

            if (infra.IsFinished)
            {
                GUILayout.Label($"Terminé — note {infra.Score}/100");
                if (!string.IsNullOrEmpty(infra.LastReportPath)) GUILayout.Label("JSON : " + infra.LastReportPath);
            }
        }

        private void AddLine(string line)
        {
            log.Add(line);
            while (log.Count > maxLogLines) log.RemoveAt(0);
            scroll.y = float.MaxValue;
        }

        private void AddHint(string hint) => AddLine("<color=cyan>" + hint + "</color>");

        private static string Hex(SecurityState s) =>
            s == SecurityState.Encrypted ? "red" : s == SecurityState.Compromised ? "orange" : "lime";

        private static GUIStyle? richLabel;

        private static GUIStyle RichLabel()
        {
            if (richLabel == null)
            {
                richLabel = new GUIStyle(GUI.skin.label) { richText = true, wordWrap = true };
            }
            return richLabel;
        }
    }
}
