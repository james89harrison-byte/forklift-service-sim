using UnityEngine;
using UnityEngine.UI;

namespace Forklift.Game
{
    /// Pellam Lift, on the north sidewalk west of the downtown row, clear of the driving lane and the south yard.
    public sealed class DealerShop : MonoBehaviour
    {
        public static DealerShop Instance { get; private set; }

        public Transform Spawn;
        public float SpawnYaw = 0f;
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

        const float FloorTop = 0.11f;

        public static DealerShop Build()
        {
            var root = new GameObject("DealerShop");
            var shop = root.AddComponent<DealerShop>();
            root.transform.position = new Vector3(-96f, 0f, 20f);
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
            Slab("Floor", new Vector3(0f, 0.045f, 0f), new Vector3(18f, 0.09f, 14f), "floor", false);
            Wall("WallNorth", new Vector3(0f, 2.4f, 6.85f), new Vector3(18f, 4.8f, 0.3f));
            Wall("WallWest", new Vector3(-8.85f, 2.4f, 0f), new Vector3(0.3f, 4.8f, 14f));
            Wall("WallEast", new Vector3(8.85f, 2.4f, 0f), new Vector3(0.3f, 4.8f, 14f));
            Wall("WallSouthWest", new Vector3(-6.4f, 2.4f, -6.85f), new Vector3(5.2f, 4.8f, 0.3f));
            Wall("WallSouthEast", new Vector3(6.4f, 2.4f, -6.85f), new Vector3(5.2f, 4.8f, 0.3f));
            Wall("Pier", new Vector3(0f, 3.5f, -6.85f), new Vector3(0.35f, 2.6f, 0.3f));
            Slab("BayHeader", new Vector3(0f, 4.55f, -6.85f), new Vector3(7.6f, 0.5f, 0.34f), "bare", true);
            Slab("Roof", new Vector3(0f, 4.95f, 0f), new Vector3(18.6f, 0.28f, 14.6f), "bare", true);
            DoorLeaf("BayDoor1", new Vector3(-3.4f, 2.15f, -6.72f), new Vector3(3.3f, 3.7f, 0.08f));
            DoorLeaf("BayDoor2", new Vector3(3.4f, 2.15f, -6.72f), new Vector3(3.3f, 3.7f, 0.08f));

            Bay1 = Forklift("Bay1", new Vector3(-3.5f, 0f, -2.2f), DealerProp.Kind.Bay1);
            Bay2 = Forklift("Bay2", new Vector3(3.5f, 0f, -2.2f), DealerProp.Kind.Bay2);
            TimeClock = Prop("TimeClock", new Vector3(-8.35f, 1.45f, -3.2f), new Vector3(0.18f, 0.42f, 0.32f), "chest", DealerProp.Kind.TimeClock);
            PartsWindow = Prop("PartsWindow", new Vector3(-1.6f, 1.05f, 4.6f), new Vector3(2.4f, 1.15f, 0.7f), "chest", DealerProp.Kind.PartsWindow);
            Manager = Prop("Manager", new Vector3(1.8f, 0.95f, 4.4f), new Vector3(0.7f, 1.7f, 0.45f), "wall", DealerProp.Kind.Manager);
            Toolbox = Prop("Toolbox", new Vector3(-6.4f, 0.85f, 3.6f), new Vector3(1.4f, 0.9f, 0.7f), "bare", DealerProp.Kind.Toolbox);
            OfficeDesk = Prop("OfficeDesk", new Vector3(6.2f, 0.85f, 3.8f), new Vector3(1.6f, 0.9f, 0.75f), "wall", DealerProp.Kind.OfficeDesk);
            Locker = Prop("Locker", new Vector3(-8.35f, 1.15f, 1.4f), new Vector3(0.4f, 1.9f, 0.7f), "bare", DealerProp.Kind.Locker);
            Sign();
            WarmLights();

            Spawn = Mark("Spawn", new Vector3(0f, FloorTop, -8.4f));
            SpawnYaw = 0f;
            ShotAnchor = Mark("ShotAnchor", new Vector3(0.4f, 1.7f, -4.6f));
            ShotLook = Mark("ShotLook", new Vector3(-0.6f, 1.15f, 2.2f));
        }

