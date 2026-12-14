using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace InfraVerseXR.Gameplay
{
    // Interface narrative, construite par code (aucun prefab à préparer) :
    //   - fenêtre de dialogue en bas : portrait animé du personnage, nom, titre, texte qui s'écrit, boutons
    //   - bannière de mission au centre (« MISSION 1 · PANNE INFORMATIQUE »)
    //   - objectif en cours en haut à droite
    //   - fondu au noir pour les transitions
    // Pendant un dialogue ou un fondu, GameInput.Blocked = vrai : le joueur ne bouge plus et la souris est libre.
    public class DialogueUI : MonoBehaviour
    {
        [Tooltip("Caméra qui filme le visage du personnage (portrait). Facultatif.")]
        public Camera? portraitCamera;

        [Tooltip("Lettres affichées par seconde.")]
        public float charsPerSecond = 60f;

        /// <summary>Vrai pendant que le texte s'écrit (le personnage « parle »).</summary>
        public bool IsSpeaking { get; private set; }

        /// <summary>Index du bouton choisi dans le dernier dialogue.</summary>
        public int LastChoice { get; private set; }

        private static readonly Color Cyan = new Color(0.35f, 0.85f, 1f);
        private static readonly Color Panel = new Color(0.03f, 0.06f, 0.1f, 0.94f);

        private Font font = null!;
        private CanvasGroup dialogueGroup = null!;
        private RectTransform dialogueRect = null!;
        private Text speakerText = null!, titleText = null!, bodyText = null!, hintText = null!;
        private RectTransform buttonRow = null!;
        private readonly List<GameObject> buttons = new List<GameObject>();
        private RawImage portrait = null!;
        private Image fade = null!;
        private CanvasGroup bannerGroup = null!;
        private Text bannerTop = null!, bannerBottom = null!;
        private CanvasGroup objectiveGroup = null!;
        private Text objectiveText = null!;
        private RenderTexture? portraitTexture;

        private int blockers;
        private int pendingChoice = -1;
        private bool skipTyping;

        private void Awake()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            EnsureEventSystem();
            BuildCanvas();
        }

        private void OnDestroy()
        {
            if (portraitTexture != null) portraitTexture.Release();
        }

        // ================================================================ API

        /// <summary>Affiche une fenêtre de dialogue et attend un clic sur l'un des boutons (Entrée = premier bouton).</summary>
        public IEnumerator Show(string speaker, string title, string body, params string[] choices)
        {
            Block(true);
            speakerText.text = speaker;
            titleText.text = title;
            bodyText.text = "";
            hintText.text = "";
            BuildButtons(choices.Length == 0 ? new[] { "Suivant" } : choices);
            SetButtonsVisible(false);
            if (portraitCamera != null) portraitCamera.enabled = true;

            // Apparition : fondu + léger glissement vers le haut.
            dialogueGroup.gameObject.SetActive(true);
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.25f)
            {
                dialogueGroup.alpha = t;
                dialogueRect.anchoredPosition = new Vector2(0f, 40f + 20f * (1f - t));
                yield return null;
            }
            dialogueGroup.alpha = 1f;
            dialogueRect.anchoredPosition = new Vector2(0f, 40f);

            // Machine à écrire (un clic ou Entrée affiche tout le texte d'un coup).
            IsSpeaking = true;
            skipTyping = false;
            float shown = 0f;
            while (shown < body.Length && !skipTyping)
            {
                shown += Time.unscaledDeltaTime * charsPerSecond;
                bodyText.text = body.Substring(0, Mathf.Min(body.Length, (int)shown));
                if (GameInput.SubmitPressed() || GameInput.ClickPressed()) skipTyping = true;
                yield return null;
            }
            bodyText.text = body;
            IsSpeaking = false;
            SetButtonsVisible(true);
            hintText.text = "[Entrée] pour continuer";
            yield return null;

            pendingChoice = -1;
            while (pendingChoice < 0)
            {
                if (GameInput.SubmitPressed()) pendingChoice = 0;
                yield return null;
            }
            LastChoice = pendingChoice;

            for (float t = 1f; t > 0f; t -= Time.unscaledDeltaTime / 0.18f)
            {
                dialogueGroup.alpha = t;
                yield return null;
            }
            dialogueGroup.alpha = 0f;
            dialogueGroup.gameObject.SetActive(false);
            if (portraitCamera != null) portraitCamera.enabled = false;
            Block(false);
        }

        /// <summary>Grand titre de mission au centre de l'écran.</summary>
        public IEnumerator Banner(string top, string bottom, float hold = 2.2f)
        {
            bannerTop.text = top;
            bannerBottom.text = bottom;
            bannerGroup.gameObject.SetActive(true);
            yield return FadeGroup(bannerGroup, 0f, 1f, 0.5f);
            yield return new WaitForSecondsRealtime(hold);
            yield return FadeGroup(bannerGroup, 1f, 0f, 0.6f);
            bannerGroup.gameObject.SetActive(false);
        }

        /// <summary>Fondu de l'écran (0 = transparent, 1 = noir).</summary>
        public IEnumerator Fade(float from, float to, float seconds)
        {
            Block(true);
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / Mathf.Max(0.01f, seconds))
            {
                SetFade(Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t)));
                yield return null;
            }
            SetFade(to);
            Block(false);
        }

        public void SetFade(float alpha)
        {
            fade.color = new Color(0f, 0f, 0f, alpha);
            fade.raycastTarget = alpha > 0.01f;
        }

        /// <summary>Objectif en cours (vide = masqué).</summary>
        public void SetObjective(string text)
        {
            objectiveText.text = text;
            objectiveGroup.gameObject.SetActive(!string.IsNullOrEmpty(text));
            if (!string.IsNullOrEmpty(text)) StartCoroutine(FadeGroup(objectiveGroup, 0f, 1f, 0.4f));
        }

        // ================================================================ Construction

        private void Block(bool on)
        {
            blockers = Mathf.Max(0, blockers + (on ? 1 : -1));
            GameInput.Blocked = blockers > 0;
        }

        private static void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null) return;
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            es.AddComponent<StandaloneInputModule>();
#endif
        }

        private void BuildCanvas()
        {
            var canvasGo = new GameObject("InterfaceNarrative");
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();
            RectTransform root = canvasGo.GetComponent<RectTransform>();

            BuildObjective(root);
            BuildBanner(root);
            BuildDialogue(root);

            // Fondu au noir, au-dessus de tout.
            fade = NewImage(root, "Fondu", Color.clear);
            Stretch(fade.rectTransform);
            fade.raycastTarget = false;
        }

        private void BuildDialogue(RectTransform root)
        {
            var group = NewRect(root, "Dialogue");
            dialogueRect = group;
            group.anchorMin = group.anchorMax = new Vector2(0.5f, 0f);
            group.pivot = new Vector2(0.5f, 0f);
            group.sizeDelta = new Vector2(1280f, 410f);
            group.anchoredPosition = new Vector2(0f, 40f);
            dialogueGroup = group.gameObject.AddComponent<CanvasGroup>();

            Image bg = NewImage(group, "Fond", Panel);
            Stretch(bg.rectTransform);
            var outline = bg.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(Cyan.r, Cyan.g, Cyan.b, 0.8f);
            outline.effectDistance = new Vector2(2f, -2f);
            Image accent = NewImage(group, "Accent", Cyan);
            Place(accent.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(1280f, 4f), Vector2.zero);

            // Portrait (rendu en direct du visage du personnage).
            Image frame = NewImage(group, "CadrePortrait", new Color(0.08f, 0.14f, 0.2f));
            Place(frame.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(290f, 290f), new Vector2(34f, 10f));
            frame.gameObject.AddComponent<Outline>().effectColor = Cyan;
            var portraitGo = new GameObject("Portrait", typeof(RectTransform), typeof(RawImage));
            portraitGo.transform.SetParent(frame.transform, false);
            portrait = portraitGo.GetComponent<RawImage>();
            Stretch(portrait.rectTransform, 6f);
            if (portraitCamera != null)
            {
                portraitTexture = new RenderTexture(512, 512, 16);
                portraitCamera.targetTexture = portraitTexture;
                portraitCamera.enabled = false;
                portrait.texture = portraitTexture;
            }
            else
            {
                portrait.color = new Color(0.1f, 0.2f, 0.3f);
            }

            speakerText = NewText(group, "Nom", 28, FontStyle.Bold, Cyan, TextAnchor.UpperLeft);
            Place(speakerText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(-380f, 40f), new Vector2(350f, -24f));
            titleText = NewText(group, "Titre", 22, FontStyle.Italic, new Color(1f, 0.75f, 0.35f), TextAnchor.UpperLeft);
            Place(titleText.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(-380f, 32f), new Vector2(350f, -62f));
            Image line = NewImage(group, "Separateur", new Color(Cyan.r, Cyan.g, Cyan.b, 0.35f));
            Place(line.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(-384f, 2f), new Vector2(350f, -98f));
            bodyText = NewText(group, "Texte", 21, FontStyle.Normal, new Color(0.92f, 0.95f, 1f), TextAnchor.UpperLeft);
            bodyText.lineSpacing = 1.15f;
            Place(bodyText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(-380f, -200f), new Vector2(350f, -110f));

            buttonRow = NewRect(group, "Boutons");
            Place(buttonRow, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(700f, 56f), new Vector2(-30f, 22f));
            var layout = buttonRow.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleRight;
            layout.spacing = 16f;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;

            hintText = NewText(group, "Aide", 16, FontStyle.Normal, new Color(0.6f, 0.7f, 0.8f), TextAnchor.LowerLeft);
            Place(hintText.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(260f, 24f), new Vector2(354f, 30f));

            group.gameObject.SetActive(false);
        }

        private void BuildBanner(RectTransform root)
        {
            var group = NewRect(root, "Banniere");
            group.anchorMin = group.anchorMax = new Vector2(0.5f, 0.62f);
            group.sizeDelta = new Vector2(1400f, 220f);
            bannerGroup = group.gameObject.AddComponent<CanvasGroup>();
            Image bg = NewImage(group, "Fond", new Color(0f, 0f, 0f, 0.55f));
            Stretch(bg.rectTransform);
            Image l1 = NewImage(group, "Ligne1", Cyan);
            Place(l1.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(900f, 3f), new Vector2(0f, -10f));
            Image l2 = NewImage(group, "Ligne2", Cyan);
            Place(l2.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(900f, 3f), new Vector2(0f, 10f));
            bannerTop = NewText(group, "Haut", 30, FontStyle.Bold, Cyan, TextAnchor.MiddleCenter);
            Place(bannerTop.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 50f), new Vector2(0f, 45f));
            bannerBottom = NewText(group, "Bas", 64, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            Place(bannerBottom.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 90f), new Vector2(0f, -25f));
            group.gameObject.SetActive(false);
        }

        private void BuildObjective(RectTransform root)
        {
            var group = NewRect(root, "Objectif");
            Place(group, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(480f, 96f), new Vector2(-20f, -20f));
            objectiveGroup = group.gameObject.AddComponent<CanvasGroup>();
            Image bg = NewImage(group, "Fond", new Color(0.03f, 0.06f, 0.1f, 0.8f));
            Stretch(bg.rectTransform);
            Image bar = NewImage(group, "Barre", new Color(1f, 0.55f, 0.1f));
            Place(bar.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(5f, 0f), Vector2.zero);
            Text head = NewText(group, "Entete", 16, FontStyle.Bold, new Color(1f, 0.6f, 0.15f), TextAnchor.UpperLeft);
            head.text = "OBJECTIF";
            Place(head.rectTransform, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(-30f, 22f), new Vector2(18f, -8f));
            objectiveText = NewText(group, "Texte", 19, FontStyle.Normal, Color.white, TextAnchor.UpperLeft);
            Place(objectiveText.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(-30f, -36f), new Vector2(18f, -32f));
            group.gameObject.SetActive(false);
        }

        private void BuildButtons(string[] choices)
        {
            foreach (GameObject b in buttons) Destroy(b);
            buttons.Clear();
            for (int i = 0; i < choices.Length; i++)
            {
                int index = i;
                bool primary = i == 0;
                Image img = NewImage(buttonRow, "Bouton_" + choices[i], primary ? new Color(0.08f, 0.5f, 0.7f) : new Color(0.15f, 0.2f, 0.27f));
                img.rectTransform.sizeDelta = new Vector2(Mathf.Max(200f, 22f * choices[i].Length), 56f);
                img.gameObject.AddComponent<Outline>().effectColor = primary ? Cyan : new Color(0.5f, 0.6f, 0.7f);
                var button = img.gameObject.AddComponent<Button>();
                ColorBlock colors = button.colors;
                colors.highlightedColor = new Color(1.25f, 1.25f, 1.25f);
                colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
                button.colors = colors;
                button.onClick.AddListener(() => pendingChoice = index);
                Text label = NewText(img.rectTransform, "Texte", 22, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
                label.text = choices[i] + (primary ? "  ›" : "");
                Stretch(label.rectTransform);
                buttons.Add(img.gameObject);
            }
        }

        private void SetButtonsVisible(bool visible)
        {
            foreach (GameObject b in buttons) b.SetActive(visible);
        }

        private static IEnumerator FadeGroup(CanvasGroup g, float from, float to, float seconds)
        {
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / seconds)
            {
                g.alpha = Mathf.Lerp(from, to, t);
                yield return null;
            }
            g.alpha = to;
        }

        // ================================================================ Petites aides uGUI

        private static RectTransform NewRect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return go.GetComponent<RectTransform>();
        }

        private static Image NewImage(Transform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            Image img = go.GetComponent<Image>();
            img.color = color;
            return img;
        }

        private Text NewText(Transform parent, string name, int size, FontStyle style, Color color, TextAnchor anchor)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            Text t = go.GetComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.fontStyle = style;
            t.color = color;
            t.alignment = anchor;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        private static void Stretch(RectTransform r, float inset = 0f)
        {
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = new Vector2(inset, inset);
            r.offsetMax = new Vector2(-inset, -inset);
        }

        private static void Place(RectTransform r, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 size, Vector2 pos)
        {
            r.anchorMin = anchorMin;
            r.anchorMax = anchorMax;
            r.pivot = pivot;
            r.sizeDelta = size;
            r.anchoredPosition = pos;
        }
    }
}
