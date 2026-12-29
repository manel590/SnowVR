using UnityEngine;

namespace SnowVR
{
    /// <summary>Sun, clouds, storm, sunset and night: light, mist, falling snow and lamps.</summary>
    public class Weather : MonoBehaviour
    {
        public static Weather I { get; private set; }
        public Light sun;
        public float[] sunAzimuth; // where the sun is in each sky picture, in degrees
        public Sky Now { get; private set; }
        public float Storm { get; private set; }
        public Color SprayColor { get; private set; } = Color.white;
        public Vector3 Wind { get; private set; }

        Light head; Light[] lamps; Transform flakes; Vector3 moved, lastEye; Material flakeMat, skyMat;

        static readonly int SkyId = Shader.PropertyToID("_AmbSky"), SideId = Shader.PropertyToID("_AmbSide"), GroundId = Shader.PropertyToID("_AmbGround");

        void Awake()
        {
            I = this;
            skyMat = new Material(Art.I.sky); flakeMat = new Material(Art.I.flakes); RenderSettings.skybox = skyMat;
            var f = Art.Show("Flakes", Art.I.flakeMesh, flakeMat, transform, false); flakes = f.transform; f.GetComponent<MeshRenderer>().receiveShadows = false;
            lamps = new Light[3];
            for (int i = 0; i < lamps.Length; i++) { var l = new GameObject("LampLight").AddComponent<Light>(); l.transform.SetParent(transform); l.type = LightType.Spot; l.spotAngle = 135; l.innerSpotAngle = 60; l.range = 34; l.intensity = 95; l.color = new Color(1, 0.80f, 0.52f); l.transform.rotation = Quaternion.LookRotation(Vector3.down, Vector3.forward); l.shadows = LightShadows.None; lamps[i] = l; }
            head = new GameObject("HeadLamp").AddComponent<Light>(); head.type = LightType.Spot; head.spotAngle = 74; head.innerSpotAngle = 25; head.range = 75; head.intensity = 190; head.color = new Color(0.86f, 0.93f, 1); head.shadows = LightShadows.None;
            Set(Sky.Sunny);
        }

        public static string Name(Sky s) => s switch { Sky.Sunny => "SUNNY MORNING", Sky.Storm => "SNOW STORM", Sky.Sunset => "SUNSET", Sky.Night => "NIGHT RIDE", _ => "CLOUDY" };

        public void Set(Sky s)
        {
            Now = s; bool night = s == Sky.Night;
            // sun: height above the horizon, direction (0 = down the valley), colour, strength
            var (up, way, col, power) = s switch
            {
                Sky.Sunny => (33f, 48f, new Color(1, 0.92f, 0.79f), 1.52f),
                Sky.Storm => (50f, 30f, new Color(0.85f, 0.9f, 1), 0.12f),
                Sky.Sunset => (8.5f, 24f, new Color(1, 0.52f, 0.24f), 1.7f),
                Sky.Night => (32f, 40f, new Color(0.55f, 0.70f, 1), 0.13f),
                _ => (40f, 40f, new Color(0.95f, 0.97f, 1), 0.42f),
            };
            sun.transform.rotation = Quaternion.LookRotation(-(Quaternion.Euler(-up, way, 0) * Vector3.forward)); sun.color = col; sun.intensity = power; sun.shadows = night || s == Sky.Storm ? LightShadows.None : LightShadows.Soft; sun.shadowStrength = s == Sky.Cloudy ? 0.55f : 0.93f;
            var (sky, side, ground, mist, thick, veil, bright) = s switch
            {
                Sky.Sunny => (new Color(0.19f, 0.30f, 0.50f), new Color(0.23f, 0.31f, 0.44f), new Color(0.30f, 0.34f, 0.40f), new Color(0.50f, 0.63f, 0.80f), 0.00021f, 0f, 1.12f),
                Sky.Storm => (new Color(0.40f, 0.44f, 0.50f), new Color(0.33f, 0.37f, 0.42f), new Color(0.32f, 0.35f, 0.39f), new Color(0.53f, 0.58f, 0.64f), 0.0125f, 1f, 1f),
                Sky.Sunset => (new Color(0.15f, 0.15f, 0.26f), new Color(0.20f, 0.15f, 0.20f), new Color(0.17f, 0.13f, 0.16f), new Color(0.42f, 0.27f, 0.28f), 0.00030f, 0f, 1.2f),
                Sky.Night => (new Color(0.016f, 0.024f, 0.046f), new Color(0.012f, 0.018f, 0.034f), new Color(0.012f, 0.016f, 0.026f), new Color(0.012f, 0.018f, 0.032f), 0.0016f, 0f, 1.6f),
                _ => (new Color(0.42f, 0.46f, 0.53f), new Color(0.32f, 0.36f, 0.42f), new Color(0.32f, 0.35f, 0.39f), new Color(0.50f, 0.55f, 0.62f), 0.0016f, 0.12f, 1f),
            };
            Shader.SetGlobalColor(SkyId, sky); Shader.SetGlobalColor(SideId, side); Shader.SetGlobalColor(GroundId, ground); Shader.SetGlobalVector("_RidgeSun", new Vector4(s == Sky.Sunny ? 1 : 0, s == Sky.Sunset ? 1 : 0, 0, 0)); Shader.SetGlobalFloat("_Sparkle", s == Sky.Sunny ? 1.6f : s == Sky.Sunset ? 1.2f : s == Sky.Night ? 4 : 0.4f);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogColor = mist; RenderSettings.fogDensity = thick;
            int pic = s switch { Sky.Sunny => 0, Sky.Sunset => 2, Sky.Night => 3, _ => 1 };
            skyMat.SetTexture("_Tex", Art.I.skies[pic]); skyMat.SetFloat("_Turn", (sunAzimuth[pic] - way) / 360f); skyMat.SetFloat("_Mist", veil); skyMat.SetColor("_MistColor", mist); skyMat.SetFloat("_Bright", bright);
            float amount = s switch { Sky.Storm => 1, Sky.Cloudy => 0.3f, Sky.Night => 0.12f, _ => 0 };
            falling = amount; flakes.gameObject.SetActive(amount > 0.001f); flakeMat.SetFloat("_Amount", amount); flakeMat.SetFloat("_Size", s == Sky.Storm ? 0.012f : 0.009f);
            SprayColor = (sky + col * power * 0.42f) * 1.05f; var fl = SprayColor * 1.05f; if (night) fl = new Color(0.55f, 0.6f, 0.7f); fl.a = s == Sky.Storm ? 0.75f : 0.8f; flakeMat.SetColor("_Colour", fl);
            Storm = s == Sky.Storm ? 1 : 0; Wind = s == Sky.Storm ? new Vector3(-3.6f, -1.7f, -1.6f) : new Vector3(-0.35f, -0.85f, -0.2f); if (World.I != null) World.I.Shade(sun.transform.forward, s == Sky.Sunny ? 0.85f : s == Sky.Sunset ? 0.75f : 0); Shader.SetGlobalFloat("_Gust", s == Sky.Storm ? 2.6f : 0.8f);
            foreach (var l in lamps) l.enabled = night; head.enabled = night; Art.I.glow.SetColor("_Glow", (night ? 1.0f : s == Sky.Sunset ? 0.7f : s == Sky.Storm ? 0.45f : 0.12f) * new Color(1, 0.74f, 0.42f));
        }

