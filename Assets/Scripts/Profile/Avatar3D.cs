using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace VSDoku
{
    /// <summary>
    /// El personaje 3D (Resources/Avatar3D, generado con tools/avatar_3d.py): activa las piezas
    /// de un <see cref="AvatarConfig"/>, pinta los materiales y lo filma sobre fondo transparente.
    /// Vive lejos de la escena, en su propia capa.
    /// </summary>
    public class AvatarStage
    {
        public const int Layer = 31;
        public const string ModelPath = "Avatar3D/avatar";
        static readonly float[] Heights = { 0.93f, 1f, 1.07f };

        // Encuadres en metros del modelo (centro vertical y semialto).
        const float FullCenter = 1.09f, FullHalf = 1.21f;
        const float HeadCenter = 1.56f, HeadHalf = 0.55f;
        const float Fov = 18f;

        readonly GameObject root;
        readonly Transform pivot;
        readonly Animation anim;
        readonly Dictionary<string, Renderer> parts = new Dictionary<string, Renderer>();
        readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        readonly Camera fullCamera, headCamera;
        float height = 1f;

        /// <summary>Imágenes en vivo (solo en el escenario animado).</summary>
        public RenderTexture Full { get; private set; }
        public RenderTexture Head { get; private set; }

        public AvatarStage(string name, Vector3 position, bool live, Color backdrop)
        {
            root = new GameObject(name);
            root.transform.position = position;
            pivot = new GameObject("Pivot").transform;
            pivot.SetParent(root.transform, false);

            var model = Object.Instantiate(Resources.Load<GameObject>(ModelPath), pivot, false);
            anim = model.GetComponent<Animation>();
            var shader = Resources.Load<Shader>("Avatar3D/AvatarToon");
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                parts[r.name] = r;
                var shared = r.sharedMaterials;
                for (int i = 0; i < shared.Length; i++) shared[i] = MaterialFor(shared[i].name, shader);
                r.sharedMaterials = shared;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
                if (r is SkinnedMeshRenderer s) s.updateWhenOffscreen = true;
            }
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Layer;
            pivot.localRotation = Quaternion.Euler(0, 180f, 0); // de cara a la cámara

            // El color de fondo con alfa 0 evita bordes oscuros al suavizar.
            backdrop.a = 0f;
            fullCamera = NewCamera("Full", backdrop, live);
            headCamera = NewCamera("Head", backdrop, live);
            if (live)
            {
                Full = NewTarget(600, 900);
                Head = NewTarget(560, 560);
                fullCamera.targetTexture = Full;
                headCamera.targetTexture = Head;
            }
            Frame();
        }

        Camera NewCamera(string name, Color backdrop, bool enabled)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root.transform, false);
            var cam = go.AddComponent<Camera>();
            cam.enabled = enabled;
            cam.cullingMask = 1 << Layer;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = backdrop;
            cam.fieldOfView = Fov;
            cam.nearClipPlane = 0.5f;
            cam.farClipPlane = 30f;
            cam.allowHDR = false;
            return cam;
        }

        static RenderTexture NewTarget(int width, int height)
        {
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { filterMode = FilterMode.Bilinear, antiAliasing = 4 };
            rt.Create();
            return rt;
        }

        // La estatura se logra moviendo la cámara: los pies no se mueven de la peana.
        void Frame()
        {
            Aim(fullCamera, FullCenter / height, FullHalf / height, 2f / 3f);
            Aim(headCamera, HeadCenter, HeadHalf, 1f);
        }

        static void Aim(Camera cam, float center, float half, float aspect)
        {
            float distance = half / Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad);
            cam.transform.localPosition = new Vector3(0, center, -distance);
            cam.aspect = aspect;
        }

        public bool Active
        {
            get => root.activeSelf;
            set
            {
                if (root.activeSelf == value) return;
                root.SetActive(value);
                if (value) anim.Play();
            }
        }

        public void Turn(float degrees) => pivot.Rotate(0, degrees, 0, Space.Self);
        public void FaceFront() => pivot.localRotation = Quaternion.Euler(0, 180f, 0);

        /// <summary>Nombres de las piezas del modelo que se ven con esta configuración.</summary>
        public static IEnumerable<string> VisibleParts(AvatarConfig c)
        {
            string body = "_" + c.sex + "_" + c.body;
            yield return "Body" + body;
            yield return "Top_" + c.top + body;
            yield return "Bottom_" + c.bottom + body;
            yield return "Shoes_" + c.shoes + body;
            if (c.gloves > 0) yield return "Gloves_" + c.gloves + body;
            if (c.back > 0) yield return "Back_" + c.back + body;
            if (c.hat > 0) yield return "Hat_" + c.hat;
            yield return "Face_" + c.face;
            yield return "Eyes_" + c.eyes;
            if (c.sex == 1) yield return "Lash_" + c.eyes;
            yield return "Brows_" + c.brows;
            yield return "Nose_" + c.nose;
            yield return "Mouth_" + c.mouth;
            yield return "Ears_" + c.ears;
            yield return "Cheeks_0";
            if (c.hair < AvatarParts.Hair.Count - 1) // el último es «Calvo»
                yield return (c.hat == 1 || c.hat == 3 ? "HairCap_" : "Hair_") + c.hair; // gorra y gorro lo aplastan
            if (c.beard > 0) yield return "Beard_" + c.beard + "_" + c.face;
            if (c.glasses > 0) yield return "Glasses_" + c.glasses;
        }

        public void Apply(AvatarConfig c)
        {
            var visible = new HashSet<string>(VisibleParts(c));
            foreach (var p in parts) p.Value.gameObject.SetActive(visible.Contains(p.Key));
            height = Heights[c.height];
            Frame();
            Paint(c);
        }

        static readonly Dictionary<string, string> FixedColors = new Dictionary<string, string>
        {
            { "Pupil", "#120C0A" }, { "EyeWhite", "#FBFAF8" }, { "Glint", "#FFFFFF" }, { "Lash", "#241713" },
            { "MouthDark", "#571C22" }, { "Teeth", "#FFFDF8" }, { "Sole", "#ECEEF2" }, { "Frame", "#232734" },
            { "Lens", "#141925" }, { "Trim", "#F4F4F6" }, { "Gold", "#F2C531" },
        };

        // Materiales cuyo color elige el usuario.
        static readonly HashSet<string> Painted = new HashSet<string>
        {
            "Skin", "Hair", "Brow", "Iris", "Lip", "Cheek", "Outfit", "OutfitDark", "Print", "Pants", "PantsDark",
            "Shoe", "ShoeDark", "Hat", "HatDark", "Glove", "Bag", "BagDark",
        };

        /// <summary>Materiales que el juego sabe pintar.</summary>
        public static bool KnowsMaterial(string name)
            => FixedColors.ContainsKey(name) || Painted.Contains(name);

        Material MaterialFor(string name, Shader shader)
        {
            if (materials.TryGetValue(name, out var m)) return m;
            m = new Material(shader) { name = name };
            float spec = 0.05f, gloss = 14f, flat = 0f;
            var shade = new Color(0.62f, 0.58f, 0.68f);
            switch (name)
            {
                case "Skin": case "Cheek": shade = new Color(0.80f, 0.58f, 0.56f); spec = 0.05f; break;
                case "Hair": case "Brow": spec = 0.10f; gloss = 22f; break;
                case "EyeWhite": shade = new Color(0.78f, 0.78f, 0.86f); spec = 0.3f; gloss = 60f; break;
                case "Iris": case "Pupil": spec = 0.5f; gloss = 90f; break;
                case "Frame": case "Lens": spec = 0.45f; gloss = 70f; break;
                case "Gold": spec = 0.6f; gloss = 40f; break;
                case "Glove": spec = 0.25f; gloss = 30f; break;
                case "Lip": spec = 0.12f; gloss = 40f; break;
                case "Glint": flat = 1f; break;
                case "Teeth": flat = 0.5f; break;
            }
            m.SetColor("_Shade", shade);
            m.SetFloat("_Spec", spec);
            m.SetFloat("_Gloss", gloss);
            m.SetFloat("_Flat", flat);
            if (FixedColors.TryGetValue(name, out var hex)) m.SetColor("_Color", Hex(hex));
            return materials[name] = m;
        }

        void Paint(AvatarConfig c)
        {
            Color skin = Hex(AvatarParts.SkinColors[c.skin]);
            Color hair = Hex(AvatarParts.HairColors[c.hairColor]);
            Color outfit = Hex(AvatarParts.OutfitColors[c.outfit]);
            Tint("Skin", skin);
            Tint("Hair", hair);
            Tint("Brow", Color.Lerp(hair, Color.black, 0.25f));
            Tint("Iris", Hex(AvatarParts.EyeColors[c.eyeColor]));
            Tint("Outfit", outfit);
            Tint("OutfitDark", Darker(outfit));
            // Estampado y número: blanco, o tinta oscura sobre prendas muy claras.
            Color print = outfit.grayscale > 0.72f ? Hex("#2B3040") : Hex("#F4F4F6");
            Tint("Print", print);
            if (materials.TryGetValue("Outfit", out var cloth))
            {
                cloth.SetFloat("_Pattern", c.pattern);
                cloth.SetColor("_Color2", Color.Lerp(print, outfit, 0.12f));
            }
            PaintPair("Pants", "PantsDark", c.bottomColor);
            PaintPair("Shoe", "ShoeDark", c.shoeColor);
            PaintPair("Hat", "HatDark", c.hatColor);
            PaintPair("Bag", "BagDark", c.backColor);
            Tint("Glove", Hex(AvatarParts.OutfitColors[c.gloveColor]));
            Tint("Lip", Color.Lerp(skin, Hex("#C22A45"), c.sex == 1 ? 0.72f : 0.42f));
            Tint("Cheek", Color.Lerp(skin, Hex("#EE6670"), c.sex == 1 ? 0.30f : 0.19f));
        }

        static Color Darker(Color c) => Color.Lerp(c, Color.black, 0.22f);

        void PaintPair(string main, string dark, int index)
        {
            Color color = Hex(AvatarParts.OutfitColors[index]);
            Tint(main, color);
            Tint(dark, Darker(color));
        }

        void Tint(string name, Color color)
        {
            if (materials.TryGetValue(name, out var m)) m.SetColor("_Color", color);
        }

        static Color Hex(string s)
        {
            ColorUtility.TryParseHtmlString(s, out var c);
            return c;
        }

        /// <summary>
        /// Foto fija (pose inicial) para miniaturas y botones. Se copia a una Texture2D porque las
        /// RenderTexture pierden su contenido al pausar la app. Quien la pide debe destruirla.
        /// </summary>
        public Texture2D Snapshot(AvatarConfig c, bool headOnly, int width, int heightPx)
        {
            Active = true;
            Apply(c);
            Rest();
            return Shoot(headOnly ? headCamera : fullCamera, width, heightPx);
        }

        /// <summary>
        /// Foto de una sola pieza (miniaturas del vestuario): <paramref name="center"/> y
        /// <paramref name="half"/> son la altura central y el semialto del encuadre, en metros.
        /// </summary>
        public Texture2D SnapshotPiece(AvatarConfig c, string piece, float center, float half, bool fromBehind, int size)
        {
            Active = true;
            Apply(c);
            foreach (var p in parts) p.Value.gameObject.SetActive(p.Key == piece);
            Rest();
            var rotation = pivot.localRotation;
            pivot.localRotation = Quaternion.Euler(0, fromBehind ? 25f : 180f, 0);
            Aim(headCamera, center, half, 1f);
            var photo = Shoot(headCamera, size, size);
            pivot.localRotation = rotation;
            Frame();
            return photo;
        }

        void Rest()
        {
            anim[anim.clip.name].time = 0f;
            anim.Play();
            anim.Sample();
        }

        Texture2D Shoot(Camera cam, int width, int heightPx)
        {
            var rt = RenderTexture.GetTemporary(width * 2, heightPx * 2, 24, RenderTextureFormat.ARGB32);
            var small = RenderTexture.GetTemporary(width, heightPx, 0, RenderTextureFormat.ARGB32);
            var request = new UniversalRenderPipeline.SingleCameraRequest { destination = rt };
            if (RenderPipeline.SupportsRenderRequest(cam, request)) RenderPipeline.SubmitRenderRequest(cam, request);
            Graphics.Blit(rt, small); // reducir a la mitad suaviza los bordes

            var previous = RenderTexture.active;
            RenderTexture.active = small;
            var tex = new Texture2D(width, heightPx, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            tex.ReadPixels(new Rect(0, 0, width, heightPx), 0, 0);
            tex.Apply(false, true);
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(rt);
            RenderTexture.ReleaseTemporary(small);
            return tex;
        }

        public void Dispose()
        {
            foreach (var m in materials.Values) Object.Destroy(m);
            if (Full != null) { fullCamera.targetTexture = null; Object.Destroy(Full); }
            if (Head != null) { headCamera.targetTexture = null; Object.Destroy(Head); }
            Object.Destroy(root);
        }
    }

    /// <summary>Arrastrar sobre la figura la gira.</summary>
    public class AvatarSpin : MonoBehaviour, IDragHandler
    {
        [System.NonSerialized] public AvatarStage Stage;

        public void OnDrag(PointerEventData e)
        {
            if (Stage != null) Stage.Turn(-e.delta.x * 360f / Mathf.Max(1, Screen.width));
        }
    }
}
