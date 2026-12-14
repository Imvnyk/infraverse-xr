using System.Collections.Generic;
using System.Text;
using InfraVerseXR.Core;
using InfraVerseXR.Cyber;
using InfraVerseXR.Missions;
using InfraVerseXR.Unity;
using UnityEngine;

namespace InfraVerseXR.Gameplay
{
    // Le technicien agit dans le monde : il marche jusqu'à un serveur, les instructions de maintenance
    // s'affichent au-dessus de ce serveur, et les touches déclenchent les actions du moteur.
    //   Scénario 2 (ransomware) : F signaler · I isoler · R restaurer · C reconnecter · P protéger (près de BACKUP)
    //   Scénario 1 (panne)      : F diagnostiquer · R restaurer l'infrastructure
    //   Partout : H conseil · V vérifier (scénario 2) · G rejouer le scénario de la zone
    public class TechnicianInteraction : MonoBehaviour
    {
        public TechnicianAvatar? avatar;
        public CyberScenarioBehaviour? cyber;
        public InfrastructureScenarioBehaviour? infrastructure;

        [Tooltip("Distance (m) à laquelle un serveur devient « à portée ».")]
        public float interactRange = 2.4f;

        [Tooltip("Z qui sépare la zone du scénario 1 de celle du scénario 2.")]
        public float infraZoneZ = 3f;

        [Tooltip("Vrai si la zone du scénario 1 est avant infraZoneZ (mission 1 à l'entrée), faux si elle est après.")]
        public bool infraInFront = false;

        private class Target
        {
            public Transform root = null!;
            public string id = "";
            public bool isCyber;
            public GameObject panel = null!;
            public TextMesh text = null!;
        }

        private readonly List<Target> targets = new List<Target>();
        private Target? nearest;
        private string lastMessage = "";
        private float lastMessageTime = -10f;
        private Material? panelMaterial;
        private Material? panelTextMaterial;

        private void Start()
        {
            if (avatar == null) avatar = FindAnyObjectByType<TechnicianAvatar>();
            if (cyber == null) cyber = FindAnyObjectByType<CyberScenarioBehaviour>();
            if (infrastructure == null) infrastructure = FindAnyObjectByType<InfrastructureScenarioBehaviour>();

            foreach (CyberServerVisual v in FindObjectsByType<CyberServerVisual>())
                targets.Add(MakeTarget(v.transform, v.ServerId, true));
            foreach (InfrastructureServerVisual v in FindObjectsByType<InfrastructureServerVisual>())
                targets.Add(MakeTarget(v.transform, v.ServerId, false));

            if (cyber != null)
            {
                cyber.onMessage.AddListener(Show);
                cyber.onHint.AddListener(h => Show("Conseil : " + h));
            }
            if (infrastructure != null)
            {
                infrastructure.onMessage.AddListener(Show);
                infrastructure.onHint.AddListener(h => Show("Conseil : " + h));
            }
        }

        private void Update()
        {
            if (avatar == null) return;

            nearest = FindNearest();
            Camera? cam = Camera.main;
            foreach (Target t in targets)
            {
                bool show = t == nearest;
                if (t.panel.activeSelf != show) t.panel.SetActive(show);
                if (!show) continue;
                // Le maillage du texte n'est reconstruit que si le contenu change (pas à chaque image).
                string content = t.isCyber ? CyberPanel(t.id) : InfraPanel(t.id);
                if (t.text.text != content) t.text.text = content;
                if (cam != null)
                {
                    // À côté du serveur (côté droit de l'écran), à hauteur des yeux, toujours face à la caméra.
                    Vector3 right = cam.transform.right;
                    right.y = 0f;
                    bool firstPerson = avatar.cameraRig != null && avatar.cameraRig.mode == CameraMode.FirstPerson;
                    if (firstPerson)
                    {
                        // 1re personne : panneau dans le champ de vision, à droite du serveur qu'on regarde.
                        Transform c = cam.transform;
                        t.panel.transform.position = c.position + c.forward * 1.6f + c.right * 0.62f - c.up * 0.08f;
                        t.panel.transform.localScale = Vector3.one * 0.22f;
                        t.panel.transform.rotation = c.rotation;
                    }
                    else
                    {
                        // 3e personne / vues larges : au-dessus et à droite du serveur, rapproché de la caméra
                        // (même place et même taille à l'écran) pour qu'aucun serveur ne passe devant.
                        Vector3 wanted = t.root.position + right.normalized * 3.3f + Vector3.up * 2.7f;
                        Vector3 toPanel = wanted - cam.transform.position;
                        float dist = toPanel.magnitude;
                        float near = Mathf.Min(dist, 3f);
                        t.panel.transform.position = cam.transform.position + toPanel / dist * near;
                        t.panel.transform.localScale = Vector3.one * (0.72f * near / dist);
                        t.panel.transform.rotation = cam.transform.rotation;
                    }
                }
            }

            if (!avatar.IsBusy) HandleKeys();
        }

