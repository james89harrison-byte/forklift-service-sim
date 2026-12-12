using System.Collections.Generic;
using Forklift.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Forklift.Game
{
    /// Tool store. Categories on the left, one shelf of prices and buy buttons on the right.
    public sealed class ToolStoreScreen : MonoBehaviour
    {
        public Canvas Canvas { get; private set; }
        public bool IsOpen { get; private set; }

        BusinessController _host;
        string _category = "hand";
        Text _cash;
        Text _missing;
        RectTransform _list;
        readonly List<Button> _categories = new List<Button>();

        public static ToolStoreScreen Create(Transform parent)
        {
            var go = new GameObject("ToolStoreScreen");
            go.transform.SetParent(parent, false);
            return go.AddComponent<ToolStoreScreen>();
        }

        void Awake()
        {
            BusinessUi.EnsureEvents(transform);
            Canvas = BusinessUi.Canvas(transform, "StoreCanvas", 46);
            BusinessUi.Image(Canvas.transform, "Back", BusinessUi.Ink, 0f, 0f, 1920f, 1080f, true);
            BusinessUi.Text(Canvas.transform, "Title", "Tool store", 40, BusinessUi.Paper, TextAnchor.UpperLeft, 48f, 24f, 640f, 52f);
            BusinessUi.Text(Canvas.transform, "BrandLine", "Dorrin is the pro line. Dorrin Lot is the budget line.", 22, BusinessUi.Mute, TextAnchor.UpperLeft, 48f, 78f, 1100f, 32f);
            _cash = BusinessUi.Text(Canvas.transform, "CashLabel", "", 32, BusinessUi.Gold, TextAnchor.UpperRight, 1280f, 28f, 592f, 44f);
            _missing = BusinessUi.Text(Canvas.transform, "Missing", "", 20, BusinessUi.Gold, TextAnchor.UpperLeft, 360f, 112f, 1500f, 48f);
            BusinessUi.Text(Canvas.transform, "CatHead", "CATEGORIES", 18, BusinessUi.Gold, TextAnchor.UpperLeft, 48f, 128f, 280f, 28f);
            BusinessUi.Image(Canvas.transform, "ListBack", BusinessUi.Panel, 348f, 168f, 1524f, 860f, false);
            var listGo = new GameObject("List");
            listGo.transform.SetParent(Canvas.transform, false);
            _list = listGo.AddComponent<RectTransform>();
            BusinessUi.Place(_list, 348f, 168f, 1524f, 860f);
            BusinessUi.Text(Canvas.transform, "Hint", "Buy one item at a time. Owned tools stay in the cabinet. Esc closes.", 18, BusinessUi.Mute, TextAnchor.UpperLeft, 48f, 1036f, 1400f, 28f);
            Canvas.gameObject.SetActive(false);
        }

        public void Open(BusinessController host)
        {
            _host = host;
            IsOpen = true;
            if (Canvas != null)
                Canvas.gameObject.SetActive(true);
            if (string.IsNullOrEmpty(_category))
                _category = "hand";
            BuildCategories();
            Refresh();
        }

        public void Close()
        {
            IsOpen = false;
            if (Canvas != null)
                Canvas.gameObject.SetActive(false);
        }

        public void ShowCategory(string categoryId)
        {
            _category = categoryId ?? "";
            Refresh();
        }

        public bool Buy(string id)
        {
            if (_host == null || _host.Office == null)
                return false;
            bool ok = _host.Office.BuyTool(id);
            Refresh();
            return ok;
        }

        public void Refresh()
        {
            if (_host == null || _host.Office == null || _host.Store == null)
                return;
            if (_cash != null && _host.Office.Wallet != null)
                _cash.text = Economy.Money(_host.Office.Wallet.Cash);
            if (_missing != null)
                _missing.text = MissingLine();
            PaintCategories();
            PaintRows();
        }

        string MissingLine()
        {
            JobFlow flow = _host.Office.Jobs;
            if (flow == null || flow.Active == null || _host.Office.Catalog == null)
                return "You start with the basic hand tool set. A step you cannot do names the tool it needs.";
            JobDef job;
            try
            {
                job = _host.Office.Catalog.Find(flow.Active.Fault);
            }
            catch (System.ArgumentException)
            {
                return "";
            }
            string missing = _host.Store.MissingFor(job);
            if (missing.Length == 0)
                return "This job's tools are in the cabinet.";
            if (missing.Length > 110)
                missing = missing.Substring(0, 107) + "...";
            return "Still needed for this job: " + missing;
        }

        void BuildCategories()
        {
            for (int i = 0; i < _categories.Count; i++)
            {
                if (_categories[i] != null)
                    Destroy(_categories[i].gameObject);
            }
            _categories.Clear();
            ToolCatalog catalog = _host.Store.Catalog;
            if (catalog == null || catalog.Categories == null)
                return;
            bool found = false;
            for (int i = 0; i < catalog.Categories.Count; i++)
            {
                ToolCatalog.Category category = catalog.Categories[i];
                if (category == null)
                    continue;
                if (category.Id == _category)
                    found = true;
                string id = category.Id;
                float y = 164f + i * 58f;
                Button button = BusinessUi.Button(Canvas.transform, "Cat_" + id, category.Name ?? id, BusinessUi.ButtonFace, 40f, y, 280f, 50f, delegate { ShowCategory(id); });
                _categories.Add(button);
            }
            if (!found && catalog.Categories.Count > 0 && catalog.Categories[0] != null)
                _category = catalog.Categories[0].Id;
        }

        void PaintCategories()
        {
            ToolCatalog catalog = _host.Store.Catalog;
            if (catalog == null)
                return;
            int index = 0;
            for (int i = 0; i < catalog.Categories.Count && index < _categories.Count; i++)
            {
                ToolCatalog.Category category = catalog.Categories[i];
                if (category == null)
                    continue;
                Button button = _categories[index];
                Image image = button.GetComponent<Image>();
                if (image != null)
                    image.color = category.Id == _category ? new Color(0.34f, 0.48f, 0.34f, 1f) : BusinessUi.ButtonFace;
                index += 1;
            }
        }

        void PaintRows()
        {
            while (_list.childCount > 0)
                DestroyImmediate(_list.GetChild(0).gameObject);
            List<ToolStore.Row> rows = _host.Store.Rows(_category);
            for (int i = 0; i < rows.Count; i++)
            {
                ToolStore.Row row = rows[i];
                float y = 12f + i * 92f;
                BusinessUi.Image(_list, "Row_" + row.Id, new Color(0.17f, 0.19f, 0.22f, 1f), 16f, y, 1492f, 84f, false);
                BusinessUi.Text(_list, "Name_" + row.Id, row.Name + "   " + row.TierLabel, 22, BusinessUi.Paper, TextAnchor.UpperLeft, 32f, y + 8f, 900f, 32f);
                string steps = Steps(row.Steps);
                string detail = row.Detail;
                if (steps.Length > 0)
                    detail = detail + "   Unlocks: " + steps;
                BusinessUi.Text(_list, "Detail_" + row.Id, detail, 16, BusinessUi.Mute, TextAnchor.UpperLeft, 32f, y + 42f, 1040f, 32f);
                if (row.Owned)
                    BusinessUi.Text(_list, "Owned_" + row.Id, "Owned", 22, BusinessUi.Gold, TextAnchor.MiddleCenter, 1240f, y + 18f, 220f, 48f);
                else
                {
                    string id = row.Id;
                    BusinessUi.Button(_list, "Buy_" + id, "Buy  " + Economy.Money(row.Price), BusinessUi.BuyFace, 1180f, y + 16f, 280f, 52f, delegate { Buy(id); });
                }
            }
        }

        static string Steps(List<string> steps)
        {
            if (steps == null || steps.Count == 0)
                return "";
            string text = "";
            int limit = steps.Count < 3 ? steps.Count : 3;
            for (int i = 0; i < limit; i++)
            {
                if (i > 0)
                    text += ", ";
                text += steps[i];
            }
            if (steps.Count > limit)
                text += "...";
            return text;
        }
    }
}
