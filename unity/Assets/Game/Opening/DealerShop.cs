using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Forklift.Game
{
    /// Pellam Lift on the open south lot, south of the SITE pad and between the two south building rows.
    /// That strip (about x -20 to 22) has no placed buildings. The pad is raised above the ground mesh.
    public sealed class DealerShop : MonoBehaviour
    {
        public static DealerShop Instance { get; private set; }

        public Transform Spawn;
        public float SpawnYaw = 180f;
        public Transform ShotAnchor;
        public Transform ShotLook;
        public Transform TimeClock;
        public Transform Manager;
        public Transform PartsWindow;
        public Transform Toolbox;
        public Transform OfficeDesk;
        public Transform Locker;
        public Transform Bay1;
        public Transform Bay2;

        const float Clearance = 0.16f;
        const float Skirt = 0.6f;

        float _floorTop;
        readonly Dictionary<string, Material> _mats = new Dictionary<string, Material>();

        public static DealerShop Build()
        {
            var root = new GameObject("DealerShop");
            var shop = root.AddComponent<DealerShop>();
            // South of the site pad (z -37), east of the southwest row (x <= -20) and west of the southeast row (x >= 22).
            root.transform.position = new Vector3(0f, 0f, -53f);
            shop.Raise();
            return shop;
        }

        void Awake()
        {
            Instance = this;
        }

        void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        void Raise()
        {
            _floorTop = SampleGround() + Clearance;
            Pad();
            Shell();
            BayLines();
            Bay1 = Forklift("Bay1", new Vector3(-3.6f, _floorTop, 0.4f), DealerProp.Kind.Bay1);
            Bay2 = Forklift("Bay2", new Vector3(3.6f, _floorTop, 0.4f), DealerProp.Kind.Bay2);
            PartsWindow = PartsCounter();
            Toolbox = ToolChest();
            TimeClock = Clock();
            OfficeDesk = Desk();
            Locker = Lockers();
            Manager = ServiceManager();
            // Yaw 180 faces the readable side +Z: into the shop from the back wall, and out toward the street over the doors.
            Sign(new Vector3(0f, _floorTop + 3.15f, -5.72f), 180f);
            Sign(new Vector3(0f, _floorTop + 4.85f, 6.28f), 180f);
            Lights();

            Spawn = Mark("Spawn", new Vector3(0f, _floorTop, 10.6f));
            SpawnYaw = 180f;
            // Inside the bays, past the center pier and header at z = 6.14, looking at the back wall.
            ShotAnchor = Mark("ShotAnchor", new Vector3(-0.4f, _floorTop + 1.9f, 4.6f));
            ShotLook = Mark("ShotLook", new Vector3(0.3f, _floorTop + 1.2f, -4.4f));
        }

        void Pad()
        {
            float ground = _floorTop - Clearance;
            float bottom = ground - Skirt;
            float top = _floorTop;
            float height = top - bottom;
            // Building plus the apron in front of the bays, so the shot foreground is concrete.
            Solid("Foundation", new Vector3(0f, (bottom + top) * 0.5f, 2.4f), new Vector3(17.2f, height, 18.2f), Mat("concrete"), true);
        }

        void Shell()
        {
            float y = _floorTop + 2.2f;
            float h = 4.4f;
            Material masonry = Mat("masonry");
            Material steel = Mat("steel");
            Material ceiling = Mat("ceiling");
            Solid("WallSouth", new Vector3(0f, y, -6.14f), new Vector3(16.6f, h, 0.28f), masonry, true);
            Solid("WallWest", new Vector3(-8.16f, y, 0f), new Vector3(0.28f, h, 12.3f), masonry, true);
            Solid("WallEast", new Vector3(8.16f, y, 0f), new Vector3(0.28f, h, 12.3f), masonry, true);
            Solid("PierWest", new Vector3(-7.35f, y, 6.14f), new Vector3(1.5f, h, 0.28f), masonry, true);
            Solid("PierCenter", new Vector3(0f, y, 6.14f), new Vector3(1.35f, h, 0.28f), masonry, true);
            Solid("PierEast", new Vector3(7.35f, y, 6.14f), new Vector3(1.5f, h, 0.28f), masonry, true);
            Solid("BayHeader", new Vector3(0f, _floorTop + 3.85f, 6.14f), new Vector3(16.6f, 1.1f, 0.32f), masonry, true);
            Solid("HeaderSteel", new Vector3(0f, _floorTop + 3.22f, 6.02f), new Vector3(13.4f, 0.12f, 0.08f), steel, false);
            Solid("Ceiling", new Vector3(0f, _floorTop + 4.32f, 0f), new Vector3(16.1f, 0.14f, 12.0f), ceiling, true);
        }

        void BayLines()
        {
            Material paint = Mat("stripe");
            BayOutline("Bay1", new Vector3(-3.6f, 0f, 0.5f), 3.1f, 4.6f, paint);
            BayOutline("Bay2", new Vector3(3.6f, 0f, 0.5f), 3.1f, 4.6f, paint);
            float y = _floorTop + 0.012f;
            Stripe("LineAisle", new Vector3(0f, y, 0.2f), new Vector3(0.1f, 0.008f, 10.4f), paint);
        }

        void BayOutline(string name, Vector3 center, float width, float depth, Material paint)
        {
            float y = _floorTop + 0.012f;
            float t = 0.08f;
            Stripe(name + "North", new Vector3(center.x, y, center.z + depth * 0.5f), new Vector3(width, 0.008f, t), paint);
            Stripe(name + "South", new Vector3(center.x, y, center.z - depth * 0.5f), new Vector3(width, 0.008f, t), paint);
            Stripe(name + "West", new Vector3(center.x - width * 0.5f, y, center.z), new Vector3(t, 0.008f, depth), paint);
            Stripe(name + "East", new Vector3(center.x + width * 0.5f, y, center.z), new Vector3(t, 0.008f, depth), paint);
        }

        Transform Forklift(string name, Vector3 feet, DealerProp.Kind kind)
        {
            var root = new GameObject(name);
            root.transform.SetParent(transform, false);
            root.transform.localPosition = feet;
            root.transform.localRotation = Quaternion.identity;
            string baked = kind == DealerProp.Kind.Bay2 ? "forklift_worn" : "forklift_lpg";
            float yaw = kind == DealerProp.Kind.Bay2 ? ArtLoader.WornForkYaw : ArtLoader.LpgForkYaw;
            float seated;
            GameObject model = ArtLoader.Spawn(baked, "Model", root.transform.position, yaw, ArtLoader.Fit.Forklift, out seated);
            if (model != null && seated > 0.2f)
                model.transform.SetParent(root.transform, true);
            else
            {
                if (model != null)
                    Object.Destroy(model);
                GreyboxForklift(root.transform);
            }
            var prop = root.AddComponent<DealerProp>();
            prop.Prop = kind;
            Hit(root, new Vector3(0f, 1.1f, 0.05f), new Vector3(1.6f, 2.2f, 2.8f));
            return root.transform;
        }

        void GreyboxForklift(Transform root)
        {
            Machine(root.transform, "Chassis", PartMeshes.Solid(new Vector3(1.2f, 0.32f, 1.9f)), "paint", new Vector3(0f, 0.42f, 0.05f));
            Machine(root.transform, "Counterweight", PartMeshes.Dressing("counterweight"), "paint", new Vector3(0f, 0.55f, -1.05f));
            Machine(root.transform, "MastLeft", PartMeshes.Dressing("mast"), "bare", new Vector3(-0.38f, 1.35f, 1.15f));
            Machine(root.transform, "MastRight", PartMeshes.Dressing("mast"), "bare", new Vector3(0.38f, 1.35f, 1.15f));
            Machine(root.transform, "Carriage", PartMeshes.Solid(new Vector3(0.84f, 0.12f, 0.08f)), "bare", new Vector3(0f, 0.55f, 1.22f));
            Machine(root.transform, "ForkLeft", PartMeshes.Dressing("fork"), "bare", new Vector3(-0.22f, 0.28f, 1.28f));
            Machine(root.transform, "ForkRight", PartMeshes.Dressing("fork"), "bare", new Vector3(0.22f, 0.28f, 1.28f));
            Machine(root.transform, "OverheadGuard", PartMeshes.Dressing("guard"), "paint", new Vector3(0f, 2.15f, 0.05f));
            Machine(root.transform, "GuardPostL", PartMeshes.Solid(new Vector3(0.07f, 1.55f, 0.07f)), "paint", new Vector3(-0.48f, 1.25f, -0.15f));
            Machine(root.transform, "GuardPostR", PartMeshes.Solid(new Vector3(0.07f, 1.55f, 0.07f)), "paint", new Vector3(0.48f, 1.25f, -0.15f));
            Machine(root.transform, "Seat", PartMeshes.Dressing("seat"), "rubber", new Vector3(0f, 0.95f, -0.2f));
            Machine(root.transform, "Engine", PartMeshes.Dressing("engine"), "bare", new Vector3(0f, 0.72f, -0.45f));
            Machine(root.transform, "WheelFL", PartMeshes.Dressing("tire"), "rubber", new Vector3(-0.68f, 0.2f, 0.62f));
            Machine(root.transform, "WheelFR", PartMeshes.Dressing("tire"), "rubber", new Vector3(0.68f, 0.2f, 0.62f));
            Machine(root.transform, "WheelRL", PartMeshes.Dressing("tire"), "rubber", new Vector3(-0.68f, 0.2f, -0.72f));
            Machine(root.transform, "WheelRR", PartMeshes.Dressing("tire"), "rubber", new Vector3(0.68f, 0.2f, -0.72f));
        }

        Transform PartsCounter()
        {
            var root = new GameObject("PartsWindow");
            root.transform.SetParent(transform, false);
            root.transform.localPosition = new Vector3(0f, _floorTop, -4.55f);
            SolidLocal(root.transform, "Base", new Vector3(0f, 0.5f, 0f), new Vector3(3.4f, 1.0f, 0.72f), Mat("masonry"), true);
            SolidLocal(root.transform, "Top", new Vector3(0f, 1.04f, 0.06f), new Vector3(3.6f, 0.08f, 0.86f), Mat("counter"), false);
            SolidLocal(root.transform, "FrameL", new Vector3(-1.55f, 1.7f, -0.28f), new Vector3(0.08f, 1.15f, 0.08f), Mat("steel"), false);
            SolidLocal(root.transform, "FrameR", new Vector3(1.55f, 1.7f, -0.28f), new Vector3(0.08f, 1.15f, 0.08f), Mat("steel"), false);
            SolidLocal(root.transform, "FrameTop", new Vector3(0f, 2.24f, -0.28f), new Vector3(3.2f, 0.08f, 0.08f), Mat("steel"), false);
            SolidLocal(root.transform, "Sill", new Vector3(0f, 1.16f, -0.28f), new Vector3(3.1f, 0.06f, 0.06f), Mat("steel"), false);
            SolidLocal(root.transform, "Glass", new Vector3(0f, 1.7f, -0.3f), new Vector3(3.0f, 1.0f, 0.02f), Mat("glass"), false);
            SolidLocal(root.transform, "Hose", new Vector3(-0.7f, 1.16f, 0.2f), new Vector3(0.55f, 0.12f, 0.22f), Mat("rubber"), false);
            SolidLocal(root.transform, "Carton", new Vector3(0.55f, 1.2f, 0.18f), new Vector3(0.4f, 0.24f, 0.28f), Mat("carton"), false);
            var prop = root.AddComponent<DealerProp>();
            prop.Prop = DealerProp.Kind.PartsWindow;
            return root.transform;
        }

        Transform ToolChest()
        {
            var root = new GameObject("Toolbox");
            root.transform.SetParent(transform, false);
            root.transform.localPosition = new Vector3(-6.15f, _floorTop, 2.4f);
            var chest = new GameObject("Chest");
            chest.transform.SetParent(root.transform, false);
            chest.transform.localPosition = new Vector3(0f, 0.62f, 0f);
            var filter = chest.AddComponent<MeshFilter>();
            filter.sharedMesh = PartMeshes.Dressing("chest");
            var rend = chest.AddComponent<MeshRenderer>();
            rend.sharedMaterial = Mat("chest");
            JobWorld.SetWorldLayer(chest);
            SolidLocal(root.transform, "WheelL", new Vector3(-0.22f, 0.08f, 0.2f), new Vector3(0.1f, 0.1f, 0.1f), Mat("rubber"), false);
            SolidLocal(root.transform, "WheelR", new Vector3(0.22f, 0.08f, 0.2f), new Vector3(0.1f, 0.1f, 0.1f), Mat("rubber"), false);
            var prop = root.AddComponent<DealerProp>();
            prop.Prop = DealerProp.Kind.Toolbox;
            Hit(root, new Vector3(0f, 0.6f, 0f), new Vector3(0.7f, 1.2f, 0.5f));
            return root.transform;
        }

        Transform Clock()
        {
            var root = new GameObject("TimeClock");
            root.transform.SetParent(transform, false);
            root.transform.localPosition = new Vector3(-7.9f, _floorTop + 1.55f, -3.6f);
            SolidLocal(root.transform, "Housing", Vector3.zero, new Vector3(0.12f, 0.42f, 0.32f), Mat("steel"), true);
            SolidLocal(root.transform, "Face", new Vector3(0.07f, 0.04f, 0f), new Vector3(0.02f, 0.22f, 0.2f), Mat("face"), false);
            SolidLocal(root.transform, "CardSlot", new Vector3(0.07f, -0.12f, 0f), new Vector3(0.02f, 0.04f, 0.14f), Mat("rubber"), false);
            var prop = root.AddComponent<DealerProp>();
            prop.Prop = DealerProp.Kind.TimeClock;
            return root.transform;
        }

        Transform Desk()
        {
            var root = new GameObject("OfficeDesk");
            root.transform.SetParent(transform, false);
            root.transform.localPosition = new Vector3(5.7f, _floorTop, 3.4f);
            SolidLocal(root.transform, "Top", new Vector3(0f, 0.76f, 0f), new Vector3(1.5f, 0.06f, 0.72f), Mat("wood"), true);
            SolidLocal(root.transform, "LegL", new Vector3(-0.66f, 0.36f, 0f), new Vector3(0.06f, 0.72f, 0.6f), Mat("steel"), false);
            SolidLocal(root.transform, "LegR", new Vector3(0.66f, 0.36f, 0f), new Vector3(0.06f, 0.72f, 0.6f), Mat("steel"), false);
            SolidLocal(root.transform, "Monitor", new Vector3(0.15f, 1.05f, -0.12f), new Vector3(0.46f, 0.3f, 0.04f), Mat("glass"), false);
            SolidLocal(root.transform, "Stand", new Vector3(0.15f, 0.86f, -0.12f), new Vector3(0.08f, 0.08f, 0.08f), Mat("steel"), false);
            SolidLocal(root.transform, "ChairSeat", new Vector3(0f, 0.48f, 0.55f), new Vector3(0.46f, 0.06f, 0.46f), Mat("rubber"), false);
            SolidLocal(root.transform, "ChairBack", new Vector3(0f, 0.78f, 0.76f), new Vector3(0.46f, 0.5f, 0.06f), Mat("rubber"), false);
            var prop = root.AddComponent<DealerProp>();
            prop.Prop = DealerProp.Kind.OfficeDesk;
            return root.transform;
        }

        Transform Lockers()
        {
            var root = new GameObject("Locker");
            root.transform.SetParent(transform, false);
            root.transform.localPosition = new Vector3(7.55f, _floorTop, -1.2f);
            SolidLocal(root.transform, "Bank", new Vector3(0f, 0.95f, 0f), new Vector3(0.45f, 1.9f, 1.8f), Mat("steel"), true);
            for (int i = 0; i < 3; i++)
            {
                float z = -0.55f + i * 0.55f;
                SolidLocal(root.transform, "Door" + i.ToString(), new Vector3(0.24f, 0.95f, z), new Vector3(0.02f, 1.7f, 0.48f), Mat("locker"), false);
                SolidLocal(root.transform, "Pull" + i.ToString(), new Vector3(0.26f, 1.0f, z + 0.16f), new Vector3(0.02f, 0.08f, 0.02f), Mat("steel"), false);
            }
            var prop = root.AddComponent<DealerProp>();
            prop.Prop = DealerProp.Kind.Locker;
            return root.transform;
        }

        Transform ServiceManager()
        {
            var root = new GameObject("Manager");
            root.transform.SetParent(transform, false);
            root.transform.localPosition = new Vector3(2.3f, _floorTop, -3.5f);
            SolidLocal(root.transform, "Legs", new Vector3(0f, 0.5f, 0f), new Vector3(0.38f, 1.0f, 0.22f), Mat("navy"), true);
            SolidLocal(root.transform, "Shirt", new Vector3(0f, 1.2f, 0f), new Vector3(0.5f, 0.55f, 0.26f), Mat("navy"), false);
            SolidLocal(root.transform, "Head", new Vector3(0f, 1.65f, 0f), new Vector3(0.2f, 0.22f, 0.2f), Mat("skin"), false);
            var prop = root.AddComponent<DealerProp>();
            prop.Prop = DealerProp.Kind.Manager;
            return root.transform;
        }

        void Lights()
        {
            ShopLook.Rig rig = ShopLook.Preset(ShopLook.ShopFinish.Dealer);
            Vector3[] spots = new Vector3[]
            {
                new Vector3(-3.6f, _floorTop + 4.05f, 0.5f),
                new Vector3(3.6f, _floorTop + 4.05f, 0.5f),
                new Vector3(0f, _floorTop + 4.05f, -3.2f),
                new Vector3(0f, _floorTop + 4.05f, 3.4f),
            };
            for (int i = 0; i < spots.Length; i++)
            {
                Solid("Fixture" + i.ToString(), spots[i], new Vector3(1.4f, 0.08f, 0.28f), Mat("lamp"), false);
                var go = new GameObject("ShopLight" + i.ToString());
                go.transform.SetParent(transform, false);
                go.transform.localPosition = spots[i] + new Vector3(0f, -0.15f, 0f);
                var light = go.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = rig.Lamp;
                light.intensity = 9.1f;
                light.range = 9f;
                light.shadows = i == 0 ? LightShadows.Soft : LightShadows.None;
            }
        }

        void Sign(Vector3 localPos, float yaw)
        {
            Solid("SignBoard", localPos, new Vector3(4.8f, 0.7f, 0.08f), Mat("sign"), false);
            var go = new GameObject("PellamSign");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = localPos + new Vector3(0f, 0f, 0.05f);
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.localScale = new Vector3(0.01f, 0.01f, 0.01f);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            RectTransform canvasRt = go.GetComponent<RectTransform>();
            canvasRt.sizeDelta = new Vector2(460f, 64f);
            var textGo = new GameObject("Text");
            textGo.transform.SetParent(go.transform, false);
            var text = textGo.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 42;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = new Color(0.93f, 0.9f, 0.82f, 1f);
            text.text = "PELLAM LIFT";
            text.raycastTarget = false;
            RectTransform rt = text.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        float SampleGround()
        {
            float maxY = float.NegativeInfinity;
            bool any = false;
            for (int ix = -1; ix <= 1; ix++)
            {
                for (int iz = -1; iz <= 1; iz++)
                {
                    Vector3 origin = transform.position + new Vector3(ix * 7f, 40f, iz * 8f);
                    RaycastHit[] hits = Physics.RaycastAll(origin, Vector3.down, 50f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                    for (int h = 0; h < hits.Length; h++)
                    {
                        float y = hits[h].point.y;
                        if (y > 1.25f || y < -0.5f)
                            continue;
                        any = true;
                        if (y > maxY)
                            maxY = y;
                    }
                }
            }
            return any ? maxY : StreetBuilder.WalkTop;
        }

        Material Mat(string id)
        {
            Material cached;
            if (_mats.TryGetValue(id, out cached) && cached != null)
                return cached;
            Material built = MakeMat(id);
            _mats[id] = built;
            return built;
        }

        static Material MakeMat(string id)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                shader = Shader.Find("Standard");
            var mat = new Material(shader);
            mat.name = "Dealer_" + id;
            Color color = new Color(0.62f, 0.6f, 0.56f);
            float metal = 0f;
            float smooth = 0.12f;
            if (id == "concrete")
            {
                color = new Color(0.58f, 0.56f, 0.52f);
                smooth = 0.16f;
            }
            else if (id == "masonry")
            {
                color = new Color(0.5f, 0.48f, 0.45f);
                smooth = 0.1f;
            }
            else if (id == "ceiling")
            {
                color = new Color(0.72f, 0.7f, 0.66f);
                smooth = 0.06f;
            }
            else if (id == "steel")
            {
                color = new Color(0.34f, 0.35f, 0.36f);
                metal = 0.35f;
                smooth = 0.22f;
            }
            else if (id == "stripe")
            {
                color = new Color(0.72f, 0.58f, 0.16f);
                smooth = 0.2f;
            }
            else if (id == "chest")
            {
                color = new Color(0.58f, 0.13f, 0.11f);
                smooth = 0.22f;
            }
            else if (id == "counter")
            {
                color = new Color(0.24f, 0.25f, 0.26f);
                smooth = 0.28f;
            }
            else if (id == "glass")
            {
                color = new Color(0.16f, 0.2f, 0.24f);
                metal = 0.05f;
                smooth = 0.45f;
            }
            else if (id == "rubber")
            {
                color = new Color(0.12f, 0.12f, 0.13f);
                smooth = 0.08f;
            }
            else if (id == "wood")
            {
                color = new Color(0.4f, 0.3f, 0.2f);
                smooth = 0.18f;
            }
            else if (id == "carton")
            {
                color = new Color(0.62f, 0.52f, 0.38f);
                smooth = 0.08f;
            }
            else if (id == "face")
            {
                color = new Color(0.9f, 0.9f, 0.86f);
                smooth = 0.3f;
            }
            else if (id == "locker")
            {
                color = new Color(0.28f, 0.32f, 0.36f);
                metal = 0.2f;
                smooth = 0.2f;
            }
            else if (id == "navy")
            {
                color = new Color(0.16f, 0.2f, 0.28f);
                smooth = 0.12f;
            }
            else if (id == "skin")
            {
                color = new Color(0.62f, 0.48f, 0.38f);
                smooth = 0.15f;
            }
            else if (id == "sign")
            {
                color = new Color(0.12f, 0.16f, 0.22f);
                smooth = 0.2f;
            }
            else if (id == "lamp")
            {
                color = new Color(1f, 0.96f, 0.88f);
                smooth = 0.4f;
                mat.EnableKeyword("_EMISSION");
                if (mat.HasProperty("_EmissionColor"))
                    mat.SetColor("_EmissionColor", color * 2.2f);
            }
            if (mat.HasProperty("_BaseColor"))
                mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color"))
                mat.SetColor("_Color", color);
            if (mat.HasProperty("_Metallic"))
                mat.SetFloat("_Metallic", metal);
            if (mat.HasProperty("_Smoothness"))
                mat.SetFloat("_Smoothness", smooth);
            if (mat.HasProperty("_Glossiness"))
                mat.SetFloat("_Glossiness", smooth);
            Texture2D concrete = Resources.Load<Texture2D>("Repair/Textures/concrete_diff");
            Texture2D normal = Resources.Load<Texture2D>("Repair/Textures/concrete_nor");
            if (concrete != null && (id == "concrete" || id == "masonry" || id == "ceiling"))
            {
                if (mat.HasProperty("_BaseMap"))
                    mat.SetTexture("_BaseMap", concrete);
                if (mat.HasProperty("_MainTex"))
                    mat.SetTexture("_MainTex", concrete);
                mat.SetTextureScale("_BaseMap", new Vector2(0.35f, 0.35f));
                mat.SetTextureScale("_MainTex", new Vector2(0.35f, 0.35f));
            }
            if (normal != null && mat.HasProperty("_BumpMap") && (id == "concrete" || id == "masonry"))
            {
                mat.SetTexture("_BumpMap", normal);
                mat.SetTextureScale("_BumpMap", new Vector2(0.35f, 0.35f));
                mat.EnableKeyword("_NORMALMAP");
                if (mat.HasProperty("_BumpScale"))
                    mat.SetFloat("_BumpScale", 0.35f);
            }
            return mat;
        }

        void Machine(Transform parent, string name, Mesh mesh, string slot, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            var rend = go.AddComponent<MeshRenderer>();
            rend.sharedMaterial = ShopLook.Material(ShopLook.ShopFinish.Dealer, slot);
            JobWorld.SetWorldLayer(go);
        }

        GameObject Solid(string name, Vector3 center, Vector3 size, Material mat, bool collide)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(transform, false);
            go.transform.localPosition = center;
            go.transform.localScale = size;
            Renderer rend = go.GetComponent<Renderer>();
            if (rend != null)
                rend.sharedMaterial = mat;
            if (!collide)
            {
                Collider col = go.GetComponent<Collider>();
                if (col != null)
                    Destroy(col);
            }
            JobWorld.SetWorldLayer(go);
            return go;
        }

        void SolidLocal(Transform parent, string name, Vector3 center, Vector3 size, Material mat, bool collide)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = center;
            go.transform.localScale = size;
            Renderer rend = go.GetComponent<Renderer>();
            if (rend != null)
                rend.sharedMaterial = mat;
            if (!collide)
            {
                Collider col = go.GetComponent<Collider>();
                if (col != null)
                    Destroy(col);
            }
            JobWorld.SetWorldLayer(go);
        }

        void Stripe(string name, Vector3 center, Vector3 size, Material mat)
        {
            Solid(name, center, size, mat, false);
        }

        void Hit(GameObject parent, Vector3 center, Vector3 size)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Hit";
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = center;
            go.transform.localScale = size;
            Renderer rend = go.GetComponent<Renderer>();
            if (rend != null)
                rend.enabled = false;
            JobWorld.SetWorldLayer(go);
        }

        Transform Mark(string name, Vector3 local)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = local;
            return go.transform;
        }
    }
}