        // ---------------------------------------------------------------- Actions

        private void HandleKeys()
        {
            float z = avatar!.transform.position.z;
            bool inInfraZone = infraInFront ? z < infraZoneZ : z > infraZoneZ;

            if (GameInput.Pressed(GameKey.Hint))
            {
                if (inInfraZone) infrastructure?.Conseil(); else cyber?.Conseil();
                return;
            }
            if (GameInput.Pressed(GameKey.Restart))
            {
                if (inInfraZone) infrastructure?.Demarrer(); else cyber?.Demarrer();
                Show(inInfraZone ? "Scénario 1 relancé." : "Scénario 2 relancé.");
                return;
            }
            if (GameInput.Pressed(GameKey.Verify) && cyber != null)
            {
                cyber.Verifier();
                return;
            }

            Target? t = nearest;
            if (t == null)
            {
                if (AnyActionKey()) Show("Approche-toi d'un serveur pour agir.");
                return;
            }

            if (t.isCyber && cyber != null)
            {
                CyberScenarioBehaviour c = cyber;
                string id = t.id;
                if (GameInput.Pressed(GameKey.Flag)) Act(t, () => c.Signaler(id));
                else if (GameInput.Pressed(GameKey.Isolate)) Act(t, () => c.Isoler(id));
                else if (GameInput.Pressed(GameKey.Restore)) Act(t, () => c.Restaurer(id));
                else if (GameInput.Pressed(GameKey.Reconnect)) Act(t, () => c.Reconnecter(id));
                else if (GameInput.Pressed(GameKey.Protect))
                {
                    if (id == BackupRecovery.BackupId) Act(t, c.ProtegerSauvegarde);
                    else Show("La sauvegarde se protège depuis le serveur BACKUP.");
                }
            }
            else if (!t.isCyber && infrastructure != null)
            {
                InfrastructureScenarioBehaviour infra = infrastructure;
                string id = t.id;
                if (GameInput.Pressed(GameKey.Flag)) Act(t, () => infra.Diagnostiquer(id));
                else if (GameInput.Pressed(GameKey.Restore)) Act(t, infra.Restaurer);
                else if (GameInput.Pressed(GameKey.Isolate) || GameInput.Pressed(GameKey.Reconnect) || GameInput.Pressed(GameKey.Protect))
                    Show("Scénario 1 : seulement [F] diagnostiquer et [R] restaurer.");
            }
        }

        // Le technicien se tourne vers le serveur, « tape » dessus, puis l'action part vers le moteur.
        private void Act(Target t, System.Action action)
        {
            avatar!.Work(t.root.position, action);
        }

        private static bool AnyActionKey() =>
            GameInput.Pressed(GameKey.Flag) || GameInput.Pressed(GameKey.Isolate) || GameInput.Pressed(GameKey.Restore)
            || GameInput.Pressed(GameKey.Reconnect) || GameInput.Pressed(GameKey.Protect);

        private Target? FindNearest()
        {
            Target? best = null;
            float bestDist = interactRange;
            Vector3 p = avatar!.transform.position;
            foreach (Target t in targets)
            {
                Vector3 d = t.root.position - p;
                d.y = 0f;
                float dist = d.magnitude - 0.6f;   // depuis le bord du serveur, pas son centre
                if (dist < bestDist)
                {
                    bestDist = dist;
                    best = t;
                }
            }
            return best;
        }

