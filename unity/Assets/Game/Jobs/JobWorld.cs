using Forklift.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Forklift.Game
{
    /// The south yard: job desk, cot, SITE pad, and the customer forklift.
    public sealed class JobWorld : MonoBehaviour
    {
        public const float GroundY = 0.104f;
        public const float PadX0 = 2f;
        public const float PadX1 = 18f;
        public const float PadZ0 = -37f;
        public const float PadZ1 = -23f;
        public const float PadTop = 0.134f;

        public Transform TerminalSpot;
        public Transform CotPoint;
        public Transform ForkliftPoint;
        public Transform Marker;
        public Transform Bin;
        public SiteForklift Site;
        public JobTerminal Terminal;
        public Transform OfficePoint;
        public Transform ToolPoint;
        public Transform PartsPoint;

        JobFlow _flow;

        public void Bind(JobFlow flow)
        {
            _flow = flow;
        }

        public static JobWorld BuildStreet(Transform truck)
        {
            var root = new GameObject("JobWorld");
            var world = root.AddComponent<JobWorld>();
            world.BuildYard(truck, false);
            DrivewayRamp.Build(root.transform);
            return world;
        }

        public static JobWorld BuildTest(Transform truck)
        {
            var root = new GameObject("JobWorld");
            var world = root.AddComponent<JobWorld>();
            var plane = GameObject.CreatePrimitive(PrimitiveType.Plane);
            plane.name = "TestGround";
            plane.transform.SetParent(root.transform, false);
            plane.transform.localScale = new Vector3(20f, 1f, 20f);
            world.BuildYard(truck, true);
            return world;
        }

        void BuildYard(Transform truck, bool testLayout)
        {
            if (testLayout)
            {
                TerminalSpot = new GameObject("TerminalSpot").transform;
                TerminalSpot.SetParent(transform, false);
                TerminalSpot.position = new Vector3(0f, 0f, 12f);
                var desk = Box("JobDesk", new Vector3(3f, 0.4f, 12f), new Vector3(1.25f, 0.8f, 0.62f), new Color(0.45f, 0.32f, 0.18f));
                Terminal = desk.AddComponent<JobTerminal>();
                Terminal.Spot = TerminalSpot;
                ForkliftPoint = Forklift(new Vector3(0f, 0f, 45f), true);
                Marker = GoldMarker(ForkliftPoint);
                if (truck != null)
                    Bin = Parts(truck);
                OfficePoint = Mark("OfficeLaptop", new Vector3(-3f, 0.55f, 10f), new Vector3(0.7f, 0.9f, 0.5f), new Color(0.12f, 0.14f, 0.16f), typeof(OfficeDesk));
                ToolPoint = Mark("ToolCounter", new Vector3(-6f, 0.6f, 14f), new Vector3(1.4f, 1.1f, 0.6f), new Color(0.72f, 0.42f, 0.18f), typeof(ToolCounter));
                PartsPoint = Mark("PartsCounter", new Vector3(6f, 0.55f, 8f), new Vector3(1.6f, 1.1f, 0.6f), new Color(0.35f, 0.40f, 0.48f), typeof(PartsCounter));
                var testCot = Box("Cot", new Vector3(-6f, 0.25f, 8f), new Vector3(1.8f, 0.4f, 0.8f), new Color(0.45f, 0.32f, 0.22f));
                testCot.AddComponent<SleepCot>();
                CotPoint = testCot.transform;
                return;
            }

            Vector3 deskCenter = new Vector3(-12f, GroundY + 0.4f, -12.5f);
            var deskGo = Box("JobDesk", deskCenter, new Vector3(1.25f, 0.8f, 0.62f), new Color(0.45f, 0.32f, 0.18f));
            Terminal = deskGo.AddComponent<JobTerminal>();
            float deskTop = GroundY + 0.8f;
            Box("Laptop", new Vector3(-12f, deskTop + 0.03f, -12.55f), new Vector3(0.46f, 0.06f, 0.32f), new Color(0.12f, 0.13f, 0.14f));
            Box("LaptopScreen", new Vector3(-12f, deskTop + 0.2f, -12.68f), new Vector3(0.42f, 0.28f, 0.03f), new Color(0.25f, 0.78f, 0.86f));
            TerminalSpot = new GameObject("TerminalSpot").transform;
            TerminalSpot.SetParent(transform, false);
            TerminalSpot.position = new Vector3(-12f, GroundY, -11.8f);
            Terminal.Spot = TerminalSpot;

            var cot = Box("Cot", new Vector3(-9f, GroundY + 0.2f, -12.5f), new Vector3(2f, 0.4f, 0.9f), new Color(0.35f, 0.38f, 0.42f));
            cot.AddComponent<SleepCot>();
            CotPoint = cot.transform;
            OfficePoint = Mark("OfficeLaptop", new Vector3(-14.8f, GroundY + 0.5f, -10.6f), new Vector3(0.7f, 0.9f, 0.55f), new Color(0.12f, 0.14f, 0.16f), typeof(OfficeDesk));
            ToolPoint = Mark("ToolCounter", new Vector3(-6.2f, GroundY + 0.55f, -16.6f), new Vector3(1.8f, 1.1f, 0.7f), new Color(0.72f, 0.42f, 0.18f), typeof(ToolCounter));
            PartsPoint = Mark("PartsCounter", new Vector3(-17.6f, GroundY + 0.55f, -15.4f), new Vector3(1.8f, 1.1f, 0.7f), new Color(0.35f, 0.40f, 0.48f), typeof(PartsCounter));

            var pad = Box("SITE", new Vector3(10f, GroundY + 0.015f, -30f), new Vector3(16f, 0.03f, 14f), new Color(0.62f, 0.60f, 0.56f));
            ConcretePad(pad);
            SiteSign(new Vector3(10f, GroundY, -23.15f));
            ForkliftPoint = Forklift(new Vector3(10f, GroundY, -30f), false);
            Marker = GoldMarker(ForkliftPoint);
            if (truck != null)
                Bin = Parts(truck);
        }

        void ConcretePad(GameObject pad)
        {
            Material concrete = ArtLoader.Surface("concrete_floor_02");
            if (concrete == null || pad == null)
                return;
            Renderer boxRend = pad.GetComponent<Renderer>();
            if (boxRend != null)
                boxRend.enabled = false;
            var surf = new GameObject("PadSurface");
            surf.transform.SetParent(transform, false);
            Mesh mesh = WorldDressing.GroundQuad(PadX0, PadX1, PadZ0, PadZ1, PadTop + 0.004f, ArtLoader.ConcreteTileM);
            surf.AddComponent<MeshFilter>().sharedMesh = mesh;
            var rend = surf.AddComponent<MeshRenderer>();
            rend.sharedMaterial = concrete;
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rend.receiveShadows = true;
            SetWorldLayer(surf);
        }

        Transform Forklift(Vector3 feet, bool trigger)
        {
            var body = new GameObject("SiteForklift");
            body.transform.SetParent(transform, true);
            body.transform.position = feet + new Vector3(0f, 0.95f, 0f);
            var col = body.AddComponent<BoxCollider>();
            col.size = new Vector3(1.15f, 1.9f, 2.35f);
            col.isTrigger = trigger;
            Site = body.AddComponent<SiteForklift>();
            SetWorldLayer(body);
            float seated;
            GameObject model = ArtLoader.Spawn("forklift_worn", "Model", feet, ArtLoader.WornForkYaw, ArtLoader.Fit.Forklift, out seated);
            if (model != null && seated > 0.2f)
                model.transform.SetParent(body.transform, true);
            else
            {
                if (model != null)
                    Object.Destroy(model);
                FallbackForklift(body.transform, feet);
            }
            return body.transform;
        }

        void FallbackForklift(Transform body, Vector3 feet)
        {
            GameObject hull = Box("Hull", feet + new Vector3(0f, 0.72f, -0.05f), new Vector3(1.15f, 1.2f, 2.15f), new Color(0.32f, 0.33f, 0.31f));
            GameObject mast = Box("Mast", feet + new Vector3(0f, 1.25f, 0.95f), new Vector3(0.9f, 2.05f, 0.14f), new Color(0.18f, 0.19f, 0.2f));
            ParentVisual(body, hull);
            ParentVisual(body, mast);
        }

        static void ParentVisual(Transform body, GameObject go)
        {
            Collider col = go.GetComponent<Collider>();
            if (col != null)
                Object.Destroy(col);
            go.transform.SetParent(body, true);
        }

        Transform GoldMarker(Transform forklift)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "SiteMarker";
            go.transform.SetParent(transform, true);
            go.transform.localScale = Vector3.one * 0.32f;
            go.transform.position = forklift.position + new Vector3(0f, 1.65f, 0f);
            Paint(go, new Color(1f, 0.85f, 0.15f), true);
            var col = go.GetComponent<Collider>();
            if (col != null)
                Destroy(col);
            var rend = go.GetComponent<Renderer>();
            if (rend != null)
                rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.SetActive(false);
            return go.transform;
        }

        static Transform Parts(Transform truck)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "PartsBin";
            go.transform.SetParent(truck, false);
            go.transform.localPosition = new Vector3(0.55f, 1.05f, -1.55f);
            go.transform.localScale = new Vector3(0.55f, 0.32f, 0.7f);
            Paint(go, new Color(0.28f, 0.3f, 0.32f), false);
            SetWorldLayer(go);
            go.AddComponent<PartsBin>();
            return go.transform;
        }

        void SiteSign(Vector3 ground)
        {
            Box("SitePost", ground + new Vector3(0f, 0.9f, 0f), new Vector3(0.12f, 1.8f, 0.12f), new Color(0.28f, 0.26f, 0.24f));
            GameObject board = Box("SiteBoard", ground + new Vector3(0f, 1.85f, 0f), new Vector3(1.8f, 0.7f, 0.08f), new Color(0.1f, 0.16f, 0.26f));
            // Overview camera sits northwest of the pad. Face that way, and letter the back too.
            Quaternion face = Quaternion.LookRotation(new Vector3(-14f, 0f, 9f), Vector3.up);
            board.transform.rotation = face;
            var letters = new GameObject("SiteLetters");
            letters.transform.SetParent(transform, false);
            letters.transform.position = board.transform.position;
            letters.transform.rotation = board.transform.rotation;
            letters.transform.localScale = Vector3.one;
            SiteLetters(letters.transform, 0.05f, 180f);
            SiteLetters(letters.transform, -0.05f, 0f);
        }

        static void SiteLetters(Transform holder, float alongNormal, float yaw)
        {
            var go = new GameObject(alongNormal > 0f ? "SiteFace" : "SiteBack");
            go.transform.SetParent(holder, false);
            go.transform.localPosition = new Vector3(0f, 0f, alongNormal);
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            go.transform.localScale = new Vector3(0.005f, 0.005f, 0.005f);
            RectTransform canvasRt = go.GetComponent<RectTransform>();
            canvasRt.sizeDelta = new Vector2(360f, 140f);
            var textGo = new GameObject("Text");
            textGo.transform.SetParent(go.transform, false);
            var text = textGo.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 84;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.text = "SITE";
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            RectTransform rt = text.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var outline = textGo.AddComponent<Outline>();
            outline.effectColor = new Color(0.05f, 0.04f, 0.03f, 0.85f);
            outline.effectDistance = new Vector2(1.2f, -1.2f);
        }

        void Update()
        {
            if (Marker == null || ForkliftPoint == null)
                return;
            bool show = _flow != null && _flow.Active != null && _flow.Phase != "none" && _flow.Phase != "invoice";
            if (Marker.gameObject.activeSelf != show)
                Marker.gameObject.SetActive(show);
            if (!show)
                return;
            float bob = 0.12f * Mathf.Sin(Time.time * 6f);
            Marker.position = ForkliftPoint.position + new Vector3(0f, 1.2f + 0.45f + bob, 0f);
        }

        Transform Mark(string name, Vector3 center, Vector3 size, Color color, System.Type marker)
        {
            GameObject box = Box(name, center, size, color);
            if (marker != null)
                box.AddComponent(marker);
            Caption(box.transform, name == "OfficeLaptop" ? "OFFICE" : name == "ToolCounter" ? "TOOLS" : "PARTS", size.y);
            return box.transform;
        }

        void Caption(Transform host, string caption, float height)
        {
            var go = new GameObject("Caption");
            go.transform.SetParent(transform, true);
            go.transform.position = host.position + new Vector3(0f, height * 0.5f + 0.45f, 0f);
            go.transform.rotation = Quaternion.identity;
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            go.transform.localScale = new Vector3(0.01f, 0.01f, 0.01f);
            RectTransform canvasRt = go.GetComponent<RectTransform>();
            canvasRt.sizeDelta = new Vector2(180f, 40f);
            var textGo = new GameObject("Text");
            textGo.transform.SetParent(go.transform, false);
            var text = textGo.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 36;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = new Color(0.96f, 0.94f, 0.88f, 1f);
            text.text = caption;
            text.raycastTarget = false;
            RectTransform rt = text.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        GameObject Box(string name, Vector3 center, Vector3 size, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(transform, true);
            go.transform.position = center;
            go.transform.localScale = size;
            Paint(go, color, false);
            SetWorldLayer(go);
            return go;
        }

        public static void Paint(GameObject go, Color color, bool unlit)
        {
            Renderer rend = go.GetComponent<Renderer>();
            if (rend == null)
                return;
            Shader shader = null;
            if (unlit)
                shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
                shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                shader = Shader.Find("Standard");
            if (shader == null)
                return;
            var mat = new Material(shader);
            if (mat.HasProperty("_BaseColor"))
                mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color"))
                mat.SetColor("_Color", color);
            rend.sharedMaterial = mat;
        }

        public static void SetWorldLayer(GameObject go)
        {
            int layer = LayerMask.NameToLayer("World");
            if (layer < 0)
                layer = 10;
            go.layer = layer;
        }
    }
}