        void LateUpdate()
        {
            var cam = World.I != null && World.I.eye != null ? World.I.eye : Camera.main; if (cam == null) return;
            var e = cam.transform.position; float dt = Time.deltaTime; if ((e - lastEye).sqrMagnitude > 100) lastEye = e;
            moved += Wind * dt; moved = new Vector3(Mathf.Repeat(moved.x, 2200), Mathf.Repeat(moved.y, 1400), Mathf.Repeat(moved.z, 2200));
            var speed = dt > 0 ? (e - lastEye) / dt : Vector3.zero; lastEye = e; smooth = Vector3.Lerp(smooth, speed, 0.2f);
            // Flakes sit still in the wind; you race through them.
            // At speed, ice crystals from the snow race past you, also in the sun.
            float fly = Mathf.Max(falling * (Comfort.Edges == 2 ? 0.6f : 1), Comfort.Edges == 2 ? 0 : 0.075f * Mathf.Clamp01((smooth.magnitude - 8) / 16)); bool any = fly > 0.001f; if (any != flakes.gameObject.activeSelf) flakes.gameObject.SetActive(any); if (any) flakeMat.SetFloat("_Amount", fly);
            var center = e + cam.transform.forward * 5; flakes.position = center;
            Shader.SetGlobalVector("_FlakeCenter", center); Shader.SetGlobalVector("_FlakeMoved", moved); Shader.SetGlobalVector("_FlakeSpeed", Wind - smooth * (Comfort.Edges == 2 ? 0.3f : 1));
            if (!head.enabled) return;
            head.transform.SetPositionAndRotation(e + cam.transform.up * 0.1f, cam.transform.rotation * Quaternion.Euler(6, 0, 0));
            // The nearest three lamps really shine.
            if (Mountain.Village(e.x, e.z) > 0.3f) { var v = World.VillageLamps; int near = 0; for (int i = 0; i < v.Length; i++) if (Mathf.Abs(v[i].m03 - e.x) < Mathf.Abs(v[near].m03 - e.x)) near = i; near = Mathf.Clamp(near - 1, 0, v.Length - lamps.Length); for (int i = 0; i < lamps.Length; i++) lamps[i].transform.position = v[near + i].MultiplyPoint3x4(new Vector3(1.6f, 6.6f, 0)); return; }
            int k = Mathf.RoundToInt((e.z + cam.transform.forward.z * 34 - 12) / World.LampGap);
            for (int i = 0; i < lamps.Length; i++) { int n = Mathf.Clamp(k + i - 1, 0, 40); var m = World.LampAt(12 + n * World.LampGap, n % 2 == 0 ? 1 : -1); lamps[i].transform.position = m.MultiplyPoint3x4(new Vector3(1.6f, 6.6f, 0)); }
        }
        Vector3 smooth; float falling;
    }
}