        // ---------------------------------------------------------------- Panneaux

        private string CyberPanel(string id)
        {
            var sb = new StringBuilder();
            CyberSnapshot? snap = cyber != null ? cyber.Snapshot : null;
            ServerSnapshot? s = null;
            if (snap != null) foreach (ServerSnapshot x in snap.Servers) if (x.Id == id) s = x;

            sb.Append("<b>").Append(id).Append("</b>  <size=40>scénario 2</size>\n");
            if (s != null)
            {
                sb.Append("<color=").Append(SecurityColor(s.Security)).Append(">").Append(Fr(s.Security)).Append("</color>")
                  .Append(" · ").Append(s.State).Append(" · ").Append(s.IsConnected ? "connecté" : "<color=#ff8080>isolé</color>").Append('\n');
            }
            sb.Append("[F] Signaler    [I] Isoler\n[R] Restaurer   [C] Reconnecter\n");
            if (id == BackupRecovery.BackupId && snap != null)
                sb.Append("[P] Protéger sauvegarde (").Append(snap.Backup).Append(")\n");
            if (s != null)
            {
                string tip = CyberTip(s, snap!);
                if (tip.Length > 0) sb.Append("<color=#ffe066>").Append(tip).Append("</color>\n");
            }
            sb.Append("<size=40>[V] Vérifier · [H] Conseil · [G] Rejouer</size>");
            return sb.ToString();
        }

        private string InfraPanel(string id)
        {
            var sb = new StringBuilder();
            ServerNode? node = null;
            if (infrastructure != null) foreach (ServerNode n in infrastructure.GetServers()) if (n.Id == id) node = n;

            sb.Append("<b>").Append(id).Append("</b>  <size=40>scénario 1</size>\n");
            if (node != null)
                sb.Append("<color=").Append(StateColor(node.State)).Append(">").Append(node.State).Append("</color>\n");
            sb.Append("[F] Diagnostiquer ce serveur\n[R] Restaurer l'infrastructure\n");
            if (infrastructure != null)
            {
                MissionState m = infrastructure.State;
                string tip = m == MissionState.Recovering ? "Cause trouvée : restaure."
                    : m == MissionState.Completed ? "Mission terminée — note " + infrastructure.Score + "/100."
                    : node != null && node.State == ServerState.Degraded ? "Dégradé (dépendance en panne)."
                    : node != null && node.State == ServerState.Offline ? "Hors service : cause probable."
                    : "";
                if (tip.Length > 0) sb.Append("<color=#ffe066>").Append(tip).Append("</color>\n");
            }
            sb.Append("<size=40>[H] Conseil · [G] Rejouer</size>");
            return sb.ToString();
        }

        // Indication liée à l'état du serveur (pas la solution complète : pour ça, il y a [H]).
        private static string CyberTip(ServerSnapshot s, CyberSnapshot snap)
        {
            bool infected = s.Security == SecurityState.Compromised || s.Security == SecurityState.Encrypted;
            if (infected && s.IsConnected) return "Infecté et encore branché !";
            if (infected) return "Isolé, encore infecté.";
            if (!s.IsConnected && s.Id != BackupRecovery.BackupId) return "Sain mais isolé.";
            if (s.Id == BackupRecovery.BackupId && snap.Backup == BackupState.Exposed) return "Sauvegarde exposée.";
            return "";
        }

        private static string Fr(SecurityState s) =>
            s == SecurityState.Encrypted ? "Chiffré" : s == SecurityState.Compromised ? "Compromis"
            : s == SecurityState.Restored ? "Restauré" : "Sain";

        private static string SecurityColor(SecurityState s) =>
            s == SecurityState.Encrypted ? "#ff4040" : s == SecurityState.Compromised ? "#ffa030" : "#60ff80";

        private static string StateColor(ServerState s) =>
            s == ServerState.Offline ? "#ff4040" : s == ServerState.Degraded ? "#ffe040" : "#60ff80";