        Transform Forklift(string name, Vector3 feet, DealerProp.Kind kind)
        {
            var root = new GameObject(name);
            root.transform.SetParent(transform, false);
            root.transform.localPosition = feet;
            Painted(root, "Body", new Vector3(0f, 0.85f, -0.15f), new Vector3(1.15f, 0.85f, 1.7f), "paint");
            Painted(root, "Guard", new Vector3(0f, 1.85f, -0.35f), new Vector3(1.25f, 0.08f, 1.15f), "bare");
            Painted(root, "Mast", new Vector3(0f, 1.45f, 0.85f), new Vector3(0.9f, 2.3f, 0.14f), "bare");
            Painted(root, "Counterweight", new Vector3(0f, 0.7f, -1.05f), new Vector3(1.05f, 0.7f, 0.4f), "bare");
            var prop = root.AddComponent<DealerProp>();
            prop.Prop = kind;
            Box(root, "Hit", new Vector3(0f, 1.05f, 0f), new Vector3(1.3f, 2.1f, 2.4f), true);
            return root.transform;
        }

        Transform Prop(string name, Vector3 center, Vector3 size, string slot, DealerProp.Kind kind)
        {
            GameObject go = Slab(name, center, size, slot, true);
            var prop = go.AddComponent<DealerProp>();
            prop.Prop = kind;
            return go.transform;
        }

        void DoorLeaf(string name, Vector3 center, Vector3 size)
        {
            Slab(name, center, size, "bare", false);
        }

        void Wall(string name, Vector3 center, Vector3 size)
        {
            Slab(name, center, size, "wall", true);
        }

        GameObject Slab(string name, Vector3 center, Vector3 size, string slot, bool solid)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(transform, false);
            go.transform.localPosition = center;
            go.transform.localScale = size;
            Renderer rend = go.GetComponent<Renderer>();
            if (rend != null)
                rend.sharedMaterial = ShopLook.Material(ShopLook.ShopFinish.Dealer, slot);
            if (!solid)
            {
                Collider col = go.GetComponent<Collider>();
                if (col != null)
                    Destroy(col);
            }
            JobWorld.SetWorldLayer(go);
            return go;
        }

        void Painted(GameObject parent, string name, Vector3 center, Vector3 size, string slot)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = center;
            go.transform.localScale = size;
            Renderer rend = go.GetComponent<Renderer>();
            if (rend != null)
                rend.sharedMaterial = ShopLook.Material(ShopLook.ShopFinish.Dealer, slot);
            Collider col = go.GetComponent<Collider>();
            if (col != null)
                Destroy(col);
            JobWorld.SetWorldLayer(go);
        }

        void Box(GameObject parent, string name, Vector3 center, Vector3 size, bool solid)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent.transform, false);
            go.transform.localPosition = center;
            go.transform.localScale = size;
            Renderer rend = go.GetComponent<Renderer>();
            if (rend != null)
                rend.enabled = false;
            if (!solid)
            {
                Collider col = go.GetComponent<Collider>();
                if (col != null)
                    Destroy(col);
            }
            JobWorld.SetWorldLayer(go);
        }

        void WarmLights()
        {
            ShopLook.Rig rig = ShopLook.Preset(ShopLook.ShopFinish.Dealer);
            Lamp("LampWest", new Vector3(-4f, 4.4f, -1f), rig.Lamp);
            Lamp("LampEast", new Vector3(4f, 4.4f, -1f), rig.Lamp);
            Lamp("LampCounter", new Vector3(0f, 4.4f, 4f), rig.Lamp);
        }

        void Lamp(string name, Vector3 local, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = local;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = 3.2f;
            light.range = 14f;
            light.shadows = LightShadows.Soft;
        }

        void Sign()
        {
            Slab("SignBoard", new Vector3(0f, 5.45f, -7.05f), new Vector3(8.4f, 0.9f, 0.12f), "chest", true);
            var go = new GameObject("Sign");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 5.45f, -7.14f);
            go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            go.transform.localScale = new Vector3(0.012f, 0.012f, 0.012f);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            RectTransform canvasRt = go.GetComponent<RectTransform>();
            canvasRt.sizeDelta = new Vector2(680f, 70f);
            var textGo = new GameObject("Text");
            textGo.transform.SetParent(go.transform, false);
            var text = textGo.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 48;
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

        Transform Mark(string name, Vector3 local)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = local;
            return go.transform;
        }
    }
}
