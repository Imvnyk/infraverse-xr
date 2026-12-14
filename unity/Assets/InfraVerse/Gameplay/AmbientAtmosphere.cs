using UnityEngine;

namespace InfraVerseXR.Gameplay
{
    // Ambiance « salle serveurs » façon Backrooms : bourdonnement grave des machines et du néon
    // (son généré par code, aucun fichier audio) + quelques dalles lumineuses qui grésillent.
    public class AmbientAtmosphere : MonoBehaviour
    {
        [Range(0f, 1f)] public float humVolume = 0.12f;
        public Light[] flickerLights = new Light[0];
        public Renderer[] flickerPanels = new Renderer[0];

        private float[] baseIntensity = new float[0];
        private float nextFlicker;
        private float flickerEnd;
        private MaterialPropertyBlock? block;
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        private void Start()
        {
            baseIntensity = new float[flickerLights.Length];
            for (int i = 0; i < flickerLights.Length; i++)
                if (flickerLights[i] != null) baseIntensity[i] = flickerLights[i].intensity;

            var source = gameObject.AddComponent<AudioSource>();
            source.clip = MakeHum();
            source.loop = true;
            source.volume = humVolume;
            source.spatialBlend = 0f;
            source.Play();
            nextFlicker = Time.time + Random.Range(3f, 7f);
        }

        private void Update()
        {
            float t = Time.time;
            if (t > nextFlicker)
            {
                flickerEnd = t + Random.Range(0.25f, 0.9f);
                nextFlicker = t + Random.Range(5f, 12f);
            }

            bool flickering = t < flickerEnd;
            float k = flickering ? (Mathf.PerlinNoise(t * 25f, 0.3f) > 0.45f ? 1f : 0.1f) : 1f;
            for (int i = 0; i < flickerLights.Length; i++)
                if (flickerLights[i] != null) flickerLights[i].intensity = baseIntensity[i] * k;

            foreach (Renderer r in flickerPanels)
            {
                if (r == null) continue;
                if (block == null) block = new MaterialPropertyBlock();
                r.GetPropertyBlock(block);
                block.SetColor(EmissionId, new Color(0.92f, 0.96f, 1f) * 1.6f * k);
                r.SetPropertyBlock(block);
            }
        }

        // 4 s de bourdonnement : 50 Hz + harmoniques + souffle filtré, raccord sans clic (périodes entières).
        private static AudioClip MakeHum()
        {
            const int rate = 22050;
            int n = rate * 4;
            var data = new float[n];
            var rng = new System.Random(7);
            float noise = 0f;
            for (int i = 0; i < n; i++)
            {
                float time = (float)i / rate;
                noise = noise * 0.985f + (float)(rng.NextDouble() * 2.0 - 1.0) * 0.015f;
                float hum = 0.5f * Mathf.Sin(2f * Mathf.PI * 50f * time)
                          + 0.25f * Mathf.Sin(2f * Mathf.PI * 100f * time)
                          + 0.12f * Mathf.Sin(2f * Mathf.PI * 150f * time)
                          + 0.05f * Mathf.Sin(2f * Mathf.PI * 120f * time);
                data[i] = 0.55f * hum + 2.2f * noise;
            }
            AudioClip clip = AudioClip.Create("Bourdonnement", n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