        private Target MakeTarget(Transform root, string id, bool isCyber)
        {
            if (panelMaterial == null)
            {
                Shader? sh = Shader.Find("Unlit/Color");
                panelMaterial = new Material(sh != null ? sh : Shader.Find("Standard"));
                panelMaterial.color = new Color(0.03f, 0.06f, 0.10f);
                panelMaterial.renderQueue = 3100;   // après les étiquettes du décor : elles ne passent plus par-dessus
            }

            // Pas d'enfant du serveur : son échelle non uniforme déformerait le panneau en tournant.
            var panel = new GameObject("Instructions_" + id);
            panel.transform.position = root.position + new Vector3(0f, 2.85f, -0.3f);

            GameObject bg = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(bg.GetComponent<Collider>());
            bg.transform.SetParent(panel.transform, false);
            bg.transform.localScale = new Vector3(3.7f, 2.2f, 1f);
            bg.GetComponent<Renderer>().sharedMaterial = panelMaterial;

            var textGo = new GameObject("Texte");
            textGo.transform.SetParent(panel.transform, false);
            textGo.transform.localPosition = new Vector3(-1.75f, 1.0f, -0.01f);
            TextMesh tm = textGo.AddComponent<TextMesh>();
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            tm.font = font;
            tm.fontSize = 56;
            tm.characterSize = 0.036f;
            tm.anchor = TextAnchor.UpperLeft;
            tm.alignment = TextAlignment.Left;
            tm.richText = true;
            tm.color = Color.white;
            if (panelTextMaterial == null)
            {
                panelTextMaterial = new Material(font.material);
                panelTextMaterial.renderQueue = 3101;   // au-dessus du fond du panneau
            }
            textGo.GetComponent<MeshRenderer>().sharedMaterial = panelTextMaterial;

            panel.SetActive(false);
            return new Target { root = root, id = id, isCyber = isCyber, panel = panel, text = tm };
        }

        // ---------------------------------------------------------------- Bandeau d'état

        private void Show(string message)
        {
            lastMessage = message;
            lastMessageTime = Time.time;
        }

        private GUIStyle? style;

        private void OnGUI()
        {
            if (style == null) style = new GUIStyle(GUI.skin.label) { richText = true, fontSize = 13, wordWrap = true };

            var sb = new StringBuilder();
            if (cyber != null && cyber.Snapshot != null)
            {
                sb.Append("<b>Mission 2 · Cybersécurité</b> : tick ").Append(cyber.Snapshot.Tick)
                  .Append(cyber.IsPaused ? " (pause)" : $" · prochain dans {cyber.SecondsToNextTick:F0} s")
                  .Append(" · erreurs ").Append(cyber.ErrorCount).Append(" · conseils ").Append(cyber.HintsUsed);
                if (cyber.Result != null) sb.Append($"\n   <b>{cyber.Result.Outcome}</b> — note {cyber.Score}/100 — {cyber.Result.Message}");
                sb.Append('\n');
            }
            if (infrastructure != null)
            {
                sb.Append("<b>Mission 1 · Panne</b> : ").Append(infrastructure.State)
                  .Append(" · erreurs ").Append(infrastructure.ErrorCount).Append(" · conseils ").Append(infrastructure.HintsUsed);
                if (infrastructure.IsFinished) sb.Append(" — note ").Append(infrastructure.Score).Append("/100");
                sb.Append('\n');
            }
            if (Time.time - lastMessageTime < 8f) sb.Append("<color=#ffe066>").Append(lastMessage).Append("</color>\n");

            GUI.Box(new Rect(8, 8, 520, 74), GUIContent.none);
            GUI.Label(new Rect(14, 10, 510, 72), sb.ToString(), style);

            GUI.Label(new Rect(10, Screen.height - 46, Screen.width - 20, 40),
                "<size=12>ZQSD / WASD : marcher · Espace : sauter · Maj : courir · Souris : regarder · Molette : zoom · " +
                "Tab ou 1-4 : caméra · Échap : libérer la souris · F1 : panneau de test</size>", style);
        }
    }
}
